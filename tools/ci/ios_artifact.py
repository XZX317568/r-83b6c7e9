"""Fail-closed export / device IPA checks. No credential access or installation."""
import json
import os
from pathlib import Path
import plistlib
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile

BUNDLE = "com.qqg.probablystolen"
SUPPORTED_FAMILIES = {1: "iPhone", 2: "iPad"}
LANDSCAPES = {"UIInterfaceOrientationLandscapeLeft", "UIInterfaceOrientationLandscapeRight"}


def require(condition, message):
    if not condition:
        raise RuntimeError(message)


def run(*args):
    return subprocess.check_output(args, text=True, stderr=subprocess.STDOUT).strip()


def content(root):
    aa = root / "Data/Raw/aa"
    require((aa / "settings.json").is_file(), "Missing packed Addressables settings")
    catalogs = list(aa.glob("catalog*"))
    bundles = list(aa.rglob("*.bundle"))
    require(catalogs and bundles, "Missing local localization catalog or bundles")
    require(not any("standalonewindows" in str(p).lower() for p in aa.rglob("*")), "Windows bundles in iOS content")
    settings = (aa / "settings.json").read_text(encoding="utf-8-sig")
    require("StandaloneWindows" not in settings, "Windows Addressables runtime configuration")
    return {"catalogs": [p.name for p in catalogs], "bundleCount": len(bundles)}


def export(root):
    require((root / "Unity-iPhone.xcodeproj/project.pbxproj").is_file(), "Missing Xcode project")
    require((root / "Classes").is_dir() and (root / "Libraries").is_dir(), "Incomplete Unity export")
    report = content(root)
    print(json.dumps({"export": str(root), **report}, indent=2))


def app_from_settings(products, settings):
    targets = [v["buildSettings"] for v in settings if v.get("target") == "Unity-iPhone"]
    require(len(targets) == 1, "Expected exactly one Unity-iPhone target")
    s = targets[0]
    require(s["PRODUCT_BUNDLE_IDENTIFIER"] == BUNDLE, "Wrong target bundle identifier")
    require(s["CONFIGURATION"] == "Release" and s["PLATFORM_NAME"] == "iphoneos", "Not a device Release")
    require(s["ARCHS"].split() == ["arm64"], "Unexpected device architectures")
    require(s["IPHONEOS_DEPLOYMENT_TARGET"] == "12.0", "Deployment target drift")
    app = (Path(s["TARGET_BUILD_DIR"]) / s["FULL_PRODUCT_NAME"]).resolve()
    require(app.parent == products.resolve() and app.suffix == ".app", "App is outside fixed product directory")
    return app


def plist_check(info):
    version = info.get("CFBundleShortVersionString", "")
    require(len(version) <= 18 and re.fullmatch(r"[0-9]+(?:\.[0-9]+){0,2}", version), "Invalid numeric iOS package version")
    require(re.fullmatch(r"[0-9]+", info.get("CFBundleVersion", "")) and int(info["CFBundleVersion"]) > 0, "Invalid iOS build number")
    require(info["CFBundleIdentifier"] == BUNDLE, "App bundle ID mismatch")
    require(info["MinimumOSVersion"] == "12.0", "App minimum system mismatch")
    families = info["UIDeviceFamily"]
    require(families in ([2], [1, 2]), "Unsupported UIDeviceFamily; expected [2] (iPad-only) or [1,2] (universal)")
    base = set(info.get("UISupportedInterfaceOrientations", []))
    for family in families:
        key = "UISupportedInterfaceOrientations~" + ("ipad" if family == 2 else "iphone")
        # Device-specific key wins; fall back to the shared declaration.
        orientations = set(info.get(key, base))
        require(orientations == LANDSCAPES, "Orientation mismatch for " + SUPPORTED_FAMILIES[family])
    executable = info["CFBundleExecutable"]
    require(Path(executable).name == executable and executable not in (".", ".."), "Unsafe executable name")
    return executable, families


def zip_check(path, app_name):
    prefix = "Payload/" + app_name + "/"
    with zipfile.ZipFile(path) as archive:
        names = archive.namelist()
        require(all(n == "Payload/" or n == prefix or n.startswith(prefix) for n in names), "Unexpected IPA root/app")
        require(prefix + "Info.plist" in names, "IPA is missing app plist")
        require(not any(".." in Path(n).parts or n.endswith("embedded.mobileprovision") for n in names), "Unsafe/provisioned IPA")
        require(archive.testzip() is None, "IPA CRC check failed")


