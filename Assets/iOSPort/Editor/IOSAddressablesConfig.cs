// =============================================================================
// IOSAddressablesConfig.cs  —  Addressables 的 Local 构建/加载路径改成 iOS 形式
// -----------------------------------------------------------------------------
// 为什么需要这个文件：
//   Addressables 的 "LocalBuildPath"/"LocalLoadPath" 是 **Profile 变量**。
//   反编译出来的工程里，这两个变量通常还停在 "Library/com.unity.addressables/aa/
//   [BuildTarget]" 与 "[UnityEngine.Application.streamingAssetsPath]/aa/[BuildTarget]"
//   的默认值；一旦有人改过（或工程里根本没有 Addressables 包），iOS 构建要么打
//   不到本地 bundle，要么运行期报 "Cannot map build path to load path"。
//
// 为什么整个文件都用反射：
//   1) 本工程是 AssetRipper 还原出来的，Packages/manifest.json 里 **没有**
//      com.unity.addressables（只有一堆 Unity 内置 module），但 Assets/Plugins 下
//      又躺着 Unity.Addressables.dll。
//   2) 一旦直接 using UnityEditor.AddressableAssets，编译期就需要那个包存在；
//      包不存在时整个 Assembly-CSharp-Editor 都会编译失败，连菜单都打不开。
//   3) 用反射的话，找不到类型就只 Debug.LogError，工程照常编译、照常出包。
//
// 用法：
//   菜单 Tools/iOS Port/Fix Addressables Paths
//   或由 IOSBuildSetup.ApplyPlayerSettings() 自动调用。
// =============================================================================

