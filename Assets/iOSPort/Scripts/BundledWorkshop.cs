using System;

namespace ProbablyStolen.Port
{
    internal static class BundledWorkshop
    {
        // Ordered registry: id, initializer, setEnabled. First two keep author source+config parity;
        // the rest are decompiled UI mods statically integrated under Assets/iOSPort/BundledMods.
        private static readonly (string id, Action init, Action<bool> setEnabled)[] Ports =
        {
            (ItemDetails.StaticPort.Id, () => ItemDetails.StaticPort.Initialize(), ItemDetails.StaticPort.SetEnabled),
            (SmartInventoryArrange.StaticPort.Id, () => SmartInventoryArrange.StaticPort.Initialize(), SmartInventoryArrange.StaticPort.SetEnabled),
            (BundledMods.LowerDialogue.StaticPort.Id, () => BundledMods.LowerDialogue.StaticPort.Initialize(), BundledMods.LowerDialogue.StaticPort.SetEnabled),
            (BundledMods.BargainPanelLeft.StaticPort.Id, () => BundledMods.BargainPanelLeft.StaticPort.Initialize(), BundledMods.BargainPanelLeft.StaticPort.SetEnabled),
            (BundledMods.ReputationPop.StaticPort.Id, () => BundledMods.ReputationPop.StaticPort.Initialize(), BundledMods.ReputationPop.StaticPort.SetEnabled),
            (BundledMods.ShowItemNames.StaticPort.Id, () => BundledMods.ShowItemNames.StaticPort.Initialize(), BundledMods.ShowItemNames.StaticPort.SetEnabled),
            (BundledMods.TradeDisplay.StaticPort.Id, () => BundledMods.TradeDisplay.StaticPort.Initialize(), BundledMods.TradeDisplay.StaticPort.SetEnabled),
        };

        internal static void Initialize()
        {
            foreach (var (id, init, _) in Ports)
                TryInitialize(id, init);
        }

        private static void TryInitialize(string id, Action initialize)
        {
            try
            {
                initialize();
            }
            catch (Exception ex)
            {
                var mod = ModLoader.Mods.Find(m => m != null && m.Manifest != null && m.Manifest.ID == id);
                if (mod != null) mod.LoadError = ex.ToString();
                UnityEngine.Debug.LogError($"Bundled mod '{id}' failed to initialize: {ex}");
            }
        }

        internal static bool IsBundled(string id)
        {
            if (!PortPlatform.Offline) return false;
            foreach (var (pid, _, _) in Ports)
                if (pid == id) return true;
            return false;
        }

        internal static void SetEnabled(string id, bool enabled)
        {
            try
            {
                bool found = false;
                foreach (var (pid, _, setEnabled) in Ports)
                {
                    if (pid != id) continue;
                    found = true;
                    setEnabled(enabled);
                    break;
                }
                if (!found) throw new ArgumentException("Unknown bundled workshop item", nameof(id));
            }
            catch (Exception ex)
            {
                var mod = ModLoader.Mods.Find(m => m != null && m.Manifest != null && m.Manifest.ID == id);
                if (mod != null) mod.LoadError = ex.ToString();
                UnityEngine.Debug.LogError($"Bundled mod '{id}' failed to set enabled={enabled}: {ex}");
            }
        }
    }
}
