// Static port of ReputationPop (声望增加显示) v1.0.0, author: User.
// Source: Mods/声望增加显示/ReputationPop.dll + Localization/*.csv (decompiled).
// StoreReputation.OnItemTraded static hook replaces the Harmony prefix/postfix pair.
using System;
using UnityEngine;

namespace ProbablyStolen.Port.BundledMods.ReputationPop
{
    internal static class StaticPort
    {
        internal const string Id = "reputation_pop";
        internal static LoadedMod Mod { get; private set; }
        internal static bool Enabled => Mod != null && Mod.IsEnabled;

        internal static void Initialize()
        {
            if (!ProbablyStolen.Port.PortPlatform.Offline || Mod != null) return;
            var manifest = new ModManifest {
                ID = Id, Name = "声望增加显示 / Reputation Pop", Author = "User",
                ModVersion = "1.0.0",
                Description = "每次交易后弹出带派系颜色的声望增减数字。",
                GameVersions = new System.Collections.Generic.List<string> { "0.46" }
            };
            var entry = new ModEntry();
            Mod = new LoadedMod { Manifest = manifest, Instance = entry,
                Assembly = typeof(StaticPort).Assembly,
                Source = ModSource.Local, TrustState = ModTrustState.Match,
                TrustNote = "Statically bundled decompiled source; no runtime patching" };
            // Bundle the mod's Localization/*.csv so ModHelper.GetLocalized resolves rep_label.
            Mod.Localization["en"] = new System.Collections.Generic.Dictionary<string, string> {
                ["rep_label"] = "Reputation · {0}" };
            Mod.Localization["zh"] = new System.Collections.Generic.Dictionary<string, string> {
                ["rep_label"] = "声望 · {0}" };
            Mod.Localization["zh-Hans"] = Mod.Localization["zh"];
            Mod.Localization["zh-Hant"] = Mod.Localization["zh"];
            entry.Init(manifest);
            ModLoader.RegisterBundledMod(Mod);
            SetEnabled(ModLoader.EnabledMods.Contains(Id));
            Debug.Log("[iOSPort] Static ReputationPop registered; enabled=" + Enabled);
        }

        internal static void SetEnabled(bool enabled)
        {
            if (Mod == null || Mod.IsEnabled == enabled) return;
            Mod.LoadError = null;
            if (!enabled)
            {
                Mod.IsEnabled = false;
                Mod.Instance.OnDisable();
                return;
            }
            Mod.IsEnabled = true;
            try { Mod.Instance.OnEnable(); }
            catch (Exception ex) { Mod.IsEnabled = false; Mod.LoadError = ex.ToString(); throw; }
        }
    }
}
