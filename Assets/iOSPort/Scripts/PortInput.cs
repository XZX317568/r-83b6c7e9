using System;
using System.Collections.Generic;
using UnityEngine;
using RawInput = UnityEngine.Input;

namespace ProbablyStolen.Port
{
    // Explicit alias at game call sites; third-party assemblies keep their own contracts.
    public static class PortInput
    {
        public static bool TouchMode { get; internal set; }
        public static PortPointerFrame Pointer { get; internal set; } = new PortPointerFrame();
        public static Vector2 Scroll { get; internal set; }
        public static bool Cancelled => TouchMode && Pointer.Cancelled;
        public static Vector3 mousePosition => TouchMode ? (Vector3)Pointer.Position : RawInput.mousePosition;
        public static Vector2 mouseScrollDelta => TouchMode ? Scroll : RawInput.mouseScrollDelta;
        public static bool anyKeyDown => TouchMode ? down.Count > 0 || Pointer.Down[0] || Pointer.Down[1] : RawInput.anyKeyDown;
        private static readonly HashSet<KeyCode> held = new HashSet<KeyCode>(), down = new HashSet<KeyCode>(), up = new HashSet<KeyCode>();
        private static readonly HashSet<KeyCode> virtualHeld = new HashSet<KeyCode>();
        private static readonly Queue<KeyCode> pulses = new Queue<KeyCode>();
        private static KeyCode pulse;
        private static readonly KeyCode[] keys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        private static readonly Dictionary<string, KeyCode> keyNames = new Dictionary<string, KeyCode>(StringComparer.OrdinalIgnoreCase);

        static PortInput()
        {
            foreach (var key in keys) keyNames[key.ToString()] = key;
            for (int i = 0; i <= 9; i++) keyNames[i.ToString()] = KeyCode.Alpha0 + i;
            keyNames["return"] = KeyCode.Return; keyNames["enter"] = KeyCode.Return;
            keyNames["space"] = KeyCode.Space; keyNames["escape"] = KeyCode.Escape;
        }
        public static bool GetMouseButton(int b) => TouchMode ? b >= 0 && b < 3 && Pointer.Held[b] : RawInput.GetMouseButton(b);
        public static bool GetMouseButtonDown(int b) => TouchMode ? b >= 0 && b < 3 && Pointer.Down[b] : RawInput.GetMouseButtonDown(b);
        public static bool GetMouseButtonUp(int b) => TouchMode ? b >= 0 && b < 3 && Pointer.Up[b] : RawInput.GetMouseButtonUp(b);
        private static bool Mouse(KeyCode key) => key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6;
        public static bool GetKey(KeyCode key) => Mouse(key) ? GetMouseButton(key - KeyCode.Mouse0) : TouchMode ? held.Contains(key) : RawInput.GetKey(key);
        public static bool GetKeyDown(KeyCode key) => Mouse(key) ? GetMouseButtonDown(key - KeyCode.Mouse0) : TouchMode ? down.Contains(key) : RawInput.GetKeyDown(key);
        public static bool GetKeyUp(KeyCode key) => Mouse(key) ? GetMouseButtonUp(key - KeyCode.Mouse0) : TouchMode ? up.Contains(key) : RawInput.GetKeyUp(key);
        public static bool GetKey(string key) => TouchMode ? keyNames.TryGetValue(key, out var k) && GetKey(k) : RawInput.GetKey(key);
        public static bool GetKeyDown(string key) => TouchMode ? keyNames.TryGetValue(key, out var k) && GetKeyDown(k) : RawInput.GetKeyDown(key);
        public static bool GetKeyUp(string key) => TouchMode ? keyNames.TryGetValue(key, out var k) && GetKeyUp(k) : RawInput.GetKeyUp(key);
        public static float GetAxis(string axis) => !TouchMode ? RawInput.GetAxis(axis) : axis == "Mouse X" ? Pointer.Delta.x : axis == "Mouse Y" ? Pointer.Delta.y : 0;

        public static void PulseAction(string id)
        {
            if (StoreUIManager.IsAnyTyping() || KeyBindHelper.SuppressHotkeys) return;
            PulseKey(KeyBindHelper.Get(id));
        }
        public static void PulseKey(KeyCode key) { if (TouchMode && key != KeyCode.None) pulses.Enqueue(key); }
        public static void HoldKey(KeyCode key, bool value)
        {
            if (key == KeyCode.None) return;
            if (value) virtualHeld.Add(key); else virtualHeld.Remove(key);
        }
        internal static void SnapshotKeys(bool cancel)
        {
            down.Clear(); up.Clear();
            if (cancel)
            {
                up.UnionWith(held); held.Clear(); virtualHeld.Clear(); pulses.Clear(); pulse = KeyCode.None;
                return;
            }
            // A release frame separates queued pulses, including repeated presses of the same binding.
            if (pulse != KeyCode.None) pulse = KeyCode.None;
            else if (pulses.Count > 0) pulse = pulses.Dequeue();
            foreach (var key in keys)
            {
                if (key == KeyCode.None || key >= KeyCode.Mouse0) continue;
                bool value = RawInput.GetKey(key) || virtualHeld.Contains(key) || key == pulse;
                if (value) { if (held.Add(key)) down.Add(key); }
                else if (held.Remove(key)) up.Add(key);
            }
        }
    }
}
