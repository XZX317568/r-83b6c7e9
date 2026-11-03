using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProbablyStolen.Port
{
    // AssetRipper flattens Resources subassets. Preserve the original path/name contract
    // with exact references to the exported native sprites, including packed UVs and borders.
    public sealed class RestoredSpriteResources : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string resourcePath;
            public Sprite sprite;
        }
        public Entry[] entries = new Entry[0];
        private static RestoredSpriteResources instance;
        private static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>(StringComparer.OrdinalIgnoreCase);

        private static RestoredSpriteResources Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<RestoredSpriteResources>("iOSPort/ResourceSprites");
                if (instance == null) throw new InvalidOperationException("Restored resource sprite index is missing; run IOSSpriteResources.Rebuild.");
                return instance;
            }
        }

        public static Sprite[] LoadAll(string path)
        {
            path = path.Replace('\\', '/').TrimEnd('/');
            if (cache.TryGetValue(path, out var found)) return found;
            found = Instance.entries.Where(e => string.Equals(e.resourcePath, path, StringComparison.OrdinalIgnoreCase) ||
                e.resourcePath.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase)).Select(e => e.sprite).ToArray();
            // Preserve loading of new resources that are not part of the recovered original.
            if (found.Length == 0) found = Resources.LoadAll<Sprite>(path);
            cache[path] = found;
            return found;
        }

        public static Sprite Load(string path)
        {
            var entry = Instance.entries.FirstOrDefault(e => string.Equals(e.resourcePath, path, StringComparison.OrdinalIgnoreCase));
            return entry == null ? Resources.Load<Sprite>(path) : entry.sprite;
        }

        public static string OriginalAtlasPath(Sprite sprite)
        {
            return Instance.entries.FirstOrDefault(e => e.sprite == sprite)?.resourcePath;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { instance = null; cache.Clear(); }
    }
}
