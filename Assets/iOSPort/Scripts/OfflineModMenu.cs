using UnityEngine;
using UnityEngine.UI;

namespace ProbablyStolen.Port
{
    /// <summary>Offline branch of the existing Mods panel. Reuses game prefabs and the full author config window.</summary>
    internal static class OfflineModMenu
    {
        private sealed class Entry
        {
            internal string Id;
            internal LoadedMod Mod;
            internal string ZhToggle, EnToggle;
            internal string ZhDesc, EnDesc;
            internal string License;
            internal bool HasConfig;      // opens the game ModConfigWindow
            internal System.Action ConfigAction;  // custom settings UI (e.g. the mod's own window)
        }

        internal static CustomUIWindow Handle { get; private set; }

        private static Entry[] BuildEntries()
        {
            bool zh = LocHelper.GetCurrentLocaleCode().StartsWith("zh");
            return new[]
            {
                new Entry { Id=ItemDetails.StaticPort.Id, Mod=ItemDetails.StaticPort.Mod, HasConfig=true,
                    ZhToggle="启用物品详情", EnToggle="Enable Item Details",
                    ZhDesc="真伪与价值、机器和液体详情、顾客提示、鉴定与扫描。",
                    EnDesc="Authenticity, values, machine and liquid details, customer alerts, inspection and scanning.",
                    License="AGPL-3.0 · github.com/Nwflower/item-details" },
                new Entry { Id=SmartInventoryArrange.StaticPort.Id, Mod=SmartInventoryArrange.StaticPort.Mod, HasConfig=true,
                    ZhToggle="启用智能排列", EnToggle="Enable Smart Arrange",
                    ZhDesc="长按容器空格打开整理菜单。保留原生校验、图钉固定和失败回滚。",
                    EnDesc="Hold an empty container cell to open sorting. Native checks, pinned items and rollback retained.",
                    License="FSL-1.1-MIT · github.com/Nwflower/smart-inventory-arrange · algorithm MIT" },
                new Entry { Id=BundledMods.LowerDialogue.StaticPort.Id, Mod=BundledMods.LowerDialogue.StaticPort.Mod,
                    ZhToggle="启用对话框下移", EnToggle="Enable Lower Dialogue",
                    ZhDesc="顾客与治安官对话框下移，减少遮挡脸部。关闭后恢复原始位置。",
                    EnDesc="Moves customer/security dialog bubbles down to stop covering faces. Disabling restores positions.",
                    License=(zh ? "内置移植" : "Bundled port") },
                new Entry { Id=BundledMods.BargainPanelLeft.StaticPort.Id, Mod=BundledMods.BargainPanelLeft.StaticPort.Mod,
                    ZhToggle="启用议价面板左移", EnToggle="Enable Bargain Panel Left",
                    ZhDesc="议价面板移到谈判平板左侧，含关闭按钮。关闭后还原布局。",
                    EnDesc="Moves the bargain panel to the left of the negotiation tablet, with a close button. Disabling restores layout.",
                    License=(zh ? "内置移植" : "Bundled port") },
                new Entry { Id=BundledMods.ReputationPop.StaticPort.Id, Mod=BundledMods.ReputationPop.StaticPort.Mod,
                    ZhToggle="启用声望增加显示", EnToggle="Enable Reputation Pop",
                    ZhDesc="交易后弹出带派系颜色的声望增减数字。",
                    EnDesc="Pops a faction-colored reputation delta after every trade.",
                    License=(zh ? "内置移植" : "Bundled port") },
                new Entry { Id=BundledMods.ShowItemNames.StaticPort.Id, Mod=BundledMods.ShowItemNames.StaticPort.Mod,
                    ConfigAction=() => BundledMods.ShowItemNames.Hook.ToggleSettings(),
                    ZhToggle="启用物品名称常显", EnToggle="Enable Show Item Names",
                    ZhDesc="标签打印机命名的物品常显自定义名，可用下方按钮打开原生设置窗口。",
                    EnDesc="Shows label-printer custom names on items; the button below opens the mod's own settings window.",
                    License=(zh ? "内置移植" : "Bundled port") },
                new Entry { Id=BundledMods.TradeDisplay.StaticPort.Id, Mod=BundledMods.TradeDisplay.StaticPort.Mod, HasConfig=true,
                    ZhToggle="启用交易显示增强", EnToggle="Enable Enhanced Trade Display",
                    ZhDesc="交易行逐件利润、易物合计、议价声望提示与夜间收益报告。",
                    EnDesc="Per-row profit, barter totals, bargain reputation hints and a night report of trade income.",
                    License=(zh ? "内置移植" : "Bundled port") },
            };
        }

