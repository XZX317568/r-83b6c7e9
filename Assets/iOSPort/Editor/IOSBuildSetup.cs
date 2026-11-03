// =============================================================================
// IOSBuildSetup.cs  —  PlayerSettings 一键切换为 iOS + 命令行构建入口
// -----------------------------------------------------------------------------
// 放置位置必须是 Assets 下的 Editor 目录（这里是 Assets/iOSPort/Editor），
// 这样它才会被编进 Assembly-CSharp-Editor，并且不会污染运行时包体。
//
// 用法：
//   1) 编辑器菜单：Tools/iOS Port/Apply Player Settings
//   2) 编辑器菜单：Tools/iOS Port/Build iOS (Xcode Project)
//   3) 命令行（CI / 本机 batchmode）：
//        Unity.exe -batchmode -quit -projectPath <工程> \
//          -executeMethod IOSBuildSetup.BuildIOS \
//          -logFile -
//      产物：<工程>/build/ios/UnityProject/Unity-iPhone.xcodeproj
//
// 设计原则：
//   * 只用 Unity 2021.3 稳定存在的公开 API 直接调用；
//   * 对“可能被改动/内部化”的成员（stripEngineCode、iOS 架构、
//     Xcode 构建配置等）一律走反射，并在失败时只打日志，绝不抛异常中断构建；
//   * 整个文件不依赖 Addressables 的编译期引用（那是 IOSAddressablesConfig 的活）。
// =============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class IOSBuildSetup
{
    // =========================================================================
    // 常量
    // =========================================================================

    /// <summary>iOS Bundle Identifier。</summary>
    public const string BundleIdentifier = "com.qqg.probablystolen";

    /// <summary>产品名（显示在 iPad 桌面上）。</summary>
    public const string ProductName = "Probably Stolen";

    /// <summary>iOS 最低系统版本。</summary>
    public const string MinIOSVersion = "12.0";

    /// <summary>构建输出目录（相对工程根目录）。iOS 目标下这是一整个目录。</summary>
    public const string IOSBuildOutputDir = "build/ios/UnityProject";

    /// <summary>兜底场景清单：EditorBuildSettings 为空时用这两张图。</summary>
    private static readonly string[] FallbackScenes =
    {
        "Assets/Scenes/EmporiumMenu.unity",
        "Assets/Scenes/InventoryScene.unity",
    };

    private const string AutoApplyPrefKey = "iOSPort.AutoApplyOnLoad";

    // =========================================================================
    // 1. 菜单入口
    // =========================================================================

    [MenuItem("Tools/iOS Port/Apply Player Settings", false, 1)]
    public static void ApplyPlayerSettingsMenu()
    {
        ApplyPlayerSettings();
        EditorUtility.DisplayDialog(
            "iOS Port",
            "PlayerSettings 已切换为 iOS 配置。\n\n" +
            "Bundle ID: " + BundleIdentifier + "\n" +
            "最低系统: iOS " + MinIOSVersion + "\n" +
            "架构: ARM64 / IL2CPP / Metal / 横屏两向",
            "好");
    }

    [MenuItem("Tools/iOS Port/Build iOS (Xcode Project)", false, 2)]
    public static void BuildIOSMenu()
    {
        BuildIOS();
    }

    [MenuItem("Tools/iOS Port/Toggle Auto-Apply On Load", false, 20)]
    public static void ToggleAutoApply()
    {
        bool current = EditorPrefs.GetBool(AutoApplyPrefKey, false);
        EditorPrefs.SetBool(AutoApplyPrefKey, !current);
        Debug.Log("[iOSPort] 启动时自动应用 PlayerSettings = " + (!current));
    }

    // =========================================================================
    // 2. 核心：改写 PlayerSettings
    // =========================================================================

    /// <summary>
    /// 把当前工程的 PlayerSettings 改成 iOS 可构建的状态。
    /// 幂等：重复调用不会产生副作用。
    /// </summary>
    public static void ApplyPlayerSettings()
    {
        Debug.Log("[iOSPort] 开始应用 iOS PlayerSettings ...");

        PlayerSettings.productName = ProductName;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, BundleIdentifier);

        // ---- API 兼容级别：.NET Standard 2.0（Mono/IL2CPP 都可用）----
        try
        {
            PlayerSettings.SetApiCompatibilityLevel(
                BuildTargetGroup.iOS, ApiCompatibilityLevel.NET_Standard_2_0);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 设置 ApiCompatibilityLevel 失败：" + e.Message);
        }

        // ---- 脚本后端：IL2CPP（iOS 只支持 IL2CPP）----
        try
        {
            PlayerSettings.SetScriptingBackend(
                BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 设置 ScriptingBackend 失败：" + e.Message);
        }

        // ---- iOS 专有：最低系统版本 / 设备 SDK / 设备族 / 全屏 ----
        try
        {
            PlayerSettings.iOS.targetOSVersionString = MinIOSVersion;
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.requiresFullScreen = true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 设置 iOS 平台选项失败：" + e.Message);
        }

        // ---- 图形 API：只要 Metal ----
        try
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 设置 Metal 失败：" + e.Message);
        }

        // ---- 横屏两向 ----
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        // ---- 架构：ARM64（走反射，2021.3 里 iOS 架构相关 API 可能被隐藏）----
        TrySetIOSArchitectureArm64();

        // ---- stripEngineCode = false（反编译工程大量引用第三方 DLL，
        //      引擎代码裁剪极易切掉被反射调用的类型，先关掉最稳）----
        TrySetStripEngineCode(false);

        // ---- 顺便让 Xcode 侧默认出 Release 配置 ----
        TrySetXcodeBuildConfigRelease();

        AssetDatabase.SaveAssets();

        // ---- Addressables 路径（若工程装了 Addressables 才生效）----
        try
        {
            IOSAddressablesConfig.FixAddressablesPaths();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 修正 Addressables 路径失败（可忽略）：" + e.Message);
        }

        Debug.Log("[iOSPort] iOS PlayerSettings 应用完成。");
    }

    // =========================================================================
    // 3. 反射辅助：不确定的 API 全部走这里
    // =========================================================================

    private static void TrySetIOSArchitectureArm64()
    {
        // 2021.3 的公开签名是 PlayerSettings.SetArchitecture(BuildTargetGroup, int)，
        // iOS 下 1 = ARM64。签名若变化就只打日志。
        try
        {
            MethodInfo setter = typeof(PlayerSettings).GetMethod(
                "SetArchitecture",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(BuildTargetGroup), typeof(int) },
                null);

            if (setter != null)
            {
                setter.Invoke(null, new object[] { BuildTargetGroup.iOS, 1 });
                Debug.Log("[iOSPort] iOS 架构已设置为 ARM64。");
                return;
            }

            Debug.Log("[iOSPort] 未找到 PlayerSettings.SetArchitecture，跳过架构设置" +
                      "（2021.3 的 iOS 目标本身只支持 ARM64）。");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 设置 iOS 架构失败（通常无影响）：" + e.Message);
        }
    }

    private static void TrySetStripEngineCode(bool value)
    {
        try
        {
            PropertyInfo prop = typeof(PlayerSettings).GetProperty(
                "stripEngineCode", BindingFlags.Public | BindingFlags.Static);

            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value, null);
                Debug.Log("[iOSPort] stripEngineCode = " + value);
                return;
            }

            FieldInfo field = typeof(PlayerSettings).GetField(
                "stripEngineCode", BindingFlags.Public | BindingFlags.Static);

            if (field != null && field.FieldType == typeof(bool))
            {
                field.SetValue(null, value);
                Debug.Log("[iOSPort] stripEngineCode = " + value);
                return;
            }

            Debug.LogWarning("[iOSPort] 未找到 PlayerSettings.stripEngineCode，" +
                             "请在 Player Settings 面板手动取消勾选 Strip Engine Code。");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 设置 stripEngineCode 失败：" + e.Message);
        }
    }

    private static void TrySetXcodeBuildConfigRelease()
    {
        try
        {
            PropertyInfo prop = typeof(EditorUserBuildSettings).GetProperty(
                "iOSBuildConfigType", BindingFlags.Public | BindingFlags.Static);

            if (prop == null || !prop.CanWrite)
            {
                Debug.Log("[iOSPort] 未找到 iOSBuildConfigType，Xcode 侧将用默认配置。");
                return;
            }

            Type enumType = prop.PropertyType;
            object release = Enum.Parse(enumType, "Release", true);
            prop.SetValue(null, release, null);
            Debug.Log("[iOSPort] Xcode 构建配置 = Release");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 设置 Xcode 构建配置失败：" + e.Message);
        }
    }

    // =========================================================================
    // 4. 命令行构建入口
    // =========================================================================

    /// <summary>
    /// 供 -executeMethod 调用的构建入口。
    /// 失败时 EditorApplication.Exit(1)，让 CI 立刻红掉而不是静默产出半个包。
    /// </summary>
    public static void BuildIOS()
    {
        try
        {
            Debug.Log("[iOSPort] ===== BuildIOS 开始 =====");

            // 4.1 先把编辑器的活动平台切到 iOS，否则 PlayerSettings 与
            //     Shader 变体会停留在 StandaloneWindows，导出的 Xcode 工程缺资源。
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
            {
                Debug.Log("[iOSPort] 切换活动构建目标到 iOS ...");
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.iOS, BuildTarget.iOS);

                if (!switched)
                {
                    Debug.LogError("[iOSPort] 切换到 iOS 平台失败。请确认本机/CI 的 Unity " +
                                   "安装了 iOS Build Support (iOS module)。");
                    EditorApplication.Exit(1);
                    return;
                }
            }

            // 4.2 应用 PlayerSettings
            ApplyPlayerSettings();

            // 4.3 收集场景
            string[] scenes = CollectScenes();
            if (scenes.Length == 0)
            {
                Debug.LogError("[iOSPort] 没有任何可构建场景，构建中止。");
                EditorApplication.Exit(1);
                return;
            }

            // 4.4 输出目录
            string projectRoot = GetProjectRootDir();
            string outputDir = Path.Combine(projectRoot, IOSBuildOutputDir);
            if (DirExists(outputDir))
            {
                Debug.Log("[iOSPort] 清空旧输出目录：" + outputDir);
                try
                {
                    DirDeleteRecursive(outputDir);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[iOSPort] 清理旧产物失败（继续）：" + e.Message);
                }
            }
            DirCreate(outputDir);

            // 4.5 构建
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputDir,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None,
            };

            Debug.Log("[iOSPort] 开始 BuildPlayer，输出：" + outputDir);
            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report == null)
            {
                Debug.LogError("[iOSPort] BuildPipeline 返回 null，构建失败。");
                EditorApplication.Exit(1);
                return;
            }

            BuildSummary summary = report.summary;
            Debug.Log("[iOSPort] 构建结果：" + summary.result +
                      "，总大小：" + summary.totalSize + " 字节" +
                      "，错误：" + summary.totalErrors +
                      "，警告：" + summary.totalWarnings);

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("[iOSPort] 构建失败：" + summary.result);
                EditorApplication.Exit(1);
                return;
            }

            string xcodeProj = Path.Combine(outputDir, "Unity-iPhone.xcodeproj");
            if (!DirExists(xcodeProj))
            {
                Debug.LogError("[iOSPort] 构建报告成功但找不到 " + xcodeProj +
                               "，产物不完整。");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log("[iOSPort] ===== BuildIOS 成功：" + xcodeProj + " =====");
            // 成功时不主动 Exit(0)：让调用方（game-ci 或 Unity -quit）自己收尾，
            // 否则 CI 的后续步骤拿不到退出码/产物。
        }
        catch (Exception e)
        {
            Debug.LogError("[iOSPort] BuildIOS 异常：" + e);
            EditorApplication.Exit(1);
        }
    }

    private static string[] CollectScenes()
    {
        List<string> list = new List<string>();

        EditorBuildSettingsScene[] configured = EditorBuildSettings.scenes;
        if (configured != null)
        {
            for (int i = 0; i < configured.Length; i++)
            {
                EditorBuildSettingsScene scene = configured[i];
                if (scene == null || !scene.enabled || string.IsNullOrEmpty(scene.path))
                {
                    continue;
                }
                if (!list.Contains(scene.path))
                {
                    list.Add(scene.path);
                }
            }
        }

        if (list.Count == 0)
        {
            Debug.LogWarning("[iOSPort] EditorBuildSettings 为空，使用内置兜底场景清单。");
            for (int i = 0; i < FallbackScenes.Length; i++)
            {
                if (File.Exists(Path.Combine(
                        GetProjectRootDir(),
                        FallbackScenes[i])))
                {
                    list.Add(FallbackScenes[i]);
                }
                else
                {
                    Debug.LogWarning("[iOSPort] 兜底场景不存在：" + FallbackScenes[i]);
                }
            }
        }

        // 主场景必须排第一：EmporiumMenu 是启动菜单
        int menuIndex = list.IndexOf("Assets/Scenes/EmporiumMenu.unity");
        if (menuIndex > 0)
        {
            string first = list[menuIndex];
            list.RemoveAt(menuIndex);
            list.Insert(0, first);
        }

        Debug.Log("[iOSPort] 构建场景清单（" + list.Count + " 个）：" +
                  string.Join(", ", list.ToArray()));
        return list.ToArray();
    }

    // =========================================================================
    // 文件系统辅助
    // -------------------------------------------------------------------------
    // 坑：本工程的游戏代码里存在命名空间 Directory
    // （Assets/Scripts/Assembly-CSharp/Directory/Item/Behaviour/Target/…），
    // 而编辑器脚本默认在全局命名空间里活动，于是裸写 Directory.XXX 会被解析成
    // “命名空间 Directory”而不是 System.IO.Directory，编译报 CS0234。
    // 因此这里统一用 global:: 全限定的 System.IO.Directory 包一层。
    // =========================================================================

    /// <summary>工程根目录（Assets 的上一级），末尾不带分隔符。</summary>
    private static string GetProjectRootDir()
    {
        return global::System.IO.Directory.GetParent(Application.dataPath).FullName;
    }

    private static bool DirExists(string path)
    {
        return global::System.IO.Directory.Exists(path);
    }

    private static void DirCreate(string path)
    {
        global::System.IO.Directory.CreateDirectory(path);
    }

    private static void DirDeleteRecursive(string path)
    {
        global::System.IO.Directory.Delete(path, true);
    }
}

// =============================================================================
// 启动自动应用（可选）
// -----------------------------------------------------------------------------
// 默认关闭。打开方式：菜单 Tools/iOS Port/Toggle Auto-Apply On Load。
// 打开后，每次编辑器域重载都会自动 Apply 一次，省得手动点菜单。
// 关闭是为了不干扰“只想用 Windows 版自测”的日常流程。
// =============================================================================

[InitializeOnLoad]
internal static class IOSPortAutoApply
{
    static IOSPortAutoApply()
    {
        if (!EditorPrefs.GetBool("iOSPort.AutoApplyOnLoad", false))
        {
            return;
        }

        EditorApplication.delayCall += () =>
        {
            try
            {
                IOSBuildSetup.ApplyPlayerSettings();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[iOSPort] 自动应用 PlayerSettings 失败：" + e.Message);
            }
        };
    }
}
