// Static port of BargainPanelLeft (议价面板移动到左侧) v1.1.0.
// Source: Mods/议价面板移动到左侧/BargainPanelLeft.dll (decompiled).
using System;
using UnityEngine;

namespace ProbablyStolen.Port.BundledMods.BargainPanelLeft
{
    internal static class StaticPort
    {
        internal const string Id = "bargain_panel_left";
        internal static LoadedMod Mod { get; private set; }
        internal static bool Enabled => Mod != null && Mod.IsEnabled;

        internal static void Initialize()
        {
            if (!ProbablyStolen.Port.PortPlatform.Offline || Mod != null) return;
            var manifest = new ModManifest {
                ID = Id, Name = "议价面板移动到左侧 / Bargain Panel Left", Author = "User",
                ModVersion = "1.1.0",
                Description = "将议价面板从谈判平板右侧移到左侧，含关闭按钮与画面对称。",
                GameVersions = new System.Collections.Generic.List<string> { "0.46" }
            };
            var entry = new BargainPanelLeftMod();
            Mod = new LoadedMod { Manifest = manifest, Instance = entry,
                Assembly = typeof(StaticPort).Assembly,
                Source = ModSource.Local, TrustState = ModTrustState.Match,
                TrustNote = "Statically bundled decompiled source; no runtime patching" };
            entry.Init(manifest);
            ModLoader.RegisterBundledMod(Mod);
            SetEnabled(ModLoader.EnabledMods.Contains(Id));
            Debug.Log("[iOSPort] Static BargainPanelLeft registered; enabled=" + Enabled);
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