        internal static void Open(GameObject panel, GameObject content)
        {
            if (CustomUIManager.Instance == null || panel == null || content == null)
                throw new System.InvalidOperationException("Bundled mod menu is not initialized");
            var rect = content.transform as RectTransform;
            CustomUIBuilder.ClearContainer(rect);
            var builder = CustomUIManager.Instance.BuildInto(rect, useMetaPrefabs: true, "offline_mods");
            bool zh = LocHelper.GetCurrentLocaleCode().StartsWith("zh");
            builder.BeginScrollFlexible();
            builder.BeginColumn(16f);
            builder.AddHeader(zh ? "离线工坊" : "Offline Workshop", "title");
            foreach (var e in BuildEntries())
            {
                var mod = e.Mod;
                if (mod == null) throw new System.InvalidOperationException("Bundled mod '" + e.Id + "' did not initialize");
                builder.AddLabel(mod.Manifest.Name + "  " + mod.Manifest.ModVersion + " · " + mod.Manifest.Author, e.Id + "_name");
                builder.AddToggle(zh ? e.ZhToggle : e.EnToggle, mod.IsEnabled,
                    enabled => ModLoader.SetModEnabled(e.Id, enabled), e.Id + "_enabled");
                builder.AddLabel(zh ? e.ZhDesc : e.EnDesc, e.Id + "_description");
                if (e.HasConfig)
                    builder.AddButton(zh ? "功能设置" : "Feature settings", () => ModConfigWindow.Open(mod), e.Id + "_settings");
                else if (e.ConfigAction != null)
                {
                    var action = e.ConfigAction;
                    builder.AddButton(zh ? "功能设置" : "Feature settings", () => action(), e.Id + "_settings");
                }
                string lastError = mod.LoadError ?? (e.Id == SmartInventoryArrange.StaticPort.Id ? SmartInventoryArrange.ModRuntime.LastError : null);
                if (!string.IsNullOrEmpty(lastError))
                    builder.AddLabel((zh ? "最近错误：" : "Last error: ") + lastError, e.Id + "_error");
                builder.AddLabel(e.License, e.Id + "_license");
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
            // Covers the mod_config:<id> window of every bundled mod (old two plus the new five)
            // and the ShowItemNames own settings window (id "snd_settings").
            if (window == null || string.IsNullOrEmpty(window.id)) return;
            bool isConfig = window.id.StartsWith("mod_config:") || window.id == "snd_settings";
            if (!isConfig) return;
            MakeTouchUsable(window.root);
            CustomUIBuilder.RebuildLayout(window.ContentRoot);
        }

        private static void MakeTouchUsable(GameObject root)
        {
            if (!PortInput.TouchMode) return;
            float pixels = 44f * Mathf.Max(1f, Screen.dpi / 160f);
            foreach (var select in root.GetComponentsInChildren<Selectable>(true))
            {
                if (select is Scrollbar) continue;
                var target = select.transform as RectTransform;
                float scale = PixelsPerUnit(target);
                var layout = select.GetComponent<LayoutElement>() ?? select.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = pixels / scale;
                layout.minWidth = Mathf.Max(layout.minWidth, pixels / scale);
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
