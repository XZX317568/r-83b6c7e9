using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SmartInventoryArrange
{
    internal static class StaticPort
    {
        internal const string Id = "smart_inventory_arrange";
        internal static LoadedMod Mod { get; private set; }
        internal static bool Enabled => Mod != null && Mod.IsEnabled;
        internal static long Epoch { get; private set; }
        internal static bool Chinese => LocHelper.GetCurrentLocaleCode().StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        private static byte[] modelBytes;
        private static PixelWindow menuWindow;
        private static GridPixelElement nativeGrid;
        private static RichTextElement[] nativeButtons;
        private static GridPixelElement expandedGrid;
        private static RichTextElement smartButton, preserveButton;
        private static int nativeWidth, nativeHeight;

        internal static void Initialize()
        {
            if (!ProbablyStolen.Port.PortPlatform.Offline || Mod != null) return;
            // Resources and Unity objects are read on the main thread, never in Task.Run.
            var model = Resources.Load<TextAsset>("PortMods/SmartArrange/directional21");
            if (model == null) throw new InvalidOperationException("Smart Arrange frozen model missing");
            modelBytes = Encoding.UTF8.GetBytes(model.text);
            SceneManager.activeSceneChanged += SceneChanged;
            var manifest = new ModManifest {
                ID = Id, Name = "智能排列 / Smart Arrange", Author = "Nwflower（千川白浪）",
                ModVersion = "1.0.1", Description = "作者公开源码静态离线版，保留固定物品、原生布局校验及失败回滚。FSL-1.1-MIT；算法 MIT。",
                GameVersions = new System.Collections.Generic.List<string> { "0.46" }
            };
            var entry = new ModEntry();
            Mod = new LoadedMod { Manifest = manifest, Instance = entry, Assembly = typeof(ModEntry).Assembly,
                Source = ModSource.Local, TrustState = ModTrustState.Match,
                TrustNote = "Statically bundled author source; no runtime patching or external assembly" };
            entry.Init(manifest);
            ModLoader.RegisterBundledMod(Mod);
            if (!ES3.KeyExists("port_smart_arrange_defaults_v1"))
            {
                ModLoader.SetModEnabled(Id, true);
                ES3.Save("port_smart_arrange_defaults_v1", true);
            }
            else SetEnabled(ModLoader.EnabledMods.Contains(Id));
            Debug.Log("[iOSPort] Static Smart Arrange 1.0.1 registered; enabled=" + Enabled);
        }

        internal static Stream OpenModel()
        {
            if (modelBytes == null) throw new InvalidOperationException("Smart Arrange model not preloaded");
            return new MemoryStream(modelBytes, false);
        }

        private static void SceneChanged(Scene previous, Scene next)
        {
            // A worker owns immutable data, but its captured scene must never receive a late commit.
            Epoch++;
            try { NativeSmartMenu.Close(); }
            catch (Exception ex) { ModRuntime.Error("Smart Arrange menu restore on scene change failed: " + ex); }
        }

        internal static void RefreshConfig()
        {
            var config = ModConfig.Find(Id);
            if (config != null)
                foreach (var entry in config.Entries) entry.Section = Chinese ? "整理" : "Arrange";
        }

        internal static void SetEnabled(bool enabled)
        {
            if (Mod == null || Mod.IsEnabled == enabled) return;
            Epoch++;
            Mod.LoadError = null;
            Mod.IsEnabled = enabled;
            if (!enabled) { Mod.Instance.OnDisable(); return; }
            try { Mod.Instance.OnEnable(); }
            catch (Exception ex)
            {
                Mod.IsEnabled = false;
                Mod.LoadError = ex.ToString();
                Mod.Instance.OnDisable();
                throw;
            }
        }

        internal static void CaptureMenu(PixelWindow window, GridPixelElement original, RichTextElement[] buttons,
            GridPixelElement expanded, RichTextElement smart, RichTextElement preserve)
        {
            if (menuWindow != null) throw new InvalidOperationException("Smart menu snapshot already owned");
            menuWindow = window; nativeGrid = original; nativeButtons = buttons;
            nativeWidth = window.widthPixels; nativeHeight = window.heightPixels;
            expandedGrid = expanded; smartButton = smart; preserveButton = preserve;
        }

        internal static void RestoreMenu()
        {
            if (menuWindow != null && menuWindow.handler != null && nativeGrid != null && nativeButtons != null &&
                ReferenceEquals(menuWindow.childElement, expandedGrid))
            {
                menuWindow.Hide();
                menuWindow.Detach();
                expandedGrid.DetachAll();
                for (int row = 0; row < nativeButtons.Length; row++)
                    if (!nativeGrid.AttachPos(nativeButtons[row], 0, row))
                        throw new InvalidOperationException("Smart Arrange cannot restore native sort row " + row);
                menuWindow.Attach(nativeGrid);
                menuWindow.ResizePixels(nativeWidth, nativeHeight);
                menuWindow.Validate();
            }
            // Also release the detached extension on the author's injection rollback path.
            if (smartButton?.handler != null) UnityEngine.Object.Destroy(smartButton.handler.gameObject);
            if (preserveButton?.handler != null) UnityEngine.Object.Destroy(preserveButton.handler.gameObject);
            if (expandedGrid?.handler != null) UnityEngine.Object.Destroy(expandedGrid.handler.gameObject);
            // Never retain scene objects across a scene transition or enable/disable cycle.
            menuWindow = null; nativeGrid = null; nativeButtons = null;
            expandedGrid = null; smartButton = null; preserveButton = null;
        }
    }
}
