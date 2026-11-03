#if PORT_OFFLINE_DESKTOP
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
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
        {
            var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            return RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                rect.TransformPoint(rect.rect.center));
        }
        internal static Button ButtonForMethod(string method)
        {
            foreach (var button in UnityEngine.Object.FindObjectsOfType<Button>())
                for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                    if (button.onClick.GetPersistentMethodName(i) == method) return button;
            throw new Exception("No active production button for " + method);
        }
        internal static IEnumerator Tap(Button button)
        {
            Require(button != null && button.IsActive() && button.IsInteractable(), "Button not interactable");
            int clicks = 0;
            string name = button.name;
            UnityEngine.Events.UnityAction count = () => clicks++;
            button.onClick.AddListener(count);
            Vector2 point = Center(button.transform as RectTransform);
            yield return Frame(C(point, TouchPhase.Began));
            Require(!PortInput.GetMouseButtonDown(0), "Pending touch leaked Down");
            yield return Frame(C(point, TouchPhase.Ended));
            Require(PortInput.GetMouseButtonDown(0) && !PortInput.GetMouseButtonUp(0), "Tap Down not separated");
            yield return Frame();
            Require(clicks == 1, name + " expected one UGUI click, got " + clicks + " at " + point);
            if (button != null) button.onClick.RemoveListener(count);
            checks.Add("production-UGUI-tap:" + name);
            yield return Frame();
        }
        private static IEnumerator Toolbar(string name)
        {
            var control = PortTouchControl.Controls.Single(c => c.name == "Touch " + name);
            var point = Center(control.transform as RectTransform);
            yield return Frame(C(point, TouchPhase.Began, 80));
            Require(!PortInput.GetMouseButtonDown(0), "Toolbar press leaked to game");
            yield return Frame(C(point, TouchPhase.Ended, 80));
            yield return Frame();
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
            Require(renderer != null, "World control has no renderer: " + target.name);
            var hits = new List<RaycastResult>();
            foreach (var camera in Camera.allCameras)
            {
                Vector2 point = camera.WorldToScreenPoint(renderer.bounds.center);
                hits.Clear();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                if (hits.Count > 0 && hits[0].gameObject.GetComponentInParent(target.GetType()) == target) return point;
            }
            throw new Exception("No unobstructed production raycast for " + target.name);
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
