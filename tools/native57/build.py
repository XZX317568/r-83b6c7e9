"""Link and check the staged Unity project on a GitHub-hosted Mac.

Use --diagnostic for an explicitly labelled iPad test app with the Xcode 27.0 RC
already on the machine. The formal app uses iPhoneOS 27.1 or newer.
"""
import json
import os
from pathlib import Path
import plistlib
import re
import subprocess
import sys
import traceback

work = Path(os.environ["NATIVE_WORK"]).resolve()
diagnostic = "--diagnostic" in sys.argv
out = work / ("ipad-diagnostic" if diagnostic else "formal-release")
export = work / "UnityProject-custom"
mark = "20261207-mod120-decor57"


def run(*args, output=False):
    return subprocess.run(list(map(str, args)), cwd=work, check=True, text=True,
                          stdout=subprocess.PIPE if output else None).stdout


def build():
    out.mkdir(parents=True, exist_ok=True)
    info = plistlib.loads((export / "Info.plist").read_bytes())
    assert info["PortNativeBuildMark"] == mark and info["CFBundleVersion"] == "57"
    developer = Path(os.environ["DEVELOPER_DIR"])
    assert (developer / "usr/bin/xcodebuild").is_file()
    sdk = run("xcrun", "--sdk", "iphoneos", "--show-sdk-version", output=True).strip()
    sdk_number = tuple(map(int, sdk.split(".")))
    if sdk_number < ((27, 0) if diagnostic else (27, 1)):
        raise RuntimeError("Selected iPhoneOS SDK is " + sdk)
    products = out / "products"
    # APFS-clone Unity's large resource tree after linking to avoid a second full disk copy.
    pbx = export / "Unity-iPhone.xcodeproj/project.pbxproj"
    recovery = out / "project-original.pbxproj"
    if recovery.is_file():
        original = recovery.read_bytes()
    else:
        original = pbx.read_bytes()
        recovery.write_bytes(original)
    project = original.decode()
    staged, count = re.subn(r"^\s*[A-Fa-f0-9]{24} /\* Data in Resources \*/,\n", "\n", project, flags=re.M)
    assert count == 1
    pbx.write_text(staged)
    try:
        link(export, out, products)
    finally:
        pbx.write_bytes(original)
    app, = products.glob("*.app")
    if not (app / "Data").exists():
        run("cp", "-cR", export / "Data", app / "Data")
    verify(app, sdk)


def link(export, out, products):
    run("xcodebuild", "-project", export / "Unity-iPhone.xcodeproj", "-scheme", "Unity-iPhone",
        "-configuration", "Release", "-sdk", "iphoneos", "-destination", "generic/platform=iOS",
        "-derivedDataPath", out / "derived", "CONFIGURATION_BUILD_DIR=" + str(products),
        "ARCHS=arm64", "ONLY_ACTIVE_ARCH=NO", "CODE_SIGNING_ALLOWED=NO", "CODE_SIGNING_REQUIRED=NO",
        "DEVELOPMENT_TEAM=", "CODE_SIGN_IDENTITY=", "PROVISIONING_PROFILE_SPECIFIER=",
        "IPHONEOS_DEPLOYMENT_TARGET=15.0", "DEBUG_INFORMATION_FORMAT=dwarf", "COPY_PHASE_STRIP=NO",
        "GCC_GENERATE_DEBUGGING_SYMBOLS=NO",
        "COMPILER_INDEX_STORE_ENABLE=NO", "-jobs", "2", "build")


def verify(app, sdk):
    info = plistlib.loads((app / "Info.plist").read_bytes())
    assert (info["CFBundleIdentifier"], info["CFBundleVersion"], info["MinimumOSVersion"],
            info["UIDeviceFamily"], info["PortNativeBuildMark"], info["UIFileSharingEnabled"],
            info["LSSupportsOpeningDocumentsInPlace"]) == (
            "com.qqg.probablystolen.custom", "57", "15.0", [1, 2], mark, True, True)
    meta = (app / "Data/Managed/Metadata/global-metadata.dat").read_bytes()
    assert all(tag.encode() in meta for tag in ("local.wing_heart_decor", "kuromi_matte_gothic_shop", mark, "2026-12-07", "选择 ZIP（推荐）", "选择存档文件夹",
        "扫描 Documents 中的 ZIP", "长按“复制”", "TryAutomaticSave", "WaitForAutosaveChoice", "RecoverActiveSlots",
        "PortCloudSync", "SteamSaveSync", "CloudSaveFiles"))
    main = app / info["CFBundleExecutable"]
    framework = app / "Frameworks/UnityFramework.framework"
    checks = {}
    for path in (main, framework / "UnityFramework"):
        assert run("xcrun", "lipo", "-archs", path, output=True).strip() == "arm64"
        platform = run("xcrun", "vtool", "-show-build", path, output=True)
        assert re.search(r"\bminos\s+15\.0(?:\.0)?\b", platform) and re.search(r"\bsdk\s+" + re.escape(sdk) + r"(?:\.0)?\b", platform)
        checks[path.name] = {"sdk": sdk, "arch": "arm64", "minOS": "15.0"}
    assert "_dlopen" in run("xcrun", "nm", "-u", main, output=True)
    symbols=run("xcrun", "nm", "-gU", framework / "UnityFramework", output=True)
    assert all("_"+name in symbols for name in ("PSCloudAccountRevision", "PSCloudCopyAccount", "PSCloudFree", "PSCloudForgetAccount", "PSSteamIsPresented"))
    # IL2CPP resolves the picker inside UnityFramework, where its symbols are
    # linked as local text. The Steam restart bridge above is exported.
    nativePicker = ("PSBackupPick", "PSBackupTakeResult", "PSBackupExport", "PSBackupReleaseSelection", "PSBackupFree")
    linked = run("xcrun", "nm", "-U", framework / "UnityFramework", output=True)
    assert all(re.search(r"(?m)^[0-9a-f]+ [Tt] _" + re.escape(name) + r"$", linked) for name in nativePicker)
    run("codesign", "--force", "--sign", "-", "--timestamp=none", framework)
    run("codesign", "--force", "--sign", "-", "--timestamp=none", app)
    run("codesign", "--verify", "--deep", "--strict", app)
    evidence = dict(app=str(app), mode="ipad-diagnostic" if diagnostic else "formal-release",
                    mark=mark, build="57", mods=120, binaries=checks, nativePicker=list(nativePicker),
                    strictSignature=True, deviceTested=False)
    (out / "build-proof.json").write_text(json.dumps(evidence, indent=2))


if __name__ == "__main__":
    try:
        build()
    except Exception:
        traceback.print_exc()
        (out / "exit").write_text("1")
        raise
    (out / "exit").write_text("0")