def package(products, output):
    settings = json.loads(Path("build/build-settings.json").read_text())
    app = app_from_settings(products, settings)
    require(app.is_dir(), "Target app not produced")
    info = plistlib.loads((app / "Info.plist").read_bytes())
    exe, families = plist_check(info)
    require((app / exe).is_file(), "Missing executable")
    require((app / "Frameworks/UnityFramework.framework/UnityFramework").is_file(), "Missing UnityFramework")
    require(not list(app.rglob("embedded.mobileprovision")), "Unexpected provisioning profile")
    resources = content(app)
    require(not output.exists(), "Refuse to overwrite previous IPA")
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="ios-package-") as tmp:
        payload = Path(tmp) / "Payload"
        payload.mkdir()
        copied = payload / app.name
        shutil.copytree(app, copied, symlinks=True)
        machos = []
        for p in sorted(copied.rglob("*")):
            if not p.is_file() or p.is_symlink():
                continue
            with p.open("rb") as f:
                magic = f.read(4)
            if magic not in (b"\xcf\xfa\xed\xfe", b"\xfe\xed\xfa\xcf", b"\xca\xfe\xba\xbe", b"\xbe\xba\xfe\xca"):
                continue
            require(run("xcrun", "lipo", "-archs", str(p)).split() == ["arm64"], "Non-ARM64 Mach-O: " + str(p))
            run("codesign", "--force", "--sign", "-", "--timestamp=none", str(p))
            run("codesign", "--verify", "--strict", str(p))
            machos.append(str(p.relative_to(copied)))
        require(exe in machos and "Frameworks/UnityFramework.framework/UnityFramework" in machos, "Missing verified native binaries")
        for framework in sorted(copied.rglob("*.framework"), key=lambda p: len(p.parts), reverse=True):
            run("codesign", "--force", "--sign", "-", "--timestamp=none", str(framework))
        run("codesign", "--force", "--sign", "-", "--timestamp=none", str(copied))
        run("codesign", "--verify", "--deep", "--strict", str(copied))
        signature = run("codesign", "-dv", str(copied))
        require("Signature=adhoc" in signature, "Unexpected signing identity")
        subprocess.run(["ditto", "-c", "-k", "--keepParent", str(payload), str(output.resolve())], check=True)
    zip_check(output, app.name)
    report = {"bundleId": BUNDLE, "minimumOS": "12.0", "architecture": "arm64",
              "deviceFamily": "+".join(SUPPORTED_FAMILIES[f] for f in families), "deviceFamilies": families,
              "signature": "ad-hoc, no Apple developer signature", "deviceAcceptance": "not executed",
              "sourceCommit": os.environ.get("PORT_SOURCE_COMMIT") or os.environ.get("GITHUB_SHA"),
              "packagingCommit": os.environ.get("GITHUB_SHA"), "runId": os.environ.get("GITHUB_RUN_ID"),
              "app": app.name, "version": info["CFBundleShortVersionString"], "buildNumber": info["CFBundleVersion"],
              "machO": machos, "resources": resources, "bytes": output.stat().st_size}
    Path("build/ipa-validation.json").write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report, indent=2))


def logs(source, destination):
    destination.mkdir(parents=True, exist_ok=True)
    # Drop entire credential/license/session lines rather than trying to expose
    # partially masked license values. Raw activation logs stay in Actions.
    sensitive = re.compile(r"license|licensing|serial|token|password|username|machine.?id|device.?id|entitlement|@", re.I)
    for path in source.rglob("*"):
        if not path.is_file() or path.suffix.lower() not in (".log", ".json", ".txt"):
            continue
        target = destination / path.relative_to(source)
        target.parent.mkdir(parents=True, exist_ok=True)
        lines = path.read_text(encoding="utf-8-sig", errors="replace").splitlines()
        target.write_text("\n".join("[sensitive diagnostic line omitted]" if sensitive.search(s) else s for s in lines) + "\n", encoding="utf-8")
    (destination / "README.txt").write_text("Sanitized export diagnostics. Original Unity activation output is not copied here.\n")


if __name__ == "__main__":
    mode, *args = sys.argv[1:]
    if mode == "export":
        export(Path(args[0]))
    elif mode == "package":
        package(Path(args[0]), Path(args[1]))
    elif mode == "logs":
        logs(Path(args[0]), Path(args[1]))
    else:
        raise SystemExit("Expected export, package, or logs")
