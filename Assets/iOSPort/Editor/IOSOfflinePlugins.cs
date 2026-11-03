using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

/// <summary>Exclude verified unused/editor-only binaries, not gameplay components.</summary>
public sealed class IOSOfflinePlugins : IDisposable
{
    // Animation has no serialized or managed consumers in this game. Its exported
    // Editor Burst direct-call initializer cannot run in a player. PixelPerfect is used and stays.
    public static readonly string[] Excluded = {
        "Unity.2D.Animation.Runtime", "SingularityGroup.HotReload.Runtime", "SingularityGroup.HotReload.Runtime.Public"
    };
    private readonly PluginImporter[] plugins;

    public IOSOfflinePlugins()
    {
        plugins = Excluded.Select(name => AssetImporter.GetAtPath("Assets/Plugins/" + name + ".dll") as PluginImporter).ToArray();
        if (plugins.Any(p => p == null)) throw new BuildFailedException("Offline plugin inventory changed; review exclusion policy.");
        // Fail if later work introduces a real consumer rather than silently breaking it.
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic || Excluded.Contains(assembly.GetName().Name)) continue;
            foreach (var reference in assembly.GetReferencedAssemblies())
                if (Excluded.Contains(reference.Name))
                    throw new BuildFailedException("Offline exclusion has a managed consumer: " + assembly.GetName().Name + " -> " + reference.Name);
        }
        foreach (var plugin in plugins)
        {
            string guid = AssetDatabase.AssetPathToGUID(plugin.assetPath);
            foreach (var path in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/", StringComparison.Ordinal) &&
                new[] { ".unity", ".prefab", ".asset", ".controller", ".anim" }.Contains(Path.GetExtension(p))))
                if (File.ReadAllText(path).Contains("guid: " + guid))
                    throw new BuildFailedException("Offline exclusion has an asset consumer: " + path + " -> " + plugin.assetPath);
        }
        // extraScriptingDefines does not remove already imported precompiled DLLs in 2021.3.
        // The public per-build callback filters the artifact without changing desktop import settings.
        foreach (var plugin in plugins) plugin.SetIncludeInBuildDelegate(path => false);
    }

    public void Dispose()
    {
        foreach (var plugin in plugins) plugin.SetIncludeInBuildDelegate(null);
    }

    public static void ValidateWindowsOutput(string output)
    {
        string managed = Path.Combine(Path.GetDirectoryName(output), Path.GetFileNameWithoutExtension(output) + "_Data", "Managed");
        foreach (var name in Excluded)
            if (File.Exists(Path.Combine(managed, name + ".dll")))
                throw new BuildFailedException("Excluded plugin remains in player: " + name);
    }
}
