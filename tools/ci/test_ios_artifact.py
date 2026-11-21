import json
from pathlib import Path
import tempfile
import unittest
import zipfile
import ios_artifact as artifact


class ArtifactTests(unittest.TestCase):
    def test_target_is_selected_from_settings_not_first_app(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            settings = [{"target": "Unity-iPhone", "buildSettings": {
                "PRODUCT_BUNDLE_IDENTIFIER": artifact.BUNDLE, "CONFIGURATION": "Release",
                "PLATFORM_NAME": "iphoneos", "ARCHS": "arm64", "IPHONEOS_DEPLOYMENT_TARGET": "12.0",
                "TARGET_BUILD_DIR": str(root), "FULL_PRODUCT_NAME": "Real.app"}}]
            self.assertEqual(artifact.app_from_settings(root, settings), root.resolve() / "Real.app")
            settings[0]["buildSettings"]["FULL_PRODUCT_NAME"] = "../Wrong.app"
            with self.assertRaises(RuntimeError):
                artifact.app_from_settings(root, settings)

    def test_device_configuration(self):
        info = {"CFBundleIdentifier": artifact.BUNDLE, "MinimumOSVersion": "12.0", "UIDeviceFamily": [2],
                "CFBundleExecutable": "Game", "CFBundleShortVersionString": "0.46.0", "CFBundleVersion": "4", "UISupportedInterfaceOrientations": [
                    "UIInterfaceOrientationLandscapeLeft", "UIInterfaceOrientationLandscapeRight"]}
        self.assertEqual(artifact.plist_check(info), ("Game", [2]))
        for key, wrong in (("MinimumOSVersion", "13.0"), ("UIDeviceFamily", [1]), ("UIDeviceFamily", [1, 3]),
                           ("CFBundleShortVersionString", "0.46D"), ("CFBundleVersion", "dev"), ("CFBundleVersion", "0"),
                           ("CFBundleExecutable", "../outside"), ("UISupportedInterfaceOrientations", ["UIInterfaceOrientationPortrait"])):
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                artifact.plist_check({**info, key: wrong})

    def test_universal_device_configuration(self):
        base = {"CFBundleIdentifier": artifact.BUNDLE, "MinimumOSVersion": "12.0", "UIDeviceFamily": [1, 2],
                "CFBundleExecutable": "Game", "CFBundleShortVersionString": "0.46.0", "CFBundleVersion": "12",
                "UISupportedInterfaceOrientations": ["UIInterfaceOrientationLandscapeLeft", "UIInterfaceOrientationLandscapeRight"],
                "UISupportedInterfaceOrientations~ipad": ["UIInterfaceOrientationLandscapeLeft", "UIInterfaceOrientationLandscapeRight"],
                "UISupportedInterfaceOrientations~iphone": ["UIInterfaceOrientationLandscapeLeft", "UIInterfaceOrientationLandscapeRight"]}
        self.assertEqual(artifact.plist_check(dict(base)), ("Game", [1, 2]))
        # Shared declaration alone covers both families.
        shared = {k: v for k, v in base.items() if not k.endswith("~ipad") and not k.endswith("~iphone")}
        self.assertEqual(artifact.plist_check(shared), ("Game", [1, 2]))
        # Each family is validated on its own declaration.
        for key in ("UISupportedInterfaceOrientations~ipad", "UISupportedInterfaceOrientations~iphone"):
            wrong = {**base, key: ["UIInterfaceOrientationPortrait"]}
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                artifact.plist_check(wrong)
        # Empty shared declaration cannot silently cover a family.
        with self.assertRaises(RuntimeError):
            artifact.plist_check({k: v for k, v in base.items() if k != "UISupportedInterfaceOrientations" and not k.endswith("~iphone")})
        # iPad-specific override still wins over the shared key on legacy packages.
        legacy = {**base, "UIDeviceFamily": [2]}
        del legacy["UISupportedInterfaceOrientations~iphone"]
        self.assertEqual(artifact.plist_check(legacy), ("Game", [2]))

    def test_content_requires_local_bundles_and_rejects_windows(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            aa = root / "Data/Raw/aa"
            aa.mkdir(parents=True)
            (aa / "settings.json").write_text('{}')
            (aa / "catalog.json").write_text('{}')
            with self.assertRaises(RuntimeError):
                artifact.content(root)
            (aa / "local.bundle").write_bytes(b'fixture')
            self.assertEqual(artifact.content(root)["bundleCount"], 1)
            (aa / "StandaloneWindows64").mkdir()
            with self.assertRaises(RuntimeError):
                artifact.content(root)

    def test_ipa_root_and_provisioning(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "test.ipa"
            with zipfile.ZipFile(path, "w") as z:
                z.writestr("Payload/Game.app/Info.plist", b'fixture')
            artifact.zip_check(path, "Game.app")
            with zipfile.ZipFile(path, "a") as z:
                z.writestr("Payload/Other.app/Info.plist", b'fixture')
            with self.assertRaises(RuntimeError):
                artifact.zip_check(path, "Game.app")

    def test_diagnostics_omit_whole_sensitive_lines(self):
        with tempfile.TemporaryDirectory() as tmp:
            src, dst = Path(tmp) / "src", Path(tmp) / "out"
            src.mkdir()
            (src / "unity.log").write_text('error CS0123\nLicense: test-only-secret\nUser abc@example.test\n')
            artifact.logs(src, dst)
            text = (dst / "unity.log").read_text()
            self.assertIn('CS0123', text)
            self.assertNotIn('test-only-secret', text)
            self.assertNotIn('example.test', text)


if __name__ == "__main__":
    unittest.main()