using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class IOSAddressablesConfig
{
    // =========================================================================
    // 目标值
    // -------------------------------------------------------------------------
    // 注意：值里保留了 [BuildTarget] 标记。
    //   Addressables 要求“构建路径”和“加载路径”里带同一个变量标记，否则运行期
    //   无法把 BuildPath 映射到 LoadPath（报 Cannot map ... 错误）。因此这里写成
    //   .../aa/iOS/[BuildTarget]，最终会展开成 .../aa/iOS/iOS。
    //   如果你只想固定成字面量路径，把 BuildTargetToken 置为空串即可。
    // =========================================================================

    public const string BuildTargetToken = "[BuildTarget]";

    /// <summary>本地 bundle 的构建输出路径（编辑器侧）。</summary>
    public static string LocalBuildPathValue
    {
        get { return "Library/com.unity.addressables/aa/iOS/" + BuildTargetToken; }
    }

    /// <summary>本地 bundle 的运行期加载路径（App 包内 StreamingAssets/aa）。</summary>
    public static string LocalLoadPathValue
    {
        get { return "{UnityEngine.Application.streamingAssetsPath}/aa/" + BuildTargetToken; }
    }

    private const string SettingsTypeName =
        "UnityEditor.AddressableAssets.Settings.AddressableAssetSettings";

    private const string DefaultObjectTypeName =
        "UnityEditor.AddressableAssets.Settings.AddressableAssetSettingsDefaultObject";

    private const string ProfileSettingsTypeName =
        "UnityEditor.AddressableAssets.Settings.AddressableAssetProfileSettings";

    private const string BuildVarName = "LocalBuildPath";
    private const string LoadVarName = "LocalLoadPath";

    // =========================================================================
    // 菜单入口
    // =========================================================================

    [MenuItem("Tools/iOS Port/Fix Addressables Paths", false, 3)]
    public static void FixAddressablesPathsMenu()
    {
        bool ok = FixAddressablesPaths();
        EditorUtility.DisplayDialog(
            "iOS Port",
            ok
                ? "Addressables 路径已改为 iOS 形式。\n\nLocalBuildPath =\n" + LocalBuildPathValue +
                  "\n\nLocalLoadPath =\n" + LocalLoadPathValue
                : "没有找到可用的 Addressables 设置。\n\n" +
                  "如果本工程确实用不到 Addressables，这条日志可以直接忽略；\n" +
                  "否则请先通过 Package Manager 安装 com.unity.addressables。",
            "好");
    }

    // =========================================================================
    // 主流程
    // =========================================================================

    /// <summary>
    /// 把 Addressables 的 LocalBuildPath / LocalLoadPath 改成 iOS 形式。
    /// 找不到 Addressables 相关类型时只打一条 LogError，返回 false。
    /// </summary>
    public static bool FixAddressablesPaths()
    {
        Type settingsType = FindType(SettingsTypeName);
        if (settingsType == null)
        {
            Debug.LogError(
                "[iOSPort] 未找到 " + SettingsTypeName + "（工程没有安装/没有编译 Addressables）。" +
                "iOS 构建可继续，但若有 Addressables 资源请在 Package Manager 里补装后重跑本菜单。" +
                "期望值：LocalBuildPath=" + LocalBuildPathValue +
                "，LocalLoadPath=" + LocalLoadPathValue);
            return false;
        }

        object settings = GetSettingsInstance(settingsType);
        if (settings == null)
        {
            Debug.LogError("[iOSPort] 找到了 Addressables 类型但没有可用的 Settings 实例，" +
                           "请先在 Window/Asset Management/Addressables/Groups 里初始化一次。");
            return false;
        }

        object profileSettings = GetMember(settings, name: "profileSettings");
        if (profileSettings == null)
        {
            Debug.LogError("[iOSPort] AddressableAssetSettings.profileSettings 取不到。");
            return false;
        }

        string profileId = GetMember(settings, name: "activeProfileId") as string;
        if (string.IsNullOrEmpty(profileId))
        {
            Debug.LogError("[iOSPort] AddressableAssetSettings.activeProfileId 为空，无法定位 Profile。");
            return false;
        }

        Type profileType = profileSettings.GetType();
        bool buildOk = SetProfileVariable(profileSettings, profileType, profileId,
                                          BuildVarName, LocalBuildPathValue);
        bool loadOk = SetProfileVariable(profileSettings, profileType, profileId,
                                         LoadVarName, LocalLoadPathValue);

        if (!buildOk && !loadOk)
        {
            Debug.LogError("[iOSPort] LocalBuildPath / LocalLoadPath 均未能写入，请手动在 " +
                           "Addressables Profiles 窗口里修改。期望值：" +
                           LocalBuildPathValue + " / " + LocalLoadPathValue);
            return false;
        }

        try
        {
            if (settings is UnityEngine.Object unityObj)
            {
                EditorUtility.SetDirty(unityObj);
            }
            AssetDatabase.SaveAssets();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 保存 Addressables 设置失败：" + e.Message);
        }

        Debug.Log("[iOSPort] Addressables 路径已更新：\n  " + BuildVarName + " = " +
                  LocalBuildPathValue + "\n  " + LoadVarName + " = " + LocalLoadPathValue);
        return buildOk && loadOk;
    }

    // =========================================================================
    // 反射工具
    // =========================================================================

    /// <summary>在当前 AppDomain 的所有程序集里按全名找类型（找不到返回 null）。</summary>
    private static Type FindType(string fullName)
    {
        Type t = Type.GetType(fullName);
        if (t != null)
        {
            return t;
        }

        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            Assembly asm = assemblies[i];
            if (asm == null)
            {
                continue;
            }
            try
            {
                t = asm.GetType(fullName, false);
            }
            catch (Exception)
            {
                t = null;
            }
            if (t != null)
            {
                return t;
            }
        }

        // 再兜底扫一遍“包含 Addressables 字样的程序集”
        for (int i = 0; i < assemblies.Length; i++)
        {
            Assembly asm = assemblies[i];
            if (asm == null)
            {
                continue;
            }
            string name = asm.GetName().Name;
            if (name.IndexOf("Addressables", StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }
            Type[] types;
            try
            {
                types = asm.GetTypes();
            }
            catch (Exception)
            {
                continue;
            }
            for (int k = 0; k < types.Length; k++)
            {
                if (types[k] != null && types[k].FullName == fullName)
                {
                    return types[k];
                }
            }
        }

        return null;
    }

    /// <summary>拿到 AddressableAssetSettings 实例：先试默认对象，再试 AssetDatabase 全库搜索。</summary>
    private static object GetSettingsInstance(Type settingsType)
    {
        Type defaultObjType = FindType(DefaultObjectTypeName);
        if (defaultObjType != null)
        {
            // 1) 静态属性 Settings
            object value = GetMember(null, staticOn: defaultObjType, name: "Settings");
            if (value != null)
            {
                return value;
            }

            // 2) 静态方法 GetSettings(bool create)
            try
            {
                MethodInfo getter = defaultObjType.GetMethod(
                    "GetSettings",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new[] { typeof(bool) },
                    null);
                if (getter != null)
                {
                    object created = getter.Invoke(null, new object[] { false });
                    if (created != null)
                    {
                        return created;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[iOSPort] 调用 AddressableAssetSettingsDefaultObject.GetSettings 失败：" +
                                 InnerMessage(e));
            }
        }

        // 3) 全库搜索
        try
        {
            string[] guids = AssetDatabase.FindAssets("t:" + settingsType.Name);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath(path, settingsType);
                if (asset != null)
                {
                    return asset;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 全库搜索 AddressableAssetSettings 失败：" + e.Message);
        }

        return null;
    }

    /// <summary>读属性/字段（静态成员传 instance=null 并给出 staticOn）。</summary>
    private static object GetMember(object instance, Type staticOn = null, string name = null)
    {
        // 该重载专供静态属性读取
        if (staticOn != null && name != null)
        {
            PropertyInfo sp = staticOn.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
            if (sp != null)
            {
                try
                {
                    return sp.GetValue(null, null);
                }
                catch (Exception)
                {
                    // 继续尝试字段
                }
            }
            FieldInfo sf = staticOn.GetField(name, BindingFlags.Public | BindingFlags.Static);
            if (sf != null)
            {
                try
                {
                    return sf.GetValue(null);
                }
                catch (Exception)
                {
                    return null;
                }
            }
            return null;
        }

        if (instance == null)
        {
            return null;
        }

        Type type = instance.GetType();
        PropertyInfo prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        if (prop != null)
        {
            try
            {
                return prop.GetValue(instance, null);
            }
            catch (Exception)
            {
                // 落到字段
            }
        }

        FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance);
        if (field != null)
        {
            try
            {
                return field.GetValue(instance);
            }
            catch (Exception)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>
    /// 写一个 Profile 变量。
    /// Addressables 的实际签名：
    ///   string GetVariableByName(string variablesName)                // 返回变量 id
    ///   void   SetValue(string profileId, string variableId, string value)
    /// 兼容旧版可能的其它命名，逐个尝试。
    /// </summary>
    private static bool SetProfileVariable(object profileSettings, Type profileType,
                                           string profileId, string varName, string value)
    {
        // 1) 先看当前值，已经正确就不折腾
        object current = TryGetValueByName(profileSettings, profileType, varName);
        if (current is string currentStr && currentStr == value)
        {
            Debug.Log("[iOSPort] " + varName + " 已经是目标值，跳过。");
            return true;
        }

        // 2) 取变量 id
        string variableId = null;
        try
        {
            MethodInfo getter = profileType.GetMethod(
                "GetVariableByName",
                BindingFlags.Public | BindingFlags.Instance,
                null,
                new[] { typeof(string) },
                null);
            if (getter != null)
            {
                variableId = getter.Invoke(profileSettings, new object[] { varName }) as string;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] GetVariableByName(" + varName + ") 失败：" + InnerMessage(e));
        }

        if (string.IsNullOrEmpty(variableId))
        {
            Debug.LogWarning("[iOSPort] 找不到 Profile 变量 " + varName + "（可能这个工程用的是自定义变量名）。");
            return false;
        }

        // 3) 写值
        try
        {
            MethodInfo setter = profileType.GetMethod(
                "SetValue",
                BindingFlags.Public | BindingFlags.Instance,
                null,
                new[] { typeof(string), typeof(string), typeof(string) },
                null);
            if (setter != null)
            {
                setter.Invoke(profileSettings, new object[] { profileId, variableId, value });
                return true;
            }

            Debug.LogWarning("[iOSPort] 未找到 AddressableAssetProfileSettings.SetValue(string,string,string)。");
            return false;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[iOSPort] 写 " + varName + " 失败：" + InnerMessage(e));
            return false;
        }
    }

    private static object TryGetValueByName(object profileSettings, Type profileType, string varName)
    {
        try
        {
            MethodInfo getter = profileType.GetMethod(
                "GetValueByName",
                BindingFlags.Public | BindingFlags.Instance,
                null,
                new[] { typeof(string) },
                null);
            if (getter != null)
            {
                // 有单参重载：按“当前激活 profile 的变量名”取值
                return getter.Invoke(profileSettings, new object[] { varName });
            }
        }
        catch (Exception)
        {
            // 忽略：只是优化路径
        }

        return null;
    }

    private static string InnerMessage(Exception e)
    {
        if (e is TargetInvocationException tie && tie.InnerException != null)
        {
            return tie.InnerException.Message;
        }
        return e.Message;
    }
}
