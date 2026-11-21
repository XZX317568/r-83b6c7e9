using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace ProbablyStolen.Port
{
    // Presentation overrides only. Original tables, keys and tutorial progress
    // remain intact; normal desktop mode never enters this path.
    public static class PortTouchCopy
    {
        private static readonly Guid tutorialGuid = new Guid("86c36667b2e65ec4bbff38821dbacde4");
        private static readonly Guid hintGuid = new Guid("214c9de5fc65f374b9b1554f71b1db55");
        // Original SharedTableData IDs, verified by the production-localizer test.
        // Never load a table inside a localization completion callback.
        private static readonly Dictionary<long, string> tutorialKeys = new Dictionary<long, string> {
            {78096183902208, "tuto_right_click"}, {78312341553152, "tuto_double_click"},
            {78436396482560, "tuto_transfer"}, {79031484334080, "tuto_buy"}, {79156038385664, "tuto_sell"},
            {141925777155080192, "tuto_advance_dialog"}, {177308046187085824, "tuto_drag_select"},
            {177308046216445952, "tuto_sort_menu"}
        };
        public static string Localized(LocalizedString reference, string original)
        {
            if (!PortInput.TouchMode) return original;
            var table = reference.TableReference;
            var entry = reference.TableEntryReference;
            if (table.TableCollectionNameGuid == tutorialGuid || table.TableCollectionName == "Tutorial")
            {
                string key = entry.Key;
                if (entry.KeyId != 0 && !tutorialKeys.TryGetValue(entry.KeyId, out key)) return original;
                return Text("Tutorial", key, original);
            }
            if ((table.TableCollectionNameGuid == hintGuid || table.TableCollectionName == "Hint") &&
                (entry.KeyId == 292633231360 || entry.Key == "o_key")) return Text("Hint", "o_key", original);
            return original;
        }

        public static string Text(string table, string key, string original)
        {
            if (!PortInput.TouchMode) return original;
            bool zh = LocHelper.GetCurrentLocaleCode().StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            if (table == "Hint" && key == "o_key") return zh ? "操作 / 操作提示" : "Actions / Controls";
            if (table != "Tutorial") return original;
            switch (key)
            {
                case "tuto_right_click": return zh ? "长按物品，打开操作菜单" : "Hold an item to open its action menu";
                case "tuto_double_click": return zh ? "也可连点两次与物品互动" : "You can also double-tap to interact with an item";
                case "tuto_transfer": return zh ? "在“操作”中选择转移目标，再轻点物品" : "Choose a quick-transfer target in Actions, then tap the item";
                case "tuto_buy": return zh ? "把要买入的物品拖到交易台" : "Drag the item you want to BUY onto the counter";
                case "tuto_sell": return zh ? "把要卖出的物品拖到交易台" : "Drag the item you want to SELL onto the counter";
                case "tuto_advance_dialog": return zh ? "在顶部“菜单”中点“继续”推进对话" : "Open Menu at the top and tap Continue to advance dialogue";
                case "tuto_drag_select": return zh ? "从库存空白处拖动，框选多个物品" : "Drag from an empty inventory area to select multiple items";
                case "tuto_sort_menu": return zh ? "长按库存空格，打开排序菜单" : "Hold an empty inventory slot to open the sorting menu";
                default: return original;
            }
        }
    }

    public sealed class PortTouchHints : MonoBehaviour
    {
        private TextMeshProUGUI title, body;

        private void Awake()
        {
            var area = transform.Find("Shortcut") as RectTransform;
            if (area == null) throw new InvalidOperationException("Control overlay has no Shortcut area");
            var original = area.GetComponentInChildren<TextMeshProUGUI>(true);
            if (original == null) throw new InvalidOperationException("Control overlay has no text style");
            var color = original.color;
            foreach (Transform child in area) child.gameObject.SetActive(false);
            title = AddText(area, "Touch guide title", color, 30, new Vector2(16, 30), new Vector2(16, 284));
            body = AddText(area, "Touch guide", color, 28, new Vector2(16, 74), new Vector2(16, 12));
            body.lineSpacing = 3;
            Refresh();
        }

        private static TextMeshProUGUI AddText(RectTransform parent, string name, Color color, float size, Vector2 topLeft, Vector2 bottomRight)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(topLeft.x, bottomRight.y);
            rect.offsetMax = new Vector2(-bottomRight.x, -topLeft.y);
            text.fontSize = size; text.enableAutoSizing = false; text.raycastTarget = false;
            text.color = color; text.alignment = TextAlignmentOptions.TopLeft;
            return text;
        }

        private void OnEnable() { LocalizationSettings.SelectedLocaleChanged += LocaleChanged; if (title != null) Refresh(); }
        private void OnDisable() { LocalizationSettings.SelectedLocaleChanged -= LocaleChanged; }
        private void LocaleChanged(Locale _) { Refresh(); }
        private void Refresh()
        {
            bool zh = LocHelper.GetCurrentLocaleCode().StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            title.font = body.font = FontLoader.Instance.GetFontByRole(FontLoader.FontRole.Noto_Sans, LocalizationSettings.SelectedLocale);
            title.text = zh ? "触屏操作" : "Touch controls";
            body.text = zh
                ? "轻点选择，长按菜单；拖动物品\n加入第二根手指可取消物品拖拽\n双指滚动列表；在标题栏移动、缩放\n顶部“菜单”展开：返回、继续、操作\n操作：转移、设置、顾客；拖拽中旋转\n按住至进度环满后松开；移出取消"
                : "Tap to select; hold for menus. Drag to move.\nTwo fingers: scroll lists, move/pinch titles.\nMenu unfolds the top: back, continue, actions\n(transfer, settings, customer); rotate shows\nwhile dragging. Hold until the ring is full;\na second finger cancels an item drag.";
        }
    }
}
