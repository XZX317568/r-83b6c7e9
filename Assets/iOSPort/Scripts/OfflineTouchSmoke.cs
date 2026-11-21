#if PORT_OFFLINE_DESKTOP
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace ProbablyStolen.Port
{
    internal static class OfflineTouchSmoke
    {
        private static readonly List<string> checks = new List<string>();
        private static IReadOnlyList<PortContact> current = Array.Empty<PortContact>();
        private static void Require(bool value, string message) { if (!value) throw new Exception("Touch smoke: " + message); }
        private static void Install()
        {
            Require(TouchInputBridge.IsRunning, "Preview bridge not installed");
            TouchInputBridge.Instance.TestContacts = () => current;
        }
        internal static IEnumerator Frame(params PortContact[] contacts)
        {
            Install(); current = contacts;
            yield return null;
            yield return new WaitForEndOfFrame();
        }
        private static PortContact C(Vector2 point, TouchPhase phase, int id = 71) => new PortContact(id, point, phase);
        internal static Vector2 Center(RectTransform rect)
            => RectPoint(rect, .5f, .5f);
        private static Vector2 RectPoint(RectTransform rect, float x, float y)
        {
            var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            return RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                rect.TransformPoint(new Vector2(Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, x), Mathf.Lerp(rect.rect.yMin, rect.rect.yMax, y))));
        }
        internal static Button ButtonForMethod(string method, UnityEngine.Object target = null)
        {
            foreach (var button in UnityEngine.Object.FindObjectsOfType<Button>())
                for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                    if (button.onClick.GetPersistentMethodName(i) == method &&
                        (target == null || button.onClick.GetPersistentTarget(i) == target)) return button;
            throw new Exception("No active production button for " + method);
        }
        internal static IEnumerator Tap(Button button)
        {
            Require(button != null && button.IsActive() && button.IsInteractable(), "Button not interactable");
            int clicks = 0;
            string name = button.name;
            int instanceId = button.GetInstanceID();
            UnityEngine.Events.UnityAction count = () => clicks++;
            button.onClick.AddListener(count);
            Vector2 point = Center(button.transform as RectTransform);
            string preHits = DescribeHits(point);
            yield return Frame(C(point, TouchPhase.Began));
            Require(!PortInput.GetMouseButtonDown(0), "Pending touch leaked Down");
            yield return Frame(C(point, TouchPhase.Ended));
            Require(PortInput.GetMouseButtonDown(0) && !PortInput.GetMouseButtonUp(0), "Tap Down not separated");
            string press = DescribePress();
            yield return Frame();
            string postPress = DescribePress();
            Vector2 now = button != null ? Center(button.transform as RectTransform) : Vector2.zero;
            Require(clicks == 1, name + " expected one UGUI click, got " + clicks + " at " + point +
                "; now=" + now + "; hits=" + DescribeHits(point) +
                "; pre=" + preHits + "; press=" + press + "; post=" + postPress +
                "; destroyed=" + (button == null) + "; id=" + instanceId +
                "; modPanel=" + (OfflineModMenu.Handle != null) +
                "; modPanelVisible=" + (OfflineModMenu.Handle != null && OfflineModMenu.Handle.IsVisible));
            if (button != null) button.onClick.RemoveListener(count);
            checks.Add("production-UGUI-tap:" + name);
            yield return Frame();
        }
        private static string DescribePress()
        {
            var system = EventSystem.current;
            var module = system != null ? system.GetComponent<PortStandaloneInputModule>() : null;
            if (module == null) return "no-module";
            var field = typeof(PointerInputModule).GetField("m_PointerData",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var data = field.GetValue(module) as System.Collections.IDictionary;
            if (data == null || data.Count == 0) return "empty";
            var parts = new List<string>();
            foreach (System.Collections.DictionaryEntry pair in data)
            {
                var p = pair.Value as PointerEventData;
                parts.Add("k=" + pair.Key + " press=" + (p.pointerPress == null ? "null" : p.pointerPress.name) +
                    " click=" + (p.pointerClick == null ? "null" : p.pointerClick.name) +
                    " eligible=" + p.eligibleForClick + " pos=" + p.position);
            }
            return string.Join("|", parts);
        }
        private static string DescribeHits(Vector2 point)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            if (hits.Count == 0) return "none";
            var names = new List<string>();
            for (int i = 0; i < hits.Count && i < 4; i++) names.Add(hits[i].gameObject.name);
            return string.Join(",", names);
        }
        internal static IEnumerator Toolbar(string name)
        {
            var control = PortTouchControl.Controls.FirstOrDefault(c => c.name == "Touch " + name);
            if (control == null || !control.isActiveAndEnabled)
            {
                // Collapsed toolbar: unfold through the always-visible Menu handle first.
                var menu = PortTouchControl.Controls.Single(c => c.name == "Touch Menu");
                var menuPoint = Center(menu.transform as RectTransform);
                yield return Frame(C(menuPoint, TouchPhase.Began, 80));
                Require(!PortInput.GetMouseButtonDown(0), "Menu press leaked to game");
                yield return Frame(C(menuPoint, TouchPhase.Ended, 80));
                yield return Frame();
            }
            control = PortTouchControl.Controls.Single(c => c.name == "Touch " + name);
            var point = Center(control.transform as RectTransform);
            yield return Frame(C(point, TouchPhase.Began, 80));
            Require(!PortInput.GetMouseButtonDown(0), "Toolbar press leaked to game");
            yield return Frame(C(point, TouchPhase.Ended, 80));
            yield return Frame();
        }
        internal static IEnumerator RenameText(RectTransform plate, int slot, string output)
        {
            OfflineSaveSmoke.RequireDomain();
            var title = plate.GetComponentsInChildren<WildNetworkSlot>().Single(s => s.id == "rename");
            string original = SaveUIManager.GetPreview(slot).GetDisplayName();
            string changed = "触屏测试 Shop 123";
            var report = new JArray();
            foreach (var operation in new[] { "cancel", "commit", "restore" })
            {
                Vector2 point = Center(title.transform as RectTransform);
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                Require(hits.Count > 0 && hits[0].gameObject == title.gameObject, "Save title is obscured");
                yield return Frame(C(point, TouchPhase.Began));
                yield return Frame(C(point, TouchPhase.Ended));
                yield return Frame();
                yield return Frame();
                var input = plate.GetComponentInChildren<TMP_InputField>();
                Require(input != null && input.isFocused && StoreUIManager.IsAnyTyping(), "Touch title did not focus production rename field");
                int edits = 0, submits = 0;
                UnityEngine.Events.UnityAction<string> edited = _ => edits++;
                UnityEngine.Events.UnityAction<string> submitted = _ => submits++;
                input.onEndEdit.AddListener(edited); input.onSubmit.AddListener(submitted);
                // Character delivery uses TMP's keyboard-event path. This checks
                // the real field, not iPad's native keyboard/IME, which needs a device.
                input.ProcessEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.A, modifiers = EventModifiers.Control });
                string value = operation == "restore" ? original : changed;
                foreach (char c in value) input.ProcessEvent(new Event { type = EventType.KeyDown, character = c });
                input.ForceLabelUpdate();
                Require(input.text == value, "Production field rejected input characters");
                yield return Toolbar("Actions");
                yield return Toolbar("Settings");
                Require(input.isFocused && !PortInput.GetKey(KeyBindHelper.Get(KeyBindHelper.OPEN_OPTIONS)), "Typing did not suppress settings hotkey");
                yield return Toolbar("Actions");
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-text-" + operation + ".png"));
                yield return Frame();
                yield return Toolbar(operation == "cancel" ? "Back" : "Continue");
                yield return Frame();
                Require(!input.isFocused && !StoreUIManager.IsAnyTyping(), "Toolbar did not finish edit");
                Require(edits == 1 && submits == (operation == "cancel" ? 0 : 1), "Editing callbacks were lost/duplicated");
                Require(input.wasCanceled == (operation == "cancel"), "Cancel/commit semantics lost");
                string expected = operation == "commit" ? changed : original;
                Require(SaveUIManager.GetPreview(slot).GetDisplayName() == expected, "Production rename saved wrong value");
                Require(!PortInput.GetKey(KeyCode.Escape) && !PortInput.GetKey(KeyBindHelper.Get(KeyBindHelper.ADVANCE_DIALOGUE)), "Edit completion leaked gameplay hotkey");
                report.Add(new JObject { ["operation"] = operation, ["savedName"] = expected, ["endEdits"] = edits, ["submits"] = submits, ["cancelled"] = input.wasCanceled });
                File.WriteAllText(Path.Combine(output, "touch-text.json"), report.ToString());
                input.onEndEdit.RemoveListener(edited); input.onSubmit.RemoveListener(submitted);
            }
        }
        private static IEnumerator HeldToolbar(string name, Vector2 held)
        {
            var control = PortTouchControl.Controls.Single(c => c.name == "Touch " + name);
            var point = Center(control.transform as RectTransform);
            yield return Frame(C(held, TouchPhase.Stationary), C(point, TouchPhase.Began, 73));
            yield return Frame(C(held, TouchPhase.Stationary), C(point, TouchPhase.Ended, 73));
            yield return Frame(C(held, TouchPhase.Stationary));
            Require(ItemMouseDragHandler.current.IsDraggingItem && !PortInput.Pointer.TwoFinger, name + " interrupted held item");
        }
        private static Vector2 WorldControlPoint(Component target)
        {
            var renderer = target.GetComponentInChildren<Renderer>();
            var collider = target.GetComponent<Collider2D>();
            Require(renderer != null || collider != null, "World control has no bounds: " + target.name);
            var center = collider != null ? collider.bounds.center : renderer.bounds.center;
            var hits = new List<RaycastResult>();
            var obstructions = new List<string>();
            foreach (var camera in Camera.allCameras)
            {
                Vector2 point = camera.WorldToScreenPoint(center);
                hits.Clear();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                if (hits.Count > 0 && hits[0].gameObject.GetComponentInParent(target.GetType()) == target) return point;
                obstructions.Add(camera.name + "@" + point + ":" + (hits.Count > 0 ? hits[0].gameObject.name : "no hit"));
            }
            throw new Exception("No unobstructed production raycast for " + target.name + "; " + string.Join("; ", obstructions));
        }
        internal static IEnumerator WorldControl(Component target)
        {
            var point = WorldControlPoint(target);
            yield return Frame(C(point, TouchPhase.Began));
            var hold = target as IHoldClickable;
            if (hold != null && hold.ShouldRequireHold())
            {
                float deadline = Time.unscaledTime + hold.HoldDuration + .1f;
                while (Time.unscaledTime < deadline) yield return Frame(C(point, TouchPhase.Stationary));
            }
            yield return Frame(C(point, TouchPhase.Ended));
            yield return Frame();
            yield return Frame();
        }
        internal static IEnumerator DragItem(GameItem item, GameGridInventory target)
        {
            var element = item as GameItemElement;
            Require(element != null, "Item has no production renderer");
            var slot = target.TryFindOneValidInventorySlot(item);
            Require(slot != null && slot.IsValid() && slot.targetItem == null && slot.itemGridShape != null,
                "No vacant grid position for " + item.identifier);
            var shape = slot.itemGridShape;
            var canvas = target.rectTransform.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var world = target.rectTransform.TransformPoint(new Vector2(
                (shape.minX + shape.globalWidth * .5f) * UISettings.current.gridSize,
                -(shape.minY + shape.globalHeight * .5f) * UISettings.current.gridSize));
            Vector2 destination = RectTransformUtility.WorldToScreenPoint(camera, world);
            Vector2 source = Center(element.rotator.rectTransform);
            Require(RenderHandler.RaycastElement<GameItemElement>(source) == element, "Source item obscured: " + item.identifier + " at " + source);
            yield return Frame(C(source, TouchPhase.Began));
            yield return Frame(C(source + new Vector2(25, 0), TouchPhase.Moved));
            yield return Frame(C(source + new Vector2(30, 0), TouchPhase.Moved));
            Require(ItemMouseDragHandler.current.IsDraggingItem, "Drag did not start: " + item.identifier);
            Vector2 cursor = source + new Vector2(30, 0);
            // Read the actual ghost's rendered center to preserve the grab offset.
            for (int i = 0; i < 3; i++)
            {
                cursor += destination - Center(element.fakeRotator.rectTransform);
                yield return Frame(C(cursor, TouchPhase.Moved));
            }
            yield return Frame(C(cursor, TouchPhase.Stationary));
            yield return Frame(C(cursor, TouchPhase.Ended));
            yield return Frame();
            Require(item.parentInventory == target && !ItemMouseDragHandler.current.IsDraggingItem,
                "Touch drop did not reach target: " + item.identifier + " cursor=" + cursor + " destination=" + destination);
        }
        private static bool PrivateFlag(object target, string name) => (bool)target.GetType().GetField(name,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(target);
        private static IEnumerator HoldControls(string output)
        {
            var store = PlayerStore.Instance;
            var oldClient = store.currentClientInstance;
            var oldState = store.storeState;
            bool oldInstant = EmporiumOption.Instance.instantCallNextCustomer;
            // Unsaved condition fixture: a present client requires confirmation.
            // Closed shop keeps RingBell's verified audio effect from changing
            // the real queue. No production click/hold handler is called here.
            store.currentClientInstance = StoreClientInstance.CreateClientInstance(StoreClientListStory.CreateFoodSellerStory());
            store.storeState = PlayerStore.StoreState.CLOSED;
            EmporiumOption.Instance.instantCallNextCustomer = false;
            var bell = UnityEngine.Object.FindObjectOfType<StoreBell>();
            var interactable = bell.GetComponent<Interactable>();
            try
            {
                yield return Frame();
                var point = WorldControlPoint(bell);
                Require(bell.ShouldRequireHold() && interactable.isAvailable, "Bell hold fixture unavailable");
                bell.audioSource.Stop();
                yield return Frame(C(point, TouchPhase.Began));
                Require(PrivateFlag(interactable, "holdActive") && PortInput.GetMouseButton(0), "World bell did not begin production hold");
                yield return Frame(C(point, TouchPhase.Ended));
                yield return Frame();
                Require(!bell.audioSource.isPlaying, "Short world tap bypassed hold confirmation");
                yield return Frame(C(point, TouchPhase.Began));
                float deadline = Time.unscaledTime + .5f;
                while (Time.unscaledTime < deadline) yield return Frame(C(point, TouchPhase.Stationary));
                Require(!PortInput.GetMouseButton(1), "World hold became right click");
                TouchInputBridge.ResetState();
                yield return Frame(C(point, TouchPhase.Ended));
                yield return Frame();
                Require(!PrivateFlag(interactable, "holdActive") && !bell.audioSource.isPlaying, "Focus cancellation committed world hold");
                yield return Frame(C(point, TouchPhase.Began));
                deadline = Time.unscaledTime + .5f;
                while (Time.unscaledTime < deadline) yield return Frame(C(point, TouchPhase.Stationary));
                yield return Frame(C(point, TouchPhase.Ended));
                yield return Frame();
                Require(bell.audioSource.isPlaying && !PrivateFlag(interactable, "holdActive"), "Completed world hold did not ring production bell");
                checks.Add("production-world-bell-short-hold-cancel-and-confirm");
                bell.audioSource.Stop();
                yield return Toolbar("Actions");
                var control = PortTouchControl.Controls.Single(c => c.name == "Touch Next customer");
                point = Center(control.transform as RectTransform);
                yield return Frame(C(point, TouchPhase.Began, 80));
                Require(PrivateFlag(bell, "keyHoldActive"), "Toolbar did not start production hotkey hold");
                deadline = Time.unscaledTime + .5f;
                while (Time.unscaledTime < deadline) yield return Frame(C(point, TouchPhase.Stationary, 80));
                TouchInputBridge.ResetState();
                yield return Frame(C(point, TouchPhase.Ended, 80));
                yield return Frame();
                Require(!bell.audioSource.isPlaying && !PrivateFlag(bell, "keyHoldActive"), "Cancelled toolbar hold rang bell");
                yield return Frame(C(point, TouchPhase.Began, 80));
                deadline = Time.unscaledTime + .5f;
                while (Time.unscaledTime < deadline) yield return Frame(C(point, TouchPhase.Stationary, 80));
                yield return Frame(C(point, TouchPhase.Ended, 80));
                Require(bell.audioSource.isPlaying && !PortInput.GetKey(KeyBindHelper.Get(KeyBindHelper.CALL_NEXT_CUSTOMER)),
                    "Toolbar confirmation did not ring or left held key");
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-hold-confirm.png"));
                checks.Add("production-toolbar-customer-hold-cancel-confirm-release");
                yield return Toolbar("Actions");
            }
            finally
            {
                TouchInputBridge.ResetState();
                store.currentClientInstance = oldClient; store.storeState = oldState;
                EmporiumOption.Instance.instantCallNextCustomer = oldInstant;
            }
            yield return Frame();
        }
        private static IEnumerator OptionsScroll(string output)
        {
            yield return Toolbar("Actions");
            yield return Toolbar("Settings");
            yield return new WaitForSecondsRealtime(.5f);
            var options = GameOptionUIManager.Instance;
            Require(options.IsOpen, "Settings binding did not open production options");
            var window = (CustomUIWindow)typeof(GameOptionUIManager).GetField("window",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(options);
            var scroll = window.root.GetComponentsInChildren<ScrollRect>().Single(s => s.IsActive() && s.vertical);
            Require(scroll.content.rect.height > scroll.viewport.rect.height, "Production options have no scrollable content");
            var point = Center(scroll.viewport);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<ScrollRect>() == scroll, "Options viewport is obscured");
            float before = scroll.verticalNormalizedPosition;
            var left = point - new Vector2(25, 0); var right = point + new Vector2(25, 0);
            yield return Frame(C(left, TouchPhase.Began), C(right, TouchPhase.Began, 72));
            for (int i = 1; i <= 6; i++)
            {
                var delta = new Vector2(0, i * 12);
                yield return Frame(C(left + delta, TouchPhase.Moved), C(right + delta, TouchPhase.Moved, 72));
                Require(!PortInput.GetMouseButton(0) && !PortInput.GetMouseButton(1), "Two-finger list scroll generated a click");
            }
            yield return Frame(C(left + new Vector2(0, 72), TouchPhase.Ended), C(right + new Vector2(0, 72), TouchPhase.Ended, 72));
            yield return Frame();
            Require(scroll.verticalNormalizedPosition < before, "Two-finger motion did not scroll production options down");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-options-scroll.png"));
            File.WriteAllText(Path.Combine(output, "touch-scroll.json"), new JObject {
                ["target"] = "GameOptionUIManager production ScrollRect", ["before"] = before,
                ["after"] = scroll.verticalNormalizedPosition, ["noPointerClick"] = true
            }.ToString());
            yield return Toolbar("Back"); // Collapse the tools first.
            yield return Toolbar("Back");
            Require(!options.IsOpen, "Back binding did not close production options");
            checks.Add("toolbar-settings-two-finger-production-scroll-and-back");
        }
        private static IEnumerator Dual(Vector2 center, Vector2 pan, float pinch)
        {
            Vector2 left = center - new Vector2(60, 0), right = center + new Vector2(60, 0);
            yield return Frame(C(left, TouchPhase.Began), C(right, TouchPhase.Began, 72));
            for (int i = 1; i <= 4; i++)
            {
                float fraction = i / 4f;
                yield return Frame(C(left + (pan - new Vector2(pinch / 2, 0)) * fraction, TouchPhase.Moved),
                    C(right + (pan + new Vector2(pinch / 2, 0)) * fraction, TouchPhase.Moved, 72));
                Require(!PortInput.GetMouseButton(0) && !PortInput.GetMouseButton(1), "Panel gesture generated mouse hold");
            }
            yield return Frame(C(left + pan - new Vector2(pinch / 2, 0), TouchPhase.Ended),
                C(right + pan + new Vector2(pinch / 2, 0), TouchPhase.Ended, 72));
            yield return Frame();
        }
        internal static IEnumerator Panels(string output)
        {
            OfflineSaveSmoke.RequireDomain();
            var store = PlayerStore.Instance;
            var oldClient = store.currentClientInstance;
            // Unsaved UI fixture after the loaded save has been compared.
            // The day-two report is a paper panel, not one of CloseAllUI's three
            // named windows. Close it through the same Back action as the player.
            yield return Toolbar("Back");
            store.currentClientInstance = StoreClientInstance.CreateClientInstance(StoreClientListStory.CreateFoodSellerStory());
            var report = new JArray();
            try
            {
                foreach (var size in new[] { new Vector2Int(1440, 1080), new Vector2Int(1728, 1080) })
                {
                    Screen.SetResolution(size.x, size.y, false);
                    yield return new WaitForSecondsRealtime(2);
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-panel-before-" + size.x + ".png"));
                    yield return new WaitForSecondsRealtime(.2f);
                    if (!NegociationUIManager.Instance.IsOpen) yield return WorldControl(UnityEngine.Object.FindObjectOfType<StoreTablet>());
                    yield return new WaitForSecondsRealtime(.5f);
                    var ui = NegociationUIManager.Instance.uiObject.GetComponent<StoreUI>();
                    var panel = UnityEngine.Object.FindObjectOfType<NegotiationTabletFrame>().panel;
                    Require(ui.zoomable && ui.GetComponent<UIDragHandler>() != null, "Production tablet is missing its panel controls");
                    // Use the actual title strip, where the first hit belongs
                    // to this window rather than any nested body control.
                    Vector2 center = RectPoint(panel, .35f, .98f);
                    var hits = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = center }, hits);
                    Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<StoreUI>() == ui &&
                        hits[0].gameObject.GetComponentInParent<ScrollRect>() == null, "Tablet title routes to another control: " +
                        (hits.Count > 0 ? hits[0].gameObject.name : "no hit"));
                    float initialScale = ui.transform.localScale.x;
                    yield return Dual(center, Vector2.zero, -80);
                    float smallScale = ui.transform.localScale.x;
                    Require(smallScale < initialScale && store.storeUIZoomLevels[ui.identifier] == 3,
                        "Pinch did not use original 0.75 zoom/save step");
                    center = RectPoint(panel, .35f, .98f);
                    yield return Dual(center, Vector2.zero, 80);
                    Require(Mathf.Abs(ui.transform.localScale.x - initialScale) < .001f && store.storeUIZoomLevels[ui.identifier] == 1,
                        "Spread did not restore original zoom step");
                    Vector2 before = Center(panel);
                    yield return Dual(RectPoint(panel, .35f, .98f), new Vector2(-60, -20), 0);
                    Vector2 after = Center(panel);
                    Require(after.x < before.x - 20 && after.y < before.y - 5, "Two-finger pan did not move production tablet");
                    report.Add(new JObject { ["width"] = size.x, ["height"] = size.y,
                        ["initialScale"] = initialScale, ["pinchedScale"] = smallScale,
                        ["panX"] = after.x - before.x, ["panY"] = after.y - before.y,
                        ["savedZoomLevel"] = store.storeUIZoomLevels[ui.identifier] });
                    File.WriteAllText(Path.Combine(output, "touch-panels.json"), report.ToString());
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-panel-" + size.x + ".png"));
                    yield return new WaitForSecondsRealtime(.5f);
                    yield return Tap(UnityEngine.Object.FindObjectOfType<NegotiationTabletFrame>().closeButton);
                }
            }
            finally { store.currentClientInstance = oldClient; TouchInputBridge.ResetState(); }
        }
        internal static IEnumerator GridScroll(string output)
        {
            OfflineSaveSmoke.RequireDomain();
            yield return Toolbar("Back"); // Close the loaded day-two report.
            Screen.SetResolution(1440, 1080, false);
            yield return new WaitForSecondsRealtime(2);
            var directories = DirectoryMaster.GetDictionaryClassNameList<GameItem>();
            File.WriteAllText(Path.Combine(output, "registered-item-directories.json"), new JObject {
                ["directories"] = new JArray(directories),
                ["itemIdentifierCount"] = DirectoryMaster.GetIdentifierList<GameItem>().Distinct().Count(),
                ["unusedDirectoryRegistered"] = directories.Contains("UnusedDirectory")
            }.ToString());
            var overlay = OverlayHandler.current;
            var items = Enumerable.Range(0, 100).Select(_ => DirectoryMaster.Item("junk")).ToList();
            int chosen = 0, cancelled = 0;
            // Populate the real chooser as an unsaved fixture; only the gestures
            // use input. No inventory scroll/click handler is invoked by the test.
            overlay.ShowChooseItem(items, "触屏滚动测试", chooseAction: _ => chosen++, noAction: () => cancelled++);
            try
            {
                yield return new WaitForSecondsRealtime(.5f);
                var grid = overlay.itemChooseInventory;
                Require(grid.childItems.Count == items.Count && grid.GetMinVisibleHeight() > grid.GetVisibleHeight(), "Production chooser fixture cannot scroll");
                string beforeItems = JsonUtility.ToJson(new SaveState { saveItems = SaveManager.EncodeNodes(grid) });
                var point = Center(grid.rectTransform);
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                var node = hits.Count == 0 ? null : hits[0].gameObject.GetComponentInParent<TreeNodeRender>();
                Require(node != null && node.FindParentElement<GameGridScrollableInventory>() == grid, "Chooser grid center is obscured");
                float before = grid.GetScroll();
                yield return Dual(point, new Vector2(0, 120), 0);
                float after = grid.GetScroll();
                Require(after > before && chosen == 0 && !ItemMouseDragHandler.current.IsDraggingItem,
                    "Two-finger grid scroll failed or selected/dragged an item");
                Require(beforeItems == JsonUtility.ToJson(new SaveState { saveItems = SaveManager.EncodeNodes(grid) }), "Scrolling changed chooser items");
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-grid-scrolled.png"));
                yield return new WaitForSecondsRealtime(.3f);
                yield return Dual(point, new Vector2(0, -120), 0);
                Require(Mathf.Abs(grid.GetScroll() - before) < .001f && chosen == 0, "Reverse grid scroll did not restore position");
                yield return Toolbar("Back");
                Require(cancelled == 1 && !overlay.itemChooseWindow.IsVisible(), "Back did not cancel real chooser once");
                File.WriteAllText(Path.Combine(output, "touch-grid.json"), new JObject {
                    ["target"] = "OverlayHandler production GameGridScrollableInventory", ["fixtureItems"] = items.Count,
                    ["before"] = before, ["after"] = after, ["restored"] = grid.GetScroll(),
                    ["chosen"] = chosen, ["cancelled"] = cancelled, ["unchangedItemData"] = true
                }.ToString());
            }
            finally
            {
                overlay.HideChooseItem();
                foreach (var item in items) item.Destroy();
                TouchInputBridge.ResetState();
            }
        }
        internal static IEnumerator Choices(string output)
        {
            OfflineSaveSmoke.RequireDomain();
            yield return Toolbar("Back");
            TutorialUIManager.Instance.CloseAllTutorial();
            var store = PlayerStore.Instance;
            var manager = DialogUIManager.Instance;
            Require(manager.currentDialog == null, "Existing conversation must finish before choice fixture");
            var oldClient = store.currentClientInstance;
            var oldCash = store.playerCash;
            int oldPromotionDay = store.appraisalPromotionDay;
            int oldRank = store.appraiserLevel;
            var report = new JArray();
            var choiceItems = new List<GameItem>();
            try
            {
                foreach (string language in new[] { "zh", "en" })
                foreach (int width in new[] { 1440, 1728 })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(language);
                    Screen.SetResolution(width, 1080, false);
                    yield return new WaitForSecondsRealtime(1);
                    store.playerCash = 0;
                    store.appraisalPromotionDay = -1;
                    // Original promotion conversation and callbacks, not a replacement
                    // button. Enter its choice line without advancing/saving this quest.
                    var client = StoreClientListAppraisal.CreatePromotionOffer();
                    store.currentClientInstance = StoreClientInstance.CreateClientInstance(client);
                    var branch = client.mainDialogue;
                    while (branch != null && branch.choices.Count == 0) branch = branch.nextDialogue;
                    Require(branch != null && branch.choices.Count == 3, "Original promotion branch changed");
                    choiceItems.AddRange(branch.choices.Select(c => c.Item1));
                    Require(manager.StartDialogue(branch), "Production choice dialogue did not start");
                    yield return Toolbar("Continue");
                    float deadline = Time.realtimeSinceStartup + 10;
                    while (!manager.dialogChoiceBubbles[1].gameObject.activeInHierarchy && Time.realtimeSinceStartup < deadline)
                        yield return Frame();
                    var disabled = manager.dialogChoiceBubbles[0];
                    var enabled = manager.dialogChoiceBubbles[1];
                    Require(disabled.gameObject.activeInHierarchy && enabled.gameObject.activeInHierarchy, "Choice bubbles did not appear through dialogue flow");
                    Require(!disabled.IsInteractable() && !disabled.GetComponent<Button>().IsInteractable() && enabled.IsInteractable(), "Original insufficient-funds gate was lost");
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, "choices-" + language + "-" + width + ".png"));
                    yield return Frame();
                    Require(!OverlayHandler.current.GetTooltipWindow().IsVisible(), "Retained item tooltip obscures dialogue choices");
                    var targets = new JArray();
                    float previousBottom = float.PositiveInfinity;
                    for (int i = 0; i < 3; i++)
                    {
                        var bubble = manager.dialogChoiceBubbles[i];
                        bubble.TMP.ForceMeshUpdate();
                        Require(bubble.TMP.text == branch.choices[i].Item2.plainText && !bubble.TMP.isTextOverflowing,
                            "Choice label missing or clipped index=" + i + " text=" + bubble.TMP.text +
                            " expected=" + branch.choices[i].Item2.plainText + " overflow=" + bubble.TMP.isTextOverflowing +
                            " rect=" + bubble.TMP.rectTransform.rect + " preferred=" + bubble.TMP.preferredHeight);
                        var rect = (RectTransform)bubble.transform;
                        Vector2 bottomLeft = RectPoint(rect, 0, 0), topRight = RectPoint(rect, 1, 1);
                        Vector2 logicalSize = (topRight - bottomLeft) / TouchInputBridge.Instance.PixelsPerPoint;
                        Require(logicalSize.x >= 43.9f && logicalSize.y >= 43.9f, "Choice touch target below 44 logical points: " + logicalSize);
                        Require(topRight.y < previousBottom, "Choice touch targets overlap");
                        Require(Screen.safeArea.Contains(bottomLeft) && Screen.safeArea.Contains(topRight), "Choice outside screen safe area");
                        previousBottom = bottomLeft.y;
                        targets.Add(new JObject { ["index"] = i, ["widthPoints"] = logicalSize.x, ["heightPoints"] = logicalSize.y,
                            ["textHeight"] = bubble.TMP.rectTransform.rect.height, ["preferredTextHeight"] = bubble.TMP.preferredHeight });
                    }
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, "choices-" + language + "-" + width + ".png"));
                    yield return Frame();
                    // Continue may finish typing but must never pick the first choice.
                    yield return Toolbar("Continue");
                    Require(manager.currentDialog == branch && store.appraisalPromotionDay == -1, "Continue selected a choice implicitly");
                    Vector2 point = Center(disabled.transform as RectTransform);
                    var hits = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                    Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<DialogChoiceBubble>() == disabled, "Disabled choice was obscured, not tested");
                    yield return Frame(C(point, TouchPhase.Began));
                    yield return Frame(C(point, TouchPhase.Ended));
                    yield return Frame();
                    yield return Frame();
                    Require(manager.currentDialog == branch && store.playerCash == 0 && store.appraiserLevel == oldRank && store.appraisalPromotionDay == -1,
                        "Disabled choice executed a promotion or changed branch");
                    yield return Tap(enabled.GetComponent<Button>());
                    Require(manager.currentDialog == branch.choices[1].Item2 && store.appraisalPromotionDay == StoreStation.Instance.dayCounter + AppraisalRankHelper.PROMOTION_RETRY_DAYS,
                        "Enabled choice did not execute original postpone callback");
                    Require(manager.dialogChoiceBubbles.All(b => !b.gameObject.activeSelf), "Choice buttons stayed active after selection");
                    Require(store.playerCash == 0 && store.appraiserLevel == oldRank, "Postpone changed cash or rank");
                    report.Add(new JObject { ["locale"] = language, ["width"] = width, ["height"] = 1080,
                        ["source"] = "StoreClientListAppraisal.CreatePromotionOffer", ["disabledIndex"] = 0,
                        ["selectedIndex"] = 1, ["retryDay"] = store.appraisalPromotionDay,
                        ["continueDoesNotSelect"] = true, ["singleUGUIClick"] = true, ["touchTargets"] = targets });
                    File.WriteAllText(Path.Combine(output, "touch-choices.json"), report.ToString());
                    // Stop before the deferred follow-up leaves the customer. This is
                    // an unsaved branch fixture, not a completed promotion quest.
                    manager.EndConversation();
                    manager.StopAllTrackedDialogueCoroutines();
                    yield return Frame();
                }
            }
            finally
            {
                manager.EndConversation(); manager.StopAllTrackedDialogueCoroutines();
                store.currentClientInstance = oldClient; store.playerCash = oldCash;
                store.appraisalPromotionDay = oldPromotionDay;
                foreach (var item in choiceItems) item.Destroy();
                TouchInputBridge.ResetState();
            }
        }
        internal static IEnumerator Hints(string output, bool touch)
        {
            OfflineSaveSmoke.RequireDomain();
            if (touch) yield return Toolbar("Back");
            else StoreUIManager.Instance.ResolveEscape();
            var manager = StoreUIManager.Instance;
            var tutorial = TutorialUIManager.Instance;
            tutorial.CloseAllTutorial();
            var roots = new[] { tutorial.tutorial3, tutorial.tutorialDoubleClick, tutorial.tutorialQuickTransfer,
                tutorial.tutorialBuyDrag, tutorial.tutorialSellDrag, tutorial.tutorialAdvanceDialog,
                tutorial.tutorialMultiSelect, tutorial.tutorialSortMenu };
            var expected = new HashSet<string> { "tuto_right_click", "tuto_double_click", "tuto_transfer", "tuto_buy",
                "tuto_sell", "tuto_advance_dialog", "tuto_drag_select", "tuto_sort_menu" };
            var report = new JArray();
            foreach (var language in new[] { "zh", "en" })
            {
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(language);
                yield return new WaitForEndOfFrame();
                var calendar = UnityEngine.Object.FindObjectOfType<StoreCalendar>();
                Require(calendar != null, "Production calendar is missing");
                string day = LocHelper.GetLocalizedMechanic("mech_calendar_day", StoreStation.Instance.dayCounter, calendar.GetDayOfWeek());
                Require(calendar.dayTMP.text.StartsWith(day, StringComparison.Ordinal), "Calendar retained previous-language text at render time");
                Require(calendar.dayTMP.font == FontLoader.Instance.GetFontByRole(FontLoader.FontRole.Tektur, LocalizationSettings.SelectedLocale), "Calendar font does not match locale");
                yield return new WaitForSecondsRealtime(1);
                var seen = new HashSet<string>();
                foreach (var root in roots)
                {
                    root.SetActive(true);
                    yield return new WaitForSecondsRealtime(.3f);
                    foreach (var localizer in root.GetComponentsInChildren<LocalizeStringEvent>())
                    {
                        var table = LocalizationSettings.StringDatabase.GetTable(localizer.StringReference.TableReference);
                        var entry = table.GetEntryFromReference(localizer.StringReference.TableEntryReference);
                        if (table.TableCollectionName != "Tutorial" || !expected.Contains(entry.Key)) continue;
                        var text = localizer.GetComponent<TextMeshProUGUI>();
                        Require(text != null, "Tutorial has no actual TMP label");
                        string original = localizer.StringReference.GetLocalizedString();
                        string displayed = text.text;
                        Require(displayed == (touch ? PortTouchCopy.Text("Tutorial", entry.Key, original) : original), "Tutorial localizer bypassed mode-specific text: " + entry.Key);
                        if (touch) Require(!System.Text.RegularExpressions.Regex.IsMatch(displayed, "(?i)ctrl|space|mouse|right.click|右键|鼠标|空格键"), "Tutorial still asks for keyboard/mouse: " + entry.Key);
                        seen.Add(entry.Key);
                        report.Add(new JObject { ["locale"] = language, ["key"] = entry.Key, ["touch"] = touch, ["original"] = original, ["displayed"] = displayed });
                    }
                    root.SetActive(false);
                }
                Require(seen.SetEquals(expected), "Not all eight production tutorial labels were exercised: " + string.Join(",", seen));
                foreach (var width in new[] { 1440, 1728 })
                {
                    Screen.SetResolution(width, 1080, false);
                    yield return new WaitForSecondsRealtime(1);
                    if (touch)
                    {
                        yield return Toolbar("Actions");
                        yield return Toolbar("Controls");
                        yield return Toolbar("Actions");
                    }
                    else manager.ToggleControlHintOverlay();
                    yield return new WaitForSecondsRealtime(.3f);
                    Require(manager.controlHintOverlay.activeInHierarchy, "Controls did not open real overlay");
                    var guide = manager.controlHintOverlay.transform.Find("Shortcut/Touch guide");
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, "hints-" + language + "-" + width + ".png"));
                    yield return new WaitForSecondsRealtime(.3f);
                    Require((guide != null) == touch, "Desktop guide was replaced or touch guide is missing");
                    if (touch)
                    {
                        var text = guide.GetComponent<TextMeshProUGUI>(); text.ForceMeshUpdate();
                        Require(!text.isTextOverflowing, "Touch guide overflows at " + width + "/" + language +
                            " preferred=" + text.preferredHeight + " rect=" + text.rectTransform.rect + " lines=" + text.textInfo.lineCount);
                        Require(manager.controlHintOverlay.transform.Find("Shortcut/TransferInv").gameObject.activeSelf == false, "Old shortcut icons remain visible");
                    }
                    if (touch) yield return Toolbar("Back");
                    else manager.ToggleControlHintOverlay();
                    Require(!manager.controlHintOverlay.activeSelf, "Back did not close original overlay");
                }
                File.WriteAllText(Path.Combine(output, "control-hints.json"), report.ToString());
            }
        }
        internal static IEnumerator Game(string output)
        {
            OfflineSaveSmoke.RequireDomain();
            Screen.SetResolution(1440, 1080, false);
            yield return new WaitForSecondsRealtime(2);
            Require(Screen.width == 1440 && Screen.height == 1080, "4:3 preview resolution not applied");
            var toolbarCanvas = UnityEngine.Object.FindObjectOfType<PortTouchCanvas>().GetComponent<Canvas>();
            Require(LetterboxManager.DockCanvas != null && toolbarCanvas.worldCamera == LetterboxManager.DockCanvas.worldCamera,
                "Toolbar was routed behind letterbox bars instead of full-screen dock camera");
            checks.Add("toolbar-on-letterbox-full-viewport-camera");
            Require(PortTouchControl.Controls.Count(c => c.name.StartsWith("Touch ")) == 1 &&
                PortTouchControl.Controls.Any(c => c.name == "Touch Menu"),
                "Toolbar did not start collapsed behind the menu handle");
            checks.Add("toolbar-starts-collapsed");
            var entry = EmporiumEntry.Instance;
            var item = DirectoryMaster.Item("junk") as GameItemElement;
            Require(item != null && GraphUtils.TryAcceptOnce(entry.invElement, item) == 0 && item.parentInventory == entry.invElement,
                "Could not place item fixture (GraphUtils returns untransferred remainder)");
            entry.invWindow.ToFront();
            yield return new WaitForSecondsRealtime(.5f);
            Vector2 source = Center(item.rectTransform);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-before-drag.png"));
            Require(RenderHandler.RaycastElement<GameItemElement>(source) == item, "Fixture center is not hit: " + source);
            var original = JsonUtility.ToJson(new SaveState { saveItems = SaveManager.EncodeNodes(entry.invElement) });
            yield return Frame(C(source, TouchPhase.Began));
            yield return Frame(C(source + new Vector2(40, 0), TouchPhase.Moved));
            yield return Frame(C(source + new Vector2(65, 0), TouchPhase.Moved));
            Require(ItemMouseDragHandler.current.IsDraggingItem, "Production ItemMouseDragHandler did not start");
            int orientation = item.tempShape.orientation;
            yield return Frame(C(source + new Vector2(65, 0), TouchPhase.Stationary));
            Require(!ItemMouseDragHandler.current.CanAdjustTouchAmount &&
                !PortTouchControl.Controls.Any(c => c.name.StartsWith("Touch Count") && c.gameObject.activeInHierarchy),
                "Non-stackable item exposes unusable quantity buttons");
            var rotate = PortTouchControl.Controls.Single(c => c.name == "Touch Rotate CW");
            Vector2 rotatePoint = Center(rotate.transform as RectTransform);
            yield return Frame(C(source + new Vector2(65, 0), TouchPhase.Stationary), C(rotatePoint, TouchPhase.Began, 73));
            Require(!PortInput.Pointer.TwoFinger && ItemMouseDragHandler.current.IsDraggingItem, "Toolbar finger cancelled drag");
            yield return Frame(C(source + new Vector2(65, 0), TouchPhase.Stationary), C(rotatePoint, TouchPhase.Ended, 73));
            yield return Frame(C(source + new Vector2(65, 0), TouchPhase.Stationary));
            Require(item.tempShape.orientation != orientation, "Production rotation binding did not reach held item");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-held-toolbar.png"));
            checks.Add("production-item-drag-and-keybind-rotation");
            bool flipped = item.tempShape.flipped;
            yield return HeldToolbar("Flip", source + new Vector2(65, 0));
            Require(item.tempShape.flipped != flipped, "Flip binding did not reach production held item");
            yield return HeldToolbar("Reset", source + new Vector2(65, 0));
            Require(item.tempShape.orientation == 0 && !item.tempShape.flipped, "Reset did not restore held shape");
            yield return HeldToolbar("Rotate CCW", source + new Vector2(65, 0));
            Require(item.tempShape.orientation != 0, "Counterclockwise binding did not reach held item");
            checks.Add("production-held-flip-reset-counterclockwise");
            // Second raw game finger cancels; it must not call EndDrag/accept target.
            yield return Frame(C(source + new Vector2(65, 0), TouchPhase.Stationary), C(source + new Vector2(120, 0), TouchPhase.Began, 72));
            Require(PortInput.Cancelled && !ItemMouseDragHandler.current.IsDraggingItem, "Dual transition did not cancel item");
            Require(original == JsonUtility.ToJson(new SaveState { saveItems = SaveManager.EncodeNodes(entry.invElement) }), "Cancellation changed production inventory data");
            yield return Frame();
            checks.Add("dual-cancel-restores-item-without-drop");
            source = Center(item.rectTransform);
            yield return Frame(C(source, TouchPhase.Began));
            float deadline = Time.unscaledTime + .45f;
            while (Time.unscaledTime < deadline)
            {
                yield return Frame(C(source, TouchPhase.Stationary));
                Require(!PortInput.GetMouseButtonDown(0) && !PortInput.GetMouseButton(0), "Long press leaked a left edge");
            }
            Require(PortInput.GetMouseButton(1) && !ItemMouseDragHandler.current.IsDraggingItem, "Long press did not become right button");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-long-press.png"));
            yield return Frame(C(source, TouchPhase.Ended));
            TouchInputBridge.ResetState();
            yield return Frame();
            checks.Add("production-long-press-no-left-click");
            source = Center(item.rectTransform);
            var target = source + new Vector2(-96, -96);
            int beforeCount = GraphUtils.FindChildrenType<GameItem>(entry.invElement).Count;
            int beforeUnits = item.unitCount;
            string beforePlacement = JsonUtility.ToJson(new SaveState { saveItems = SaveManager.EncodeNodes(entry.invElement) });
            yield return Frame(C(source, TouchPhase.Began));
            yield return Frame(C(source + new Vector2(-24, -24), TouchPhase.Moved));
            yield return Frame(C(target, TouchPhase.Moved));
            Require(ItemMouseDragHandler.current.IsDraggingItem, "Second drag did not begin");
            for (int i = 0; i < 20; i++) yield return Frame(C(target, TouchPhase.Stationary));
            yield return Frame(C(target, TouchPhase.Ended));
            yield return Frame();
            Require(!ItemMouseDragHandler.current.IsDraggingItem && item.parentInventory == entry.invElement,
                "Drop did not finish in original inventory");
            Require(beforeCount == GraphUtils.FindChildrenType<GameItem>(entry.invElement).Count && beforeUnits == item.unitCount,
                "Drop duplicated or lost item");
            Require(beforePlacement != JsonUtility.ToJson(new SaveState { saveItems = SaveManager.EncodeNodes(entry.invElement) }),
                "Drop did not change item position");
            checks.Add("production-drag-drop-changes-position-without-duplication");
            yield return Toolbar("Actions");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-actions.png"));
            yield return Frame();
            yield return Toolbar("To showcase");
            Require(PortInput.GetKey(KeyBindHelper.Get(KeyBindHelper.QUICK_MOVE_SHOWCASE)), "Quick transfer binding not held");
            source = Center(item.rectTransform);
            yield return Frame(C(source, TouchPhase.Began));
            yield return Frame(C(source, TouchPhase.Ended));
            yield return Frame();
            yield return Frame();
            yield return Frame();
            Require(item.parentInventory == entry.showcaseElement, "Production quick transfer did not reach showcase");
            Require(!PortInput.GetKey(KeyBindHelper.Get(KeyBindHelper.QUICK_MOVE_SHOWCASE)), "Quick-transfer modifier stuck");
            checks.Add("toolbar-quick-transfer-production-binding-and-release");
            // Raw toolbar reservation: a real rect/control under a second finger
            // cannot leak into the game snapshot or turn the first into a dual gesture.
            var canvas = new GameObject("Touch capture test", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var go = new GameObject("Capture", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)go.transform; rect.sizeDelta = new Vector2(100, 100);
            rect.position = new Vector2(Screen.width - 60, Screen.height - 60);
            var control = go.AddComponent<PortTouchControl>();
            int captured = 0; control.Clicked = () => captured++;
            Vector2 controlPoint = Center(rect);
            yield return Frame(C(controlPoint, TouchPhase.Began, 90));
            Require(!PortInput.GetMouseButton(0) && !PortInput.GetMouseButton(1), "Captured touch leaked");
            yield return Frame(C(controlPoint, TouchPhase.Ended, 90));
            Require(captured == 1 && !PortInput.anyKeyDown, "Toolbar click duplicated/leaked");
            yield return Frame(C(controlPoint, TouchPhase.Began, 90));
            TouchInputBridge.ResetState();
            yield return Frame(C(controlPoint, TouchPhase.Ended, 90));
            Require(captured == 1, "Cancelled toolbar touch clicked");
            UnityEngine.Object.Destroy(canvas.gameObject);
            yield return Frame();
            checks.Add("reserved-finger-no-game-click-and-focus-cancel");
            PortInput.HoldKey(KeyCode.LeftControl, true);
            yield return Frame();
            Require(PortInput.GetKey(KeyCode.LeftControl), "Modifier did not latch");
            TouchInputBridge.ResetState();
            yield return Frame();
            Require(!PortInput.GetKey(KeyCode.LeftControl), "Modifier stuck after focus/reset");
            checks.Add("modifier-release-on-reset");
            yield return HoldControls(output);
            yield return OptionsScroll(output);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "touch-after-cancel.png"));
            File.WriteAllText(Path.Combine(output, "touch-production.json"), new JObject {
                ["checks"] = new JArray(checks), ["source"] = "raw contacts injected before production bridge Update",
                ["hardwareTouchVerified"] = false, ["inputModule"] = EventSystem.current.currentInputModule.GetType().FullName
            }.ToString());
            yield return new WaitForSecondsRealtime(.5f);
        }
    }
}
#endif
