using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using IO = System.IO;

/// <summary>Uses imported production assets, not a substitute fixture scene.</summary>
public static class IOSProjectValidation
{
    public static readonly string[] RequiredScenes = {
        "Assets/Scenes/EmporiumMenu.unity", "Assets/Scenes/InventoryScene.unity"
    };
    private static readonly Dictionary<string, string> RequiredPackages = new Dictionary<string, string> {
        { "com.unity.ugui", "1.0.0" }, { "com.unity.textmeshpro", "3.0.6" },
        { "com.unity.localization", "1.4.5" }, { "com.unity.addressables", "1.21.21" },
        { "com.unity.scriptablebuildpipeline", "1.21.23" }, { "com.unity.nuget.newtonsoft-json", "3.0.2" },
        { "com.unity.burst", "1.6.6" }, { "com.unity.mathematics", "1.2.6" }
    };
    private static readonly Regex ScriptReference = new Regex(@"m_Script:\s*\{fileID:\s*(-?\d+),\s*guid:\s*([a-f0-9]{32}),\s*type:\s*3\}");

    [Serializable]
    private class Report
    {
        public string unityVersion;
        public string target;
        public bool includesResources;
        public int scriptReferences;
        public int prefabs;
        public int scenes;
        public string[] errors;
    }

    [MenuItem("Tools/iOS Port/Validate Imported Structure")]
    public static void ValidateStructure() { Validate(false); }

    public static void Validate(bool includeResources)
    {
        var errors = new List<string>();
        var report = new Report { unityVersion = Application.unityVersion,
            target = EditorUserBuildSettings.activeBuildTarget.ToString(), includesResources = includeResources };
        if (Application.unityVersion != "2021.3.45f2") errors.Add("Required Unity: 2021.3.45f2");
        var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
        foreach (var expected in RequiredPackages)
        {
            var package = packages.FirstOrDefault(p => p.name == expected.Key);
            if (package == null || package.version != expected.Value)
                errors.Add("Package version mismatch: " + expected.Key + " expected " + expected.Value);
        }
        if (!File.Exists("Packages/packages-lock.json")) errors.Add("Unity-generated Packages/packages-lock.json is missing");
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (!scenes.SequenceEqual(RequiredScenes)) errors.Add("Build scene order must be EmporiumMenu, InventoryScene");

        var guidPaths = new Dictionary<string, string>();
        foreach (var meta in IO.Directory.EnumerateFiles("Assets", "*.meta", SearchOption.AllDirectories))
        {
            var guid = Regex.Match(File.ReadAllText(meta), @"(?m)^guid: ([a-f0-9]{32})").Groups[1].Value;
            if (guid.Length == 0) { errors.Add("Invalid meta: " + meta); continue; }
            if (guidPaths.TryGetValue(guid, out var previous)) errors.Add("Duplicate GUID: " + previous + " / " + meta);
            else guidPaths.Add(guid, meta);
        }

        var resolved = new Dictionary<string, bool>();
        foreach (var path in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/", StringComparison.Ordinal)))
        {
            if (!File.Exists(path) || AssetDatabase.IsValidFolder(path)) continue;
            if (!File.Exists(path + ".meta")) errors.Add("Missing meta: " + path);
            var extension = Path.GetExtension(path);
            if (new[] { ".unity", ".prefab", ".asset", ".controller", ".anim" }.Contains(extension))
            {
                foreach (Match reference in ScriptReference.Matches(File.ReadAllText(path)))
                {
                    report.scriptReferences++;
                    string guid = reference.Groups[2].Value, key = guid + ":" + reference.Groups[1].Value;
                    if (!resolved.TryGetValue(key, out bool valid))
                    {
                        var scriptPath = AssetDatabase.GUIDToAssetPath(guid);
                        valid = !string.IsNullOrEmpty(scriptPath) && AssetDatabase.LoadAllAssetsAtPath(scriptPath)
                            .OfType<MonoScript>().Any(script =>
                                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(script, out string actualGuid, out long id) &&
                                actualGuid == guid && id == long.Parse(reference.Groups[1].Value) && script.GetClass() != null);
                        resolved.Add(key, valid);
                    }
                    if (!valid) errors.Add("Unresolved script: " + path + " -> " + key);
                }
            }
            if (extension == ".prefab")
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) errors.Add("Cannot load prefab: " + path);
                else { CheckHierarchy(prefab, path, errors); report.prefabs++; }
            }
            if (includeResources && extension == ".shader")
            {
                if (File.ReadAllText(path).Contains("DummyShaderTextExporter")) errors.Add("Placeholder Shader: " + path);
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                if (shader == null || ShaderUtil.ShaderHasError(shader)) errors.Add("Shader import/compile error: " + path);
            }
        }

        // Never close or silently discard a user's dirty scene.
        bool dirty = false;
        for (int i = 0; i < SceneManager.sceneCount; i++) dirty |= SceneManager.GetSceneAt(i).isDirty;
        if (dirty) errors.Add("Scene validation requires saved scenes; save current edits and retry");
        else
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (var path in RequiredScenes)
                {
                    if (!File.Exists(path)) { errors.Add("Missing scene: " + path); continue; }
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    foreach (var root in scene.GetRootGameObjects()) CheckHierarchy(root, path, errors);
                    report.scenes++;
                }
            }
            finally
            {
                // Batch mode can start without a loaded scene. RestoreSceneManagerSetup
                // rejects that empty setup; create a clean empty scene in that case.
                if (setup.Any(s => s.isLoaded) && setup.Any(s => s.isActive))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        try { IOSSaveAot.Validate(); }
        catch (Exception error) { errors.Add("Save AOT: " + error.Message); }
        try { IOSInputValidation.Validate(); }
        catch (Exception error) { errors.Add("Input wiring: " + error.Message); }
        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS)
        {
            try { IOSBuildSetup.ValidateIOSPackageVersion(); }
            catch (Exception error) { errors.Add("iOS package version: " + error.Message); }
        }

        if (includeResources)
        {
            if (IO.Directory.Exists("Assets/StreamingAssets/aa/StandaloneWindows64"))
                errors.Add("Legacy Windows Addressables content is still in StreamingAssets");
            if (UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings == null)
                errors.Add("Addressables settings have not been rebuilt");
            try { IOSLocalizationRecovery.Validate(); }
            catch (Exception error) { errors.Add("Localization: " + error.Message); }
            try { IOSFontRecovery.Validate(); }
            catch (Exception error) { errors.Add("Fonts: " + error.Message); }
            try { IOSSpriteResources.Validate(); }
            catch (Exception error) { errors.Add("Resource sprites: " + error.Message); }
            try { IOSLootValidation.Validate(); }
            catch (Exception error) { errors.Add("Loot tables: " + error.Message); }
        }
        report.errors = errors.Distinct().ToArray();
        IO.Directory.CreateDirectory("Logs");
        var reportPath = "Logs/" + (includeResources ? "project-validation.json" : "structure-validation.json");
        File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
        if (report.errors.Length > 0)
            throw new BuildFailedException("Project validation failed (" + report.errors.Length + "); see " + reportPath + "\n" + string.Join("\n", report.errors.Take(30)));
        Debug.Log("[iOSPort] Validation passed: " + reportPath);
    }

    private static void CheckHierarchy(GameObject root, string assetPath, List<string> errors)
    {
        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) != 0)
                errors.Add("Missing Script: " + assetPath + " / " + transform.name);
    }
}
