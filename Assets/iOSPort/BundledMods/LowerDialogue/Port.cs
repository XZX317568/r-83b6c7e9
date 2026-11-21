// Source: Mods/对话框下移/LowerDialogue.dll v1.0.2 (decompiled via ilspycmd).
// Harmony patches replaced by static calls: DialogUIManager.SetNormalMode/SetShootingMode postfix,
// Start postfix. Disable restores original Y positions exactly as upstream Restore() does.
using UnityEngine;

namespace ProbablyStolen.Port.BundledMods.LowerDialogue
{
    internal static class Port
    {
        internal const float DownwardOffset = 40f;
        internal const float ShootingDownwardOffset = 80f;
        internal const float SecurityBodyY = 227f;
        internal const float SecurityNameY = 262f;

        private static Transform bubble, name;
        private static float bubbleY, nameY, appliedClientOffset;
        private static Transform securityBubble, securityName;

        // Called from DialogUIManager.Start postfix in upstream; our hook covers SetNormalMode,
        // which Start calls via the same path on the device.
        internal static void OnSetMode(DialogUIManager manager, float defaultModeY, float defaultModeYName)
        {
            if (!StaticPort.Enabled) return;
            Apply(manager, defaultModeY, defaultModeYName, DownwardOffset);
            ApplySecurity(manager);
        }

        internal static void OnSetShootingMode(DialogUIManager manager, float shootingModeY, float shootingModeYName)
        {
            if (!StaticPort.Enabled) return;
            var store = StoreUIManager.Instance;
            if (store != null && store.isShootingMode && !store.isMagnifyingMode)
                Apply(manager, shootingModeY, shootingModeYName, ShootingDownwardOffset);
        }

        private static void Apply(DialogUIManager manager, float originalY, float originalNameY, float offset)
        {
            if (manager == null || manager.clientBubble == null || manager.clientNameBubble == null) return;
            Transform t = manager.clientBubble.transform;
            Transform tn = manager.clientNameBubble.transform;
            if (Mathf.Approximately(t.localPosition.y, originalY) &&
                Mathf.Approximately(tn.localPosition.y, originalNameY))
            {
                bubble = t; name = tn;
                bubbleY = originalY; nameY = originalNameY;
                appliedClientOffset = offset;
                SetY(t, originalY - offset);
                SetY(tn, originalNameY - offset);
            }
        }

        private static void ApplySecurity(DialogUIManager manager)
        {
            if (manager == null || manager.secBubble == null || manager.secNameBubble == null) return;
            Transform t = manager.secBubble.transform;
            Transform tn = manager.secNameBubble.transform;
            if (Mathf.Approximately(t.localPosition.y, SecurityBodyY) &&
                Mathf.Approximately(tn.localPosition.y, SecurityNameY))
            {
                securityBubble = t; securityName = tn;
                SetY(t, SecurityBodyY - DownwardOffset);
                SetY(tn, SecurityNameY - DownwardOffset);
            }
        }

        private static void SetY(Transform target, float y)
        {
            Vector3 p = target.localPosition;
            p.y = y;
            target.localPosition = p;
        }

        private static void Restore(Transform target, float originalY, float offset)
        {
            if (target != null && Mathf.Approximately(target.localPosition.y, originalY - offset))
                SetY(target, originalY);
        }

        internal static void OnDisabled()
        {
            Restore(bubble, bubbleY, appliedClientOffset);
            Restore(name, nameY, appliedClientOffset);
            Restore(securityBubble, SecurityBodyY, DownwardOffset);
            Restore(securityName, SecurityNameY, DownwardOffset);
            bubble = name = null;
            securityBubble = securityName = null;
        }
    }

    internal sealed class Entry : IMod
    {
        public void Init(ModManifest manifest) { }
        public void OnEnable() { }
        public void OnDisable() => Port.OnDisabled();
    }
}
