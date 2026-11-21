using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using IO = System.IO;

/// <summary>Rebuilds editor collections from recovered tables without generating new keys.</summary>
public static class IOSLocalizationRecovery
{
    private const string Root = "Assets/Localization";
    private const string ExportRoot = "Assets/Resources/emporium/localization";

    [Serializable] private class TableEvidence
    {
        public string collection, locale, sharedGuid, assetGuid;
        public int entries, smartEntries;
    }
    [Serializable] private class Report
    {
        public int collections, locales, tables;
        public TableEvidence[] inventory;
    }

    [MenuItem("Tools/iOS Port/Rebuild Localization Collections")]
    public static void Rebuild()
    {
        if (!File.Exists("docs/evidence/localization-preparation.json") ||
            !File.ReadAllText("docs/evidence/localization-preparation.json").Contains("\"applied\": true"))
            throw new BuildFailedException("Run tools/Prepare-Localization.ps1 -Apply after its complete preflight.");
        if (AssetDatabase.IsValidFolder(ExportRoot))
        {
            if (AssetDatabase.IsValidFolder(Root)) throw new BuildFailedException("Both localization roots exist; inspect before merging.");
            string error = AssetDatabase.MoveAsset(ExportRoot, Root);
            if (!string.IsNullOrEmpty(error)) throw new BuildFailedException(error);
        }
        if (!AssetDatabase.IsValidFolder(Root)) throw new BuildFailedException("Localization source missing.");
        var tables = LoadAll<StringTable>();
        var shared = LoadAll<SharedTableData>();
        var locales = LoadAll<Locale>();
        var settings = LoadAll<LocalizationSettings>();
        if (tables.Length != 154 || shared.Length != 14 || locales.Length != 11 || settings.Length != 1)
            throw new BuildFailedException($"Unexpected source inventory: {tables.Length} tables, {shared.Length} shared, {locales.Length} locales, {settings.Length} settings");
        var serialized = tables.Cast<UnityEngine.Object>().Concat(shared).Concat(locales).Concat(settings)
            .ToDictionary(o => o, EditorJsonUtility.ToJson);
        foreach (var data in shared)
        {
            if (AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(data)) != data.TableCollectionNameGuid.ToString("N"))
                throw new BuildFailedException("SharedData asset GUID does not match original table identity: " + data.name);
            var group = tables.Where(t => t.SharedData == data).ToArray();
            if (group.Length != 11 || group.Select(t => t.LocaleIdentifier.Code).Distinct().Count() != 11)
                throw new BuildFailedException("Expected one table per locale: " + data.name);
            foreach (var table in group)
            {
                if (table.Values.Any(e => data.GetEntry(e.KeyId) == null))
                    throw new BuildFailedException("Table contains unknown entry IDs: " + table.name);
            }
        }
        if (tables.Single(t => t.TableCollectionName == "Dialogue" && t.LocaleIdentifier.Code == "zh").Count != 2544)
            throw new BuildFailedException("Rev16 Chinese Dialogue must retain 2544 entries.");
        LocalizationEditorSettings.ActiveLocalizationSettings = settings[0];
        var addressables = AddressableAssetSettingsDefaultObject.GetSettings(true);
        if (addressables == null) throw new BuildFailedException("Cannot create Addressables settings.");
        foreach (var locale in locales) LocalizationEditorSettings.AddLocale(locale);
        if (!AssetDatabase.IsValidFolder(Root + "/Collections")) AssetDatabase.CreateFolder(Root, "Collections");
        foreach (var data in shared)
        {
            var group = tables.Where(t => t.SharedData == data).Cast<LocalizationTable>().ToArray();
            var path = Root + "/Collections/" + data.TableCollectionName + ".asset";
            var collection = AssetDatabase.LoadAssetAtPath<StringTableCollection>(path);
            if (collection == null)
                collection = (StringTableCollection)LocalizationEditorSettings.CreateCollectionFromLooseTables(group, path);
            if (collection == null || collection.SharedData != data || collection.Tables.Count != 11)
                throw new BuildFailedException("Collection reconstruction failed: " + path);
            collection.RefreshAddressables();
        }
        IOSAddressablesConfig.FixAddressablesPaths();
        foreach (var group in addressables.groups.Where(g => g != null))
        {
            var schema = group.GetSchema<BundledAssetGroupSchema>();
            if (schema == null) continue;
            schema.BuildPath.SetVariableByName(addressables, "Local.BuildPath");
            schema.LoadPath.SetVariableByName(addressables, "Local.LoadPath");
            EditorUtility.SetDirty(schema);
        }
        AssetDatabase.SaveAssets();
        foreach (var pair in serialized)
            if (EditorJsonUtility.ToJson(pair.Key) != pair.Value)
                throw new BuildFailedException("Recovery changed source localization content: " + pair.Key.name);
        Validate();
    }

    public static void Validate()
    {
        var tables = LoadAll<StringTable>();
        var shared = LoadAll<SharedTableData>();
        var locales = LoadAll<Locale>();
        var collections = LoadAll<StringTableCollection>();
        var addressables = AddressableAssetSettingsDefaultObject.Settings;
        if (tables.Length != 154 || shared.Length != 14 || locales.Length != 11 || collections.Length != 14 || addressables == null)
            throw new BuildFailedException("Localization recovery inventory is incomplete.");
        foreach (var asset in tables.Cast<UnityEngine.Object>().Concat(shared).Concat(locales))
        {
            var path = AssetDatabase.GetAssetPath(asset);
            if (path.Contains("/Resources/") || addressables.FindAssetEntry(AssetDatabase.AssetPathToGUID(path)) == null)
                throw new BuildFailedException("Localization asset missing from Addressables or still in Resources: " + path);
        }
        foreach (var data in shared)
        {
            if (AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(data)) != data.TableCollectionNameGuid.ToString("N"))
                throw new BuildFailedException("SharedData GUID mismatch: " + data.name);
            if (collections.Count(c => c.SharedData == data && c.Tables.Count == 11) != 1)
                throw new BuildFailedException("Missing or duplicate collection: " + data.name);
        }
        if (LocalizationEditorSettings.ActiveLocalizationSettings != LoadAll<LocalizationSettings>().Single())
            throw new BuildFailedException("Recovered localization settings are not the active settings.");
        var evidence = tables.OrderBy(t => t.TableCollectionName).ThenBy(t => t.LocaleIdentifier.Code).Select(t => new TableEvidence {
            collection = t.TableCollectionName, locale = t.LocaleIdentifier.Code, entries = t.Count,
            smartEntries = t.Values.Count(e => e.IsSmart), sharedGuid = t.SharedData.TableCollectionNameGuid.ToString("N"),
            assetGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(t))
        }).ToArray();
        IO.Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/localization-recovery.json", JsonUtility.ToJson(new Report {
            collections = collections.Length, locales = locales.Length, tables = tables.Length, inventory = evidence
        }, true));
        Debug.Log("[iOSPort] Localization reconstructed: 14 collections, 154 tables, 11 locales; content build and visual checks remain separate.");
    }

    public static void BuildAndValidateContent()
    {
        IOSProjectValidation.ValidateStructure();
        Validate();
        IOSAddressablesConfig.BuildContent();
    }

    private static T[] LoadAll<T>() where T : UnityEngine.Object => AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { Root })
        .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<T>).Where(o => o != null).ToArray();
}
