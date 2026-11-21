using System;

namespace ProbablyStolen.Port
{
    internal static class BundledWorkshop
    {
        internal static void Initialize()
        {
            TryInitialize(ItemDetails.StaticPort.Id, () => ItemDetails.StaticPort.Initialize());
            TryInitialize(SmartInventoryArrange.StaticPort.Id, () => SmartInventoryArrange.StaticPort.Initialize());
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
        internal static bool IsBundled(string id) => PortPlatform.Offline &&
            (id == ItemDetails.StaticPort.Id || id == SmartInventoryArrange.StaticPort.Id);
        internal static void SetEnabled(string id, bool enabled)
        {
            try
            {
                if (id == ItemDetails.StaticPort.Id) ItemDetails.StaticPort.SetEnabled(enabled);
                else if (id == SmartInventoryArrange.StaticPort.Id) SmartInventoryArrange.StaticPort.SetEnabled(enabled);
                else throw new ArgumentException("Unknown bundled workshop item", nameof(id));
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
