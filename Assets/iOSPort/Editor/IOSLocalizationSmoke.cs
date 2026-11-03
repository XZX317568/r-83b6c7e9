using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using IO = System.IO;

/// <summary>Batch-only PlayMode check against the built bundles using the production Localization API.</summary>
[InitializeOnLoad]
public static class IOSLocalizationSmoke
{
    private const string Running = "iOSPort.LocalizationSmoke.Running";
    private const string PreviousBuilder = "iOSPort.LocalizationSmoke.PreviousBuilder";
    private static double deadline;
    private static StringTable[] expected;
    private static AsyncOperationHandle<StringTable> pending;
    private static int index, entries;
    private static readonly List<string> errors = new List<string>();
    [Serializable] private class Report
    {
        public bool passed;
        public string mode = "Editor PlayMode / packed StandaloneWindows64 bundles";
        public int tables, entries, locales;
        public string englishSmart, chineseSmart;
        public string[] errors;
    }

    static IOSLocalizationSmoke()
    {
        if (SessionState.GetBool(Running, false)) Attach();
    }

    // Invoke without -quit: this test exits Unity after PlayMode completes.
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use a dedicated Unity batch process for this check.");
        IOSLocalizationRecovery.Validate();
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        int builder = settings.DataBuilders.FindIndex(b => b is BuildScriptPackedPlayMode);
        if (builder < 0) throw new InvalidOperationException("Packed PlayMode builder is missing.");
        SessionState.SetInt(PreviousBuilder, settings.ActivePlayModeDataBuilderIndex);
        settings.ActivePlayModeDataBuilderIndex = builder;
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Running, true);
        Attach();
        EditorApplication.EnterPlaymode();
    }

    private static void Attach()
    {
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
    }

    private static void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message);
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Running, false)) return;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Localization PlayMode exceeded 180 seconds.");
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            var initialization = LocalizationSettings.InitializationOperation;
            if (!initialization.IsDone) return;
            if (initialization.Status != AsyncOperationStatus.Succeeded) throw new Exception("Localization initialization failed", initialization.OperationException);
            if (expected == null)
            {
                if (LocalizationSettings.AvailableLocales.Locales.Count != 11) throw new Exception("Expected 11 runtime locales.");
                expected = AssetDatabase.FindAssets("t:StringTable", new[] { "Assets/Localization" }).Select(AssetDatabase.GUIDToAssetPath)
                    .Select(AssetDatabase.LoadAssetAtPath<StringTable>).OrderBy(t => t.TableCollectionName).ThenBy(t => t.LocaleIdentifier.Code).ToArray();
            }
            if (index < expected.Length)
            {
                var source = expected[index];
                if (!pending.IsValid())
                {
                    // GUID-first lookup exercises cold SharedData resolution, not just table-name lookup.
                    var locale = LocalizationSettings.AvailableLocales.GetLocale(source.LocaleIdentifier);
                    pending = LocalizationSettings.StringDatabase.GetTableAsync((TableReference)source.SharedData.TableCollectionNameGuid, locale);
                    return;
                }
                if (!pending.IsDone) return;
                if (pending.Status != AsyncOperationStatus.Succeeded || pending.Result == null) throw new Exception("Table load failed: " + source.name, pending.OperationException);
                var loaded = pending.Result;
                if (loaded == source) throw new Exception("Test loaded AssetDatabase source instead of a built bundle: " + source.name);
                if (loaded.Count != source.Count || loaded.SharedData.TableCollectionNameGuid != source.SharedData.TableCollectionNameGuid)
                    throw new Exception("Built table identity/count mismatch: " + source.name);
                foreach (var entry in source.Values)
                {
                    var actual = loaded.GetEntry(entry.KeyId);
                    if (actual == null || actual.LocalizedValue != entry.LocalizedValue || actual.IsSmart != entry.IsSmart || actual.Key != entry.Key)
                        throw new Exception("Built table entry mismatch: " + source.name + ":" + entry.KeyId);
                    entries++;
                }
                index++;
                pending = default; // The database owns the cached table handle.
                return;
            }
            var result = new Report { tables = index, entries = entries, locales = LocalizationSettings.AvailableLocales.Locales.Count };
            foreach (string code in new[] { "en", "zh" })
            {
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code);
                var source = expected.Single(t => t.TableCollectionName == "UI" && t.LocaleIdentifier.Code == code);
                var smart = source.GetEntry(64156087402496L);
                if (smart == null || !smart.IsSmart) throw new Exception("Expected original customer-count Smart String in " + code);
                var formatted = LocalizationSettings.StringDatabase.GetLocalizedString((TableReference)source.SharedData.TableCollectionNameGuid,
                    (TableEntryReference)smart.KeyId, null, FallbackBehavior.DontUseFallback, new Dictionary<string, object> { { "count", 7 } });
                if (formatted != smart.LocalizedValue.Replace("{count}", "7")) throw new Exception("Smart String substitution mismatch: " + code + " / " + formatted);
                if (code == "en") result.englishSmart = formatted; else result.chineseSmart = formatted;
            }
            Finish(result);
        }
        catch (Exception exception)
        {
            errors.Add(exception.ToString());
            Finish(new Report { tables = index, entries = entries });
        }
    }

    private static void Finish(Report report)
    {
        SessionState.SetBool(Running, false);
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        report.errors = errors.ToArray();
        report.passed = errors.Count == 0 && report.tables == 154 && report.locales == 11;
        IO.Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/localization-playmode.json", JsonUtility.ToJson(report, true));
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        settings.ActivePlayModeDataBuilderIndex = SessionState.GetInt(PreviousBuilder, 0);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Debug.Log("[iOSPort] Built-bundle localization PlayMode: " + (report.passed ? "passed" : "FAILED") + "; see Logs/localization-playmode.json");
        EditorApplication.Exit(report.passed ? 0 : 1);
    }
}
