using System;

namespace ProbablyStolen.Port
{
    internal static class BundledWorkshop
    {
        internal static void Initialize()
        {
            ItemDetails.StaticPort.Initialize();
            SmartInventoryArrange.StaticPort.Initialize();
        }
        internal static bool IsBundled(string id) => PortPlatform.Offline &&
            (id == ItemDetails.StaticPort.Id || id == SmartInventoryArrange.StaticPort.Id);
        internal static void SetEnabled(string id, bool enabled)
        {
            if (id == ItemDetails.StaticPort.Id) ItemDetails.StaticPort.SetEnabled(enabled);
            else if (id == SmartInventoryArrange.StaticPort.Id) SmartInventoryArrange.StaticPort.SetEnabled(enabled);
            else throw new ArgumentException("Unknown bundled workshop item", nameof(id));
        }
    }
}
