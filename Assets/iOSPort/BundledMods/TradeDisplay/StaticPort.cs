// Static port of EnhancedTradeDisplay (交易显示增强) v1.0, author shown as [抄价].
// Source: Mods/交易显示增强/EnhancedTradeDisplay.dll (decompiled).
using System;
using UnityEngine;

namespace ProbablyStolen.Port.BundledMods.TradeDisplay
{
    internal static class StaticPort
    {
        internal const string Id = "enhanced_trade_display";
        internal static LoadedMod Mod { get; private set; }
        internal static bool Enabled => Mod != null && Mod.IsEnabled;

        internal static void Initialize()
        {
            if (!ProbablyStolen.Port.PortPlatform.Offline || Mod != null) return;
            var manifest = new ModManifest {
                ID = Id, Name = "交易显示增强 / Enhanced Trade Display", Author = "抄价",
                ModVersion = "1.0",
                Description = "交易行逐件利润、易物合计、议价声望提示与夜间收益报告。",
                GameVersions = new System.Collections.Generic.List<string> { "0.46" }
            };
            var entry = new BetterTradingMod();
            Mod = new LoadedMod { Manifest = manifest, Instance = entry,
                Assembly = typeof(StaticPort).Assembly,
                Source = ModSource.Local, TrustState = ModTrustState.Match,
                TrustNote = "Statically bundled decompiled source; no runtime patching" };
            entry.Init(manifest);
            ModLoader.RegisterBundledMod(Mod);
            SetEnabled(ModLoader.EnabledMods.Contains(Id));
            Debug.Log("[iOSPort] Static EnhancedTradeDisplay registered; enabled=" + Enabled);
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
