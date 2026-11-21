using System;
using System.IO;
using UnityEngine;

namespace ItemDetails
{
    /// <summary>One statically linked author mod, with its original settings and lifecycle. No DLL loading or Harmony.</summary>
    internal static class StaticPort
    {
        internal const string Id = "item_details";
        internal static LoadedMod Mod { get; private set; }
        internal static bool HooksReady { get; private set; }
        internal static bool Enabled => Mod != null && Mod.IsEnabled;
        internal static bool IsBundled(string id) => ProbablyStolen.Port.PortPlatform.Offline && id == Id;

        internal static void Initialize()
        {
            if (!ProbablyStolen.Port.PortPlatform.Offline || Mod != null) return;
            var manifest = new ModManifest {
                ID = Id, Name = "Item Details / 物品详情", Author = "Nwflower（千川白浪）",
                ModVersion = "0.7.5", Description = "离线内置作者版：物品信息、鉴定与扫描、机器/液体详情及顾客提示。源码与 AGPL-3.0 许可随工程保留。",
                GameVersions = new System.Collections.Generic.List<string> { "0.46" }
            };
            var entry = new ModEntry();
            Mod = new LoadedMod { Manifest = manifest, Instance = entry, Assembly = typeof(ModEntry).Assembly,
                Source = ModSource.Local, TrustState = ModTrustState.Match,
                TrustNote = "Statically bundled author source; no external assembly execution" };
            entry.Init(manifest);
            ModLoader.RegisterBundledMod(Mod);
            if (!ES3.KeyExists("port_item_details_defaults_v1"))
            {
                // This is an information mod, enabled once on first install. Later choices always win.
                ModLoader.SetModEnabled(Id, true);
                ES3.Save("port_item_details_defaults_v1", true);
            }
            else SetEnabled(ModLoader.EnabledMods.Contains(Id));
            Debug.Log("[iOSPort] Static Item Details 0.7.5 registered; enabled=" + Enabled);
        }

        internal static void SetEnabled(bool enabled)
        {
            if (Mod == null || Mod.IsEnabled == enabled) return;
            HooksReady = false;
            Mod.LoadError = null;
            if (!enabled)
            {
                Mod.IsEnabled = false;
                Mod.Instance.OnDisable();
                return;
            }
            Mod.IsEnabled = true;
            try { Mod.Instance.OnEnable(); }
            catch (Exception ex) { Fail(ex); throw; }
        }

        internal static void MarkReady()
        {
            if (Enabled) HooksReady = true;
        }

        internal static void Fail(Exception ex)
        {
            HooksReady = false;
            if (Mod == null) return;
            Mod.IsEnabled = false;
            Mod.LoadError = ex.ToString();
            Mod.Instance.OnDisable();
            Debug.LogError("[iOSPort] Static Item Details activation failed: " + ex);
        }

        internal static string ReadBundledText(string modId, string relativePath)
        {
            if (modId != Id || !relativePath.StartsWith("Localization/", StringComparison.Ordinal) ||
                relativePath.Contains("..") || relativePath.Contains("\\"))
                throw new ArgumentException("Not an Item Details bundled localization path", nameof(relativePath));
            string name = Path.GetFileNameWithoutExtension(relativePath);
            var asset = Resources.Load<TextAsset>("PortMods/ItemDetails/Localization/" + name);
            return asset != null ? asset.text : null;
        }
    }
}
