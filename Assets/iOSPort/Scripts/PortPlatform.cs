using UnityEngine;

namespace ProbablyStolen.Port
{
    /// <summary>Explicit offline build policy. Ordinary desktop and Editor retain their original behaviour.</summary>
    public static class PortPlatform
    {
        public const string BUILD_MARK = "20261104-heisenberg1";
        public static bool Offline
        {
            get
            {
#if UNITY_IOS || PORT_OFFLINE_DESKTOP
                return true;
#else
                return false;
#endif
            }
        }

        public static bool Steam => !Offline;
        public static bool DynamicMods => !Offline;
        public static bool Analytics => !Offline;
        public static bool DesktopFiles => !Offline;
        public static bool ExternalLinks => !Offline;

        public static void OpenUrl(string url)
        {
            if (ExternalLinks && !string.IsNullOrEmpty(url)) Application.OpenURL(url);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ReportMode()
        {
            if (Offline)
                UnityEngine.Debug.Log("[iOSPort] " + BUILD_MARK + " Offline build: Steam, dynamic DLL mods, analytics and external links disabled. Save domain: " +
                    Application.companyName + "/" + Application.productName);
        }
    }
}
