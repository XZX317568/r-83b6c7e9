using System;
using System.IO;
using System.Linq;
using ProbablyStolen.Port;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class IOSSpriteResources
{
    private const string ReportPath = "docs/evidence/resource-sprite-map.json";
    private const string AssetPath = "Assets/Resources/iOSPort/ResourceSprites.asset";
    [Serializable] private class Source { public Row[] entries; public string[] errors; }
    [Serializable] private class Row { public string resourcePath, name, guid, assetPath; public long fileId; }

    [MenuItem("Tools/iOS Port/Restore Resource Sprite Index")]
    public static void Rebuild()
    {
        var source = ReadSource();
        var entries = source.entries.Select(row => new RestoredSpriteResources.Entry {
            resourcePath = row.resourcePath, sprite = Resolve(row)
        }).ToArray();
        if (!AssetDatabase.IsValidFolder("Assets/Resources/iOSPort")) AssetDatabase.CreateFolder("Assets/Resources", "iOSPort");
        var asset = AssetDatabase.LoadAssetAtPath<RestoredSpriteResources>(AssetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<RestoredSpriteResources>();
            AssetDatabase.CreateAsset(asset, AssetPath);
        }
        asset.entries = entries;
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        Validate();
    }

    public static void Validate()
    {
        var source = ReadSource();
        var asset = AssetDatabase.LoadAssetAtPath<RestoredSpriteResources>(AssetPath);
        if (asset == null || asset.entries.Length != source.entries.Length) throw new BuildFailedException("Resource sprite index missing/incomplete");
        for (int i = 0; i < source.entries.Length; i++)
        {
            var row = source.entries[i];
            if (asset.entries[i].resourcePath != row.resourcePath || asset.entries[i].sprite != Resolve(row))
                throw new BuildFailedException("Resource sprite mapping changed: " + row.resourcePath + "/" + row.name);
        }
        UnityEngine.Debug.Log("[iOSPort] Original resource sprite references verified: " + source.entries.Length);
    }

    private static Source ReadSource()
    {
        var source = JsonUtility.FromJson<Source>(File.ReadAllText(ReportPath));
        if (source.errors.Length != 0 || source.entries.Length != 1301)
            throw new BuildFailedException("Source resource sprite mapping is incomplete");
        return source;
    }

    private static Sprite Resolve(Row row)
    {
        string path = AssetDatabase.GUIDToAssetPath(row.guid);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (path != row.assetPath || sprite == null || sprite.name != row.name || sprite.texture == null ||
            !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long fileId) || guid != row.guid || fileId != row.fileId)
            throw new BuildFailedException("Unresolved original sprite: " + row.resourcePath + "/" + row.name);
        return sprite;
    }
}
