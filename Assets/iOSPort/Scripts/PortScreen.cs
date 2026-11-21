using System.Runtime.InteropServices;
using UnityEngine;

namespace ProbablyStolen.Port
{
    public static class PortScreen
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern float PortViewWidthInPoints();
        [DllImport("__Internal")] private static extern bool PortIsPhoneIdiom();
#endif
#if PORT_OFFLINE_DESKTOP
        internal static float PreviewScale;
        internal static Rect? PreviewSafeArea;
        internal static bool PreviewPhoneIdiom;
#endif
        // iPhone-class includes foldables whose inner display is taller than the
        // old 600pt cutoff. iPad must stay on the original whole-store layout.
        public static bool PhoneIdiom
        {
            get
            {
#if PORT_OFFLINE_DESKTOP
                if (PreviewPhoneIdiom) return true;
#endif
#if UNITY_IOS && !UNITY_EDITOR
                return PortIsPhoneIdiom();
#endif
                return false;
            }
        }
        public static float PixelsPerPoint
        {
            get
            {
#if PORT_OFFLINE_DESKTOP
                if (PreviewScale > 0) return PreviewScale;
#endif
#if UNITY_IOS && !UNITY_EDITOR
                float width = PortViewWidthInPoints();
                if (width > 0) return Screen.width / width;
#endif
                return Screen.dpi > 0 ? Mathf.Max(1, Screen.dpi / 163f) : 1f;
            }
        }
        public static Rect SafeArea
        {
            get
            {
#if PORT_OFFLINE_DESKTOP
                if (PreviewSafeArea.HasValue) return PreviewSafeArea.Value;
#endif
                return Screen.safeArea;
            }
        }
        // Use the current view, including folded/unfolded or resized views.
        public static bool Compact => PortInput.TouchMode &&
            (PhoneIdiom || Mathf.Min(Screen.width, Screen.height) / PixelsPerPoint < 600);
    }
}
