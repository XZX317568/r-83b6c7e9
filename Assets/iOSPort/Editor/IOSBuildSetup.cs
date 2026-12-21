using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using IO = System.IO;

public static class IOSBuildSetup
{
    [Serializable] private class BuildEvidence
    {
        public string unity, target, result, output, company, product, scriptingBackend, bundleVersion, buildNumber;
        public long bytes;
        public double seconds;
        public bool offline;
    }
    public const string BundleIdentifier = "com.qqg.probablystolen";
    public const string ProductName = "Probably Stolen";
    public const string MinIOSVersion = "12.0";
    // Packaging version only; the original desktop/game version is 0.46D.
    public const string IOSBundleVersion = "0.46.0";
    public const string IOSBuildOutputDir = "build/ios/UnityProject";

    [MenuItem("Tools/iOS Port/Apply Player Settings")]
    public static void ApplyPlayerSettingsMenu() { ApplyPlayerSettings(); }

    // Fixed 2021.3 public APIs: a failed required setting must fail the build.
    public static void ApplyPlayerSettings()
    {
        PlayerSettings.productName = ProductName;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, BundleIdentifier);
        PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.iOS, ApiCompatibilityLevel.NET_Standard);
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetArchitecture(BuildTargetGroup.iOS, 1);
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.iOS, ManagedStrippingLevel.Low);
        PlayerSettings.stripEngineCode = false;
        PlayerSettings.iOS.targetOSVersionString = MinIOSVersion;
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPadOnly;
        PlayerSettings.iOS.requiresFullScreen = true;
        PlayerSettings.iOS.appleEnableAutomaticSigning = false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        EditorUserBuildSettings.iOSXcodeBuildConfig = XcodeBuildConfig.Release;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/iOS Port/Validate Project")]
    public static void ValidateProject() { IOSProjectValidation.Validate(true); }

    [MenuItem("Tools/iOS Port/Build iOS (Xcode Project)")]
    public static void BuildIOSMenu() { BuildIOS(); }

    public static void BuildIOS()
    {
        RunBuild(() => WithIOSPackageVersion(() =>
        {
            RequireTarget(BuildTarget.iOS);
            ApplyPlayerSettings();
            ValidateProject();
            IOSInputSmoke.Run();
            IOSAddressablesConfig.BuildContent();
            Build(IOSBuildOutputDir, BuildTarget.iOS);
            if (!IO.Directory.Exists(Path.Combine(IOSBuildOutputDir, "Unity-iPhone.xcodeproj")) ||
                !IO.Directory.Exists(Path.Combine(IOSBuildOutputDir, "Data")))
                throw new BuildFailedException("Xcode export lacks project or Data directory");
        }));
    }

    private static void WithIOSPackageVersion(Action action)
    {
        string previousVersion = PlayerSettings.bundleVersion, previousBuild = PlayerSettings.iOS.buildNumber;
        string run = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
        // GameCI's fixed container environment does not forward GITHUB_RUN_NUMBER.
        // Its supported customParameters input passes this explicit CLI argument.
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-portBuildNumber");
        if (index >= 0)
        {
            if (index + 1 >= args.Length) throw new BuildFailedException("Missing -portBuildNumber value");
            run = args[index + 1];
        }
        if (string.IsNullOrEmpty(run)) run = "1";
        if (!uint.TryParse(run, out var number) || number == 0)
            throw new BuildFailedException("GITHUB_RUN_NUMBER must be a positive integer for the iOS build number");
        try
        {
            PlayerSettings.bundleVersion = IOSBundleVersion;
            PlayerSettings.iOS.buildNumber = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            ValidateIOSPackageVersion();
            action();
        }
        finally
        {
            PlayerSettings.bundleVersion = previousVersion;
            PlayerSettings.iOS.buildNumber = previousBuild;
            AssetDatabase.SaveAssets();
        }
    }

    public static void ValidateIOSPackageVersion()
    {
        string version = PlayerSettings.bundleVersion;
        if (version.Length > 18 || !System.Text.RegularExpressions.Regex.IsMatch(version, @"^[0-9]+(\.[0-9]+){0,2}$"))
            throw new BuildFailedException("Invalid iOS numeric package version: " + version);
        if (!uint.TryParse(PlayerSettings.iOS.buildNumber, out var build) || build == 0)
            throw new BuildFailedException("iOS build number must be a positive integer");
    }

    // Exercise the same scope used by BuildIOS, including failure restoration,
    // without requiring the iOS module on this Windows editor.
    public static void TestIOSPackageVersion()
    {
        string version = PlayerSettings.bundleVersion, build = PlayerSettings.iOS.buildNumber, appliedBuild = null;
        WithIOSPackageVersion(() => {
            if (PlayerSettings.bundleVersion != IOSBundleVersion) throw new Exception("iOS package version was not applied");
            appliedBuild = PlayerSettings.iOS.buildNumber;
        });
        var sentinel = new InvalidOperationException("version-scope-test");
        try { WithIOSPackageVersion(() => { throw sentinel; }); }
        catch (InvalidOperationException error) { if (!ReferenceEquals(error, sentinel)) throw; }
        if (PlayerSettings.bundleVersion != version || PlayerSettings.iOS.buildNumber != build)
            throw new Exception("Original version settings were not restored");
        IO.Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/ios-package-version-smoke.json", "{\"passed\":true,\"packageVersion\":\"" + IOSBundleVersion + "\",\"buildNumber\":\"" + appliedBuild + "\",\"restoredAfterSuccessAndFailure\":true}");
        Debug.Log("[iOSPort] Package version scope passed (not Xcode export acceptance)");
    }

    [MenuItem("Tools/iOS Port/Build Windows Smoke")]
    public static void BuildWindowsSmoke()
    {
        RunBuild(() =>
        {
            RequireTarget(BuildTarget.StandaloneWindows64);
            string company = PlayerSettings.companyName, product = PlayerSettings.productName;
            var api = PlayerSettings.GetApiCompatibilityLevel(BuildTargetGroup.Standalone);
            try
            {
                // Persistent data is isolated from the original game; always restore editor settings.
                PlayerSettings.companyName = "ProbablyStolenPortTests";
                PlayerSettings.productName = "ProbablyStolen-WindowsSmoke";
                PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Standalone, ApiCompatibilityLevel.NET_Standard);
                ValidateProject();
                IOSAddressablesConfig.BuildContent();
                Build("build/windows-smoke/ProbablyStolenSmoke.exe", BuildTarget.StandaloneWindows64);
            }
            finally
            {
                PlayerSettings.companyName = company;
                PlayerSettings.productName = product;
                PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Standalone, api);
                AssetDatabase.SaveAssets();
            }
        });
    }

    private static void RequireTarget(BuildTarget target)
    {
        if (EditorUserBuildSettings.activeBuildTarget != target)
            throw new BuildFailedException("Launch Unity with -buildTarget " + target + "; do not switch target during a batch build method.");
        if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
            throw new BuildFailedException("Missing platform build support: " + target);
    }

    private static void Build(string output, BuildTarget target)
    {
        // Preserve previous exports: caller must select a fresh output workspace for another build.
        var outputDirectory = target == BuildTarget.iOS ? output : Path.GetDirectoryName(output);
        if (IO.Directory.Exists(outputDirectory) && IO.Directory.GetFileSystemEntries(outputDirectory).Length != 0)
            throw new BuildFailedException("Output is not empty; archive previous build before retrying: " + outputDirectory);
        IO.Directory.CreateDirectory(outputDirectory);
        BuildReport report;
        using (new IOSOfflinePlugins())
        report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = IOSProjectValidation.RequiredScenes, locationPathName = output,
            target = target, targetGroup = BuildPipeline.GetBuildTargetGroup(target), options = BuildOptions.None,
            // Per-build define, never persisted to ordinary desktop/Editor settings.
            extraScriptingDefines = target == BuildTarget.StandaloneWindows64 ? new[] { "PORT_OFFLINE_DESKTOP" } : new string[0]
        });
        IO.Directory.CreateDirectory("Logs");
        var evidence = new BuildEvidence { unity = Application.unityVersion, target = target.ToString(),
            output = output, company = PlayerSettings.companyName, product = PlayerSettings.productName, offline = true,
            scriptingBackend = PlayerSettings.GetScriptingBackend(BuildPipeline.GetBuildTargetGroup(target)).ToString(),
            bundleVersion = PlayerSettings.bundleVersion,
            buildNumber = target == BuildTarget.iOS ? PlayerSettings.iOS.buildNumber : "",
            result = report == null ? "No report" : report.summary.result.ToString(),
            bytes = report == null ? 0 : (long)report.summary.totalSize,
            seconds = report == null ? 0 : report.summary.totalTime.TotalSeconds };
        File.WriteAllText("Logs/build-" + target + ".json", JsonUtility.ToJson(evidence, true));
        if (report == null || report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("BuildPlayer failed; inspect the Unity log and build report");
        // Unity Services packages can auto-register their transport from this
        // StreamingAssets file even when the game's analytics entry point is a
        // no-op. Offline players must not ship that initializer/configuration:
        // the crash report showed the resulting UnityWebRequest backend abort.
        if (target == BuildTarget.iOS || target == BuildTarget.StandaloneWindows64)
            StripOfflineUnityServicesConfig(target == BuildTarget.iOS ? output : Path.GetDirectoryName(output));
        if (target == BuildTarget.StandaloneWindows64) IOSOfflinePlugins.ValidateWindowsOutput(output);
        // TMP's pre-build callbacks can mutate atlas assets. Check the resulting project too.
        IOSFontRecovery.Validate();
        Debug.Log("[iOSPort] BuildPlayer succeeded: " + output + " (not device acceptance)");
    }

    private static void StripOfflineUnityServicesConfig(string output)
    {
        if (string.IsNullOrEmpty(output) || !IO.Directory.Exists(output))
            throw new BuildFailedException("Offline build output does not exist: " + output);

        string[] configs = IO.Directory.GetFiles(output, "UnityServicesProjectConfiguration.json", SearchOption.AllDirectories);
        foreach (string config in configs)
            IO.File.Delete(config);

        string[] remaining = IO.Directory.GetFiles(output, "UnityServicesProjectConfiguration.json", SearchOption.AllDirectories);
        if (remaining.Length != 0)
            throw new BuildFailedException("Offline player still contains Unity Services configuration: " + remaining[0]);
        Debug.Log("[iOSPort] Offline build stripped UnityServicesProjectConfiguration.json (" + configs.Length + " file(s))");
    }

    private static void RunBuild(Action action)
    {
        try { action(); }
        catch (Exception error)
        {
            Debug.LogException(error);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else throw;
        }
    }
}
