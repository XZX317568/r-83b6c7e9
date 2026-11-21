using UnityEngine;
using UnityEngine.UI;

namespace ProbablyStolen.Port
{
    /// <summary>Offline branch of the existing Mods panel. Reuses game prefabs and the full author config window.</summary>
    internal static class OfflineModMenu
    {
        internal static CustomUIWindow Handle { get; private set; }

        internal static void Open(GameObject panel, GameObject content)
        {
            var mod = ItemDetails.StaticPort.Mod;
            if (mod == null || CustomUIManager.Instance == null || panel == null || content == null)
                throw new System.InvalidOperationException("Bundled mod menu is not initialized");
            var rect = content.transform as RectTransform;
            CustomUIBuilder.ClearContainer(rect);
            var builder = CustomUIManager.Instance.BuildInto(rect, useMetaPrefabs: true, "offline_mods");
            bool zh = LocHelper.GetCurrentLocaleCode().StartsWith("zh");
            builder.BeginScrollFlexible();
            builder.BeginColumn(16f);
            builder.AddHeader(zh ? "离线工坊" : "Offline Workshop", "title");
            foreach (var bundled in new[] { mod, SmartInventoryArrange.StaticPort.Mod })
            {
                if (bundled == null) throw new System.InvalidOperationException("Bundled author source did not initialize");
                string id = bundled.Manifest.ID;
                bool details = id == ItemDetails.StaticPort.Id;
                builder.AddLabel(bundled.Manifest.Name + "  " + bundled.Manifest.ModVersion + " · Nwflower", id + "_name");
                builder.AddToggle(zh ? (details ? "启用物品详情" : "启用智能排列") :
                    (details ? "Enable Item Details" : "Enable Smart Arrange"), bundled.IsEnabled,
                    enabled => ModLoader.SetModEnabled(id, enabled), id + "_enabled");
                builder.AddLabel(details ? (zh ? "真伪与价值、机器和液体详情、顾客提示、鉴定与扫描。" :
                    "Authenticity, values, machine and liquid details, customer alerts, inspection and scanning.") :
                    (zh ? "长按容器空格打开整理菜单。保留原生校验、图钉固定和失败回滚。" :
                    "Hold an empty container cell to open sorting. Native checks, pinned items and rollback retained."), id + "_description");
                builder.AddButton(zh ? "功能设置" : "Feature settings", () => ModConfigWindow.Open(bundled), id + "_settings");
                string lastError = bundled.LoadError ?? (id == SmartInventoryArrange.StaticPort.Id ? SmartInventoryArrange.ModRuntime.LastError : null);
                if (!string.IsNullOrEmpty(lastError))
                    builder.AddLabel((zh ? "最近错误：" : "Last error: ") + lastError, id + "_error");
                builder.AddLabel(details ? "AGPL-3.0 · github.com/Nwflower/item-details" :
                    "FSL-1.1-MIT · github.com/Nwflower/smart-inventory-arrange · algorithm MIT", id + "_license");
                builder.AddSpace(12f);
            }
            builder.AddLabel(zh ? "开关即时生效并自动保存。功能设置内点击“应用”保存。" :
                "Enable/disable applies and saves immediately. Use Apply inside feature settings.", "save_note");
            builder.End();
            builder.End();
            Handle = builder.Handle;
            MakeTouchUsable(content);
            panel.SetActive(true);
            CustomUIBuilder.RebuildLayout(rect);
        }

        internal static void AdaptSettings(CustomUIWindow window)
        {
            if (window == null || (window.id != "mod_config:item_details" && window.id != "mod_config:smart_inventory_arrange")) return;
            MakeTouchUsable(window.root);
            CustomUIBuilder.RebuildLayout(window.ContentRoot);
        }

        private static void MakeTouchUsable(GameObject root)
        {
            if (!PortInput.TouchMode) return;
            // Measure the existing canvas + ancestor scales; do not introduce a second scaler.
            float pixels = 44f * Mathf.Max(1f, Screen.dpi / 160f);
            foreach (var select in root.GetComponentsInChildren<Selectable>(true))
            {
                if (select is Scrollbar) continue;
                var target = select.transform as RectTransform;
                float scale = PixelsPerUnit(target);
                var layout = select.GetComponent<LayoutElement>() ?? select.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = pixels / scale;
                layout.minWidth = Mathf.Max(layout.minWidth, pixels / scale);
                // Header close buttons are not controlled by a layout group.
                if (select.transform.parent == null || select.transform.parent.GetComponent<HorizontalOrVerticalLayoutGroup>() == null)
                {
                    target.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(target.rect.width, pixels / scale));
                    target.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(target.rect.height, pixels / scale));
                }
            }
            foreach (var text in root.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
            {
                float min = pixels * (16f / 44f) / PixelsPerUnit(text.rectTransform);
                text.fontSize = Mathf.Max(text.fontSize, min);
                if (text.enableAutoSizing)
                {
                    text.fontSizeMin = Mathf.Max(text.fontSizeMin, min);
                    text.fontSizeMax = Mathf.Max(text.fontSizeMax, text.fontSizeMin);
                }
            }
        }

        private static float PixelsPerUnit(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(Vector3.zero));
            Vector2 b = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(Vector3.right));
            return Mathf.Max(.001f, Vector2.Distance(a, b));
        }
    }
}
