// Static port of LowerDialogue (对话框下移) v1.0.2.
// Source: Mods/对话框下移/LowerDialogue.dll (decompiled).
using System;
using UnityEngine;

namespace ProbablyStolen.Port.BundledMods.LowerDialogue
{
    internal static class StaticPort
    {
        internal const string Id = "lower_customer_dialogue";
        internal static LoadedMod Mod { get; private set; }
        internal static bool Enabled => Mod != null && Mod.IsEnabled;

        internal static void Initialize()
        {
            if (!ProbablyStolen.Port.PortPlatform.Offline || Mod != null) return;
            var manifest = new ModManifest {
                ID = Id, Name = "对话框下移 / Lower Customer Dialogue", Author = "User",
                ModVersion = "1.0.2",
                Description = "下移顾客/治安官对话框与姓名框，减少遮挡脸部。",
                GameVersions = new System.Collections.Generic.List<string> { "0.46" }
            };
            var entry = new Entry();
            Mod = new LoadedMod { Manifest = manifest, Instance = entry,
                Assembly = typeof(StaticPort).Assembly,
                Source = ModSource.Local, TrustState = ModTrustState.Match,
                TrustNote = "Statically bundled decompiled source; no runtime patching" };
            entry.Init(manifest);
            ModLoader.RegisterBundledMod(Mod);
            SetEnabled(ModLoader.EnabledMods.Contains(Id));
            Debug.Log("[iOSPort] Static LowerDialogue registered; enabled=" + Enabled);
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
