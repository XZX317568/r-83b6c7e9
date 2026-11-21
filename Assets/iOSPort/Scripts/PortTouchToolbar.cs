using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace ProbablyStolen.Port
{
    [DefaultExecutionOrder(-11000)]
    public sealed class PortTouchToolbar : MonoBehaviour
    {
        private sealed class Entry
        {
            public PortTouchControl Control;
            public TextMeshProUGUI Text;
            public string Zh, En;
            public int Group;
        }
        private readonly List<Entry> entries = new List<Entry>();
        private Canvas canvas;
        private RectTransform root;
        private bool collapsed = true;
        private bool expanded;
        private int multiplier = 1;
        private KeyCode transferKey;
        private KeyCode customerKey;
        private int releaseTransferFrame = -1;
        private string locale;
        private bool dragging;
        private bool typing;
        private bool quantity;
        private StoreUIManager hintOwner;
        private Rect safe;
        private float scale;
        private bool dirty = true;
        private bool compact;
        private bool choice;

        private void Update()
        {
            if (!PortInput.TouchMode || CustomUIManager.Instance == null || FontLoader.Instance == null) return;
            if (canvas == null) Build();
            if (StoreUIManager.Instance != null && hintOwner != StoreUIManager.Instance)
            {
                hintOwner = StoreUIManager.Instance;
                hintOwner.controlHintOverlay.AddComponent<PortTouchHints>();
            }
            // A quick-transfer binding stays held through the tapped item's Up frame.
            if (transferKey != KeyCode.None && (PortInput.Cancelled || (releaseTransferFrame >= 0 && Time.frameCount > releaseTransferFrame)))
            { PortInput.HoldKey(transferKey, false); transferKey = KeyCode.None; releaseTransferFrame = -1; dirty = true; }
            if (transferKey != KeyCode.None && PortInput.GetMouseButtonUp(0)) releaseTransferFrame = Time.frameCount;
            bool held = ItemMouseDragHandler.current != null && ItemMouseDragHandler.current.IsDraggingItem;
            bool canAdjust = ItemMouseDragHandler.current != null && ItemMouseDragHandler.current.CanAdjustTouchAmount;
            bool editing = StoreUIManager.IsAnyTyping();
            bool choosing = ChoiceOpen;
            if (editing && transferKey != KeyCode.None)
            { PortInput.HoldKey(transferKey, false); transferKey = KeyCode.None; releaseTransferFrame = -1; dirty = true; }
            string language = LocHelper.GetCurrentLocaleCode();
            float logicalScale = TouchInputBridge.Instance.PixelsPerPoint;
            if (held != dragging || canAdjust != quantity || editing != typing || choosing != choice || language != locale || safe != PortScreen.SafeArea ||
                scale != logicalScale || compact != PortScreen.Compact)
            { dragging = held; quantity = canAdjust; typing = editing; choice = choosing; locale = language; safe = PortScreen.SafeArea; scale = logicalScale; compact = PortScreen.Compact; dirty = true; }
            if (dirty) Layout();
        }
        // A compact tab row must not cover dialogue choices, matching the tooltip guard.
        private static bool ChoiceOpen =>
            (DialogUIManager.Instance != null && DialogUIManager.Instance.IsChoice()) ||
            (DialoguePhoneUIManager.Instance != null && DialoguePhoneUIManager.Instance.currentDialog != null &&
             DialoguePhoneUIManager.Instance.IsChoice());
        private void Build()
        {
            var go = new GameObject("Touch tools", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(PortTouchCanvas));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32000;
            root = go.transform as RectTransform;
            Add("菜单", "Menu", -1, () => { collapsed = !collapsed; if (collapsed) expanded = false; dirty = true; });
            Add("返回", "Back", 0, Back);
            Add("继续", "Continue", 0, Continue);
            Add("操作", "Actions", 0, () => { expanded = !expanded; dirty = true; });
            Add("全景", "Overview", 4, () => PortPhoneFocus.Instance?.Close());
            Add("背包", "Bag", 4, () => PortPhoneFocus.Instance?.Show(PortPhoneFocus.View.Inventory));
            Add("柜台", "Counter", 4, () => PortPhoneFocus.Instance?.Show(PortPhoneFocus.View.Counter));
            Add("交易", "Trade", 4, () => PortPhoneFocus.Instance?.Show(PortPhoneFocus.View.Trade));
            AddAction("顺时针", "Rotate CW", 1, KeyBindHelper.ROTATE_CW);
            AddAction("逆时针", "Rotate CCW", 1, KeyBindHelper.ROTATE_CCW);
            AddAction("翻转", "Flip", 1, KeyBindHelper.FLIP_ITEM);
            AddAction("复位", "Reset", 1, KeyBindHelper.RESET_ORIENTATION);
            Add("数量 −", "Count −", 3, () => ItemMouseDragHandler.current?.AdjustTouchAmount(-multiplier));
            Add("数量 +", "Count +", 3, () => ItemMouseDragHandler.current?.AdjustTouchAmount(multiplier));
            Add("×10", "×10", 3, () => { multiplier = multiplier == 10 ? 1 : 10; dirty = true; });
            Add("×100", "×100", 3, () => { multiplier = multiplier == 100 ? 1 : 100; dirty = true; });
            AddTransfer("移入背包", "To inventory", KeyBindHelper.QUICK_MOVE_INVENTORY);
            AddTransfer("移入展示柜", "To showcase", KeyBindHelper.QUICK_MOVE_SHOWCASE);
            AddTransfer("移入仓库", "To storage", KeyBindHelper.QUICK_MOVE_STORAGE);
            AddAction("排序", "Sort", 2, KeyBindHelper.SORT_MENU);
            AddAction("丢弃", "Discard", 2, KeyBindHelper.TRASH_ITEM);
            AddAction("固定模式", "Pin mode", 2, KeyBindHelper.PIN_MODE);
            AddAction("设置", "Settings", 2, KeyBindHelper.OPEN_OPTIONS);
            AddAction("操作提示", "Controls", 2, KeyBindHelper.CONTROL_HINTS);
            Add("下一位顾客", "Next customer", 2, null);
            var customer = entries[entries.Count - 1].Control;
            customer.Pressed = () =>
            {
                if (StoreUIManager.IsAnyTyping() || KeyBindHelper.SuppressHotkeys) return;
                customerKey = KeyBindHelper.Get(KeyBindHelper.CALL_NEXT_CUSTOMER);
                PortInput.HoldKey(customerKey, true);
            };
            customer.HoldEnded = accepted =>
            {
                if (!accepted) FindObjectOfType<StoreBell>()?.CancelTouchHotkeyHold();
                PortInput.HoldKey(customerKey, false); customerKey = KeyCode.None;
            };
            dirty = true;
        }
        private void AddAction(string zh, string en, int group, string id) => Add(zh, en, group, () => PortInput.PulseAction(id));
        private void AddTransfer(string zh, string en, string id)
        {
            Add(zh, en, 2, () =>
            {
                if (StoreUIManager.IsAnyTyping() || dragging) return;
                if (transferKey != KeyCode.None) PortInput.HoldKey(transferKey, false);
                transferKey = KeyBindHelper.Get(id);
                PortInput.HoldKey(transferKey, true); expanded = false; dirty = true;
            });
        }
        private void Add(string zh, string en, int group, Action action)
        {
            // Reuse the shipped button sprite/state/font treatment, not IMGUI.
            var go = CustomUIManager.Instance.SpawnElement(CustomUIManager.ElementKind.Button, root, null, "Touch " + en);
            if (go == null) throw new InvalidOperationException("Missing production toolbar button prefab");
            var element = CustomUIElement.Bind(go, en);
            if (element.button == null || element.text == null) throw new InvalidOperationException("Invalid production button prefab");
            foreach (var localizer in go.GetComponentsInChildren<TMPLocalizer>(true)) localizer.enabled = false;
            foreach (var localizer in go.GetComponentsInChildren<UnityEngine.Localization.Components.LocalizeStringEvent>(true)) localizer.enabled = false;
            var control = go.AddComponent<PortTouchControl>(); control.Clicked = action;
            entries.Add(new Entry { Control = control, Text = element.text, Zh = zh, En = en, Group = group });
        }
        private bool Visible(Entry entry) => entry.Group < 0 || (entry.Group == 0 && (!collapsed || typing)) ||
            (entry.Group == 1 && dragging) || (entry.Group == 2 && expanded && !collapsed) ||
            (entry.Group == 3 && quantity) ||
            (entry.Group == 4 && compact && EmporiumEntry.Instance != null && !typing && !dragging && !ChoiceOpen);
        private void Layout()
        {
            dirty = false;
            bool zh = locale != null && locale.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            float width = Mathf.Max(112, 112 * scale), height = 48 * scale, gap = 6 * scale;
            if (compact)
            {
                width = 80 * scale;
                height = 44 * scale;
                // Four persistent workspace tabs plus the menu handle fit a phone.
                width = Mathf.Min(width, (safe.width - 7 * gap) / 6);
            }
            int columns = Mathf.Max(3, Mathf.FloorToInt((safe.width - gap * 2) / (width + gap)));
            int total = entries.FindAll(Visible).Count;
            int index = 0;
            foreach (var entry in entries)
            {
                bool visible = Visible(entry);
                if (compact && !collapsed && entry.Group == 4) visible = false;
                entry.Control.gameObject.SetActive(visible);
                if (!visible) continue;
                entry.Text.font = FontLoader.Instance.GetFontByRole(FontLoader.FontRole.Noto_Sans, LocalizationSettings.SelectedLocale);
                entry.Text.text = zh ? entry.Zh : entry.En;
                if (typing && entry.En == "Back") entry.Text.text = zh ? "取消输入" : "Cancel edit";
                if (typing && entry.En == "Continue") entry.Text.text = zh ? "完成输入" : "Done";
                if ((entry.En == "×10" && multiplier == 10) || (entry.En == "×100" && multiplier == 100)) entry.Text.text = "[" + entry.Text.text + "]";
                if (entry.En == "Actions" && transferKey != KeyCode.None) entry.Text.text = zh ? "轻点转移" : "Tap to move";
                if (entry.En == "Menu" && !collapsed) entry.Text.text = zh ? "收起" : "Hide";
                entry.Text.enableAutoSizing = false; entry.Text.fontSize = (compact ? 15 : 18) * scale;
                var rect = entry.Control.transform as RectTransform;
                rect.anchorMin = rect.anchorMax = Vector2.zero; rect.pivot = Vector2.zero;
                rect.sizeDelta = new Vector2(width, height);
                // Top-left safe corner leaves the bottom trading/confirmation buttons uncovered.
                int row = index / columns;
                int rowCount = Mathf.Min(columns, total - row * columns);
                float rowInset = row == 0 ? 0 : (columns - rowCount) * (width + gap);
                rect.anchoredPosition = compact
                    ? new Vector2(safe.xMax - gap - width - index % columns * (width + gap),
                        safe.yMin + gap + index / columns * (height + gap))
                    : new Vector2(safe.xMin + gap + rowInset + index % columns * (width + gap),
                        safe.yMax - gap - height - index / columns * (height + gap));
                index++;
            }
        }
        private void Back()
        {
            if (StoreUIManager.IsAnyTyping()) { FinishText(true); return; }
            if (expanded) { expanded = false; dirty = true; return; }
            if (transferKey != KeyCode.None) { PortInput.HoldKey(transferKey, false); transferKey = KeyCode.None; dirty = true; return; }
            if (StoreUIManager.Instance != null && StoreUIManager.Instance.controlHintOverlay.activeSelf)
            { StoreUIManager.Instance.ToggleControlHintOverlay(); return; }
            if (PortPhoneFocus.Instance != null && PortPhoneFocus.Instance.Current != PortPhoneFocus.View.Overview)
            { PortPhoneFocus.Instance.Close(); return; }
            // Escape is the original reserved back contract; optional alternate binding remains unchanged.
            PortInput.PulseKey(KeyCode.Escape);
        }
        private void Continue()
        {
            if (StoreUIManager.IsAnyTyping())
            {
                FinishText(false);
                return;
            }
            if (StoreUIManager.Instance != null) PortInput.PulseAction(KeyBindHelper.ADVANCE_DIALOGUE);
            else
            {
                var frame = FindObjectOfType<NewGamePanelFrame>();
                if (frame != null && frame.continueButton.IsInteractable()) frame.continueButton.onClick.Invoke();
            }
        }
        private static void FinishText(bool cancel)
        {
            var system = EventSystem.current;
            var selected = system == null ? null : system.currentSelectedGameObject;
            var input = selected == null ? null : selected.GetComponent<TMP_InputField>();
            if (input == null || !input.isFocused) return;
            // TMP reads keyboard Events, not PortInput. Mirror its public editing
            // path so Escape sets wasCanceled/restores the original text, and Done
            // sends one submit before onEndEdit. Never emit a gameplay hotkey here.
            input.ProcessEvent(Event.KeyboardEvent(cancel ? "escape" : "return"));
            if (!cancel) input.onSubmit.Invoke(input.text);
            if (input != null) input.DeactivateInputField();
            // End-edit callbacks can open another field; don't deselect that field.
            if (system.currentSelectedGameObject == selected) system.SetSelectedGameObject(null);
        }
    }
}
