#if PORT_OFFLINE_DESKTOP
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using SmartInventoryArrange;
using SmartInventoryArrange.Core;
using UnityEngine;

namespace ProbablyStolen.Port
{
    internal static class OfflineSmartArrangeSmoke
    {
        private static readonly JArray Checks = new JArray();
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new Exception("Smart arrange smoke: " + message);
            Checks.Add(message);
        }
        private static string Pose(GameItem item) => item.modifiedShape.minX + "," + item.modifiedShape.minY + "," +
            item.modifiedShape.orientation + "," + item.modifiedShape.flipped;
        private static string State(GameItem item) => item.identifier + "|" + item.uniqueId + "|" + item.unitCount + "|" + item.state;

        private static Vector2 EmptyCell(GameGridInventory inventory)
        {
            var canvas = inventory.rectTransform.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            for (int y = 0; y < inventory.inventoryShape.height; y++)
                for (int x = 0; x < inventory.inventoryShape.width; x++)
                {
                    var local = new Vector2((x + .5f) * UISettings.current.gridSize, -(y + .5f) * UISettings.current.gridSize);
                    var point = RectTransformUtility.WorldToScreenPoint(camera, inventory.rectTransform.TransformPoint(local));
                    if (RenderHandler.RaycastElement<GameItem>(point) == null &&
                        ReferenceEquals(RenderHandler.RaycastElement<GameGridInventory>(point), inventory)) return point;
                }
            throw new Exception("No visible empty production inventory cell");
        }

        private static IEnumerator OpenMenu(GameGridInventory inventory)
        {
            // Rebuild rows for the current locale instead of reusing the previous labels.
            NativeSmartMenu.Close();
            ItemContextHandler.current.Stop();
            yield return OfflineTouchSmoke.Frame();
            var point = EmptyCell(inventory);
            yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Began));
            float until = Time.realtimeSinceStartup + .55f;
            while (Time.realtimeSinceStartup < until)
                yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Stationary));
            var window = ContextNative.SortWindow(ItemContextHandler.current);
            Require(window.IsVisible(), "Long press opens actual inventory sort menu");
            Require(ReferenceEquals(ContextNative.Inventory(ItemContextHandler.current), inventory), "Context targets actual fixture inventory");
            yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Ended));
            yield return OfflineTouchSmoke.Frame();
        }

        private static IEnumerator Select(RichTextElement button)
        {
            var point = OfflineTouchSmoke.Center(button.rectTransform);
            Require(ReferenceEquals(ItemContextHandler.current.FindRichTextNode(point, ItemContextHandler.current.overlayCanvas), button),
                "Actual sort-menu ray hits requested row");
            yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Began));
            yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Ended));
            yield return OfflineTouchSmoke.Frame();
            yield return OfflineTouchSmoke.Frame();
        }

        private static IEnumerator WaitSolver()
        {
            float deadline = Time.realtimeSinceStartup + 45;
            while (ModEntry.Busy && Time.realtimeSinceStartup < deadline) yield return null;
            Require(!ModEntry.Busy, "Bounded worker completes and releases Busy");
        }

        internal static IEnumerator Run(string output, bool restart)
        {
            string id = StaticPort.Id;
            // Menu() already verified the persisted disabled choice at this process's cold startup.
            Require(StaticPort.Mod != null && StaticPort.Mod.IsEnabled, "Smart Arrange author lifecycle enabled");
            // A real production inventory window, like the game's own DirectoryUtils windows.
            // Keeping it separate means no saved counter item can be moved by this test.
            var window = new PixelWindow(true);
            var column = new GridPixelElement(1, 1, true);
            var inventory = new GameGridInventory(8, 6);
            Require(column.Attach(inventory, 0, 0, 240), "Fixture inventory attaches through production grid");
            Require(window.Attach(column), "Fixture window attaches through production window");
            window.Show(new Vector2(Screen.width * .5f, Screen.height * .5f));
            yield return new WaitForSecondsRealtime(.3f);
            var items = new List<GameItem>();
            for (int i = 0; i < 4; i++)
            {
                var item = DirectoryMaster.Create<GameItem>(i == 3 ? "plasma_fuel" : "food_stamp");
                if (i == 3) PlasmaHelper.InitPlasmaItem(item);
                Require(GraphUtils.TryAcceptAll(inventory, item) == 0, "Fixture placed by real inventory rules " + i);
                items.Add(item);
            }
            Require(InventorySortHelper.MaySort(inventory), "Production reports populated fixture inventory sortable");
            Require(InventorySortHelper.Sort(inventory, true, true), "Native sort creates legal end-packed starting layout");
            var before = items.ToDictionary(i => i, Pose);
            var states = items.ToDictionary(i => i, State);
            yield return OpenMenu(inventory);
            Require(NativeSmartMenu.Grid != null && NativeSmartMenu.Grid.gridHeight == 7, "Two author rows extend native five-row menu");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "smart-arrange-menu-zh.png"));
            yield return new WaitForEndOfFrame();
            yield return Select(NativeSmartMenu.Button);
            yield return WaitSolver();
            Require(!ContextNative.SortWindow(ItemContextHandler.current).IsVisible(), "Production selection closes menu");
            Require(items.Any(i => before[i] != Pose(i)), "Touch-selected solver actually changes fixture layout");
            Verify(inventory, items, states);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "smart-arrange-result.png"));
            yield return new WaitForEndOfFrame();

            ItemPinHelper.SetPinned(items[0], true);
            string pinned = Pose(items[0]);
            states = items.ToDictionary(i => i, State);
            yield return OpenMenu(inventory);
            yield return Select(NativeSmartMenu.PreserveButton);
            yield return WaitSolver();
            Require(Pose(items[0]) == pinned && ItemPinHelper.IsPinned(items[0]), "Preserve mode keeps pinned instance pose and tag");
            Verify(inventory, items, states);
            foreach (int locale in new[] { 1, 0 })
            {
                UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale =
                    UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.GetLocale(locale == 1 ? "zh" : "en");
                yield return new WaitForSecondsRealtime(.5f);
                yield return OpenMenu(inventory);
                CheckLabels(locale == 1);
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "smart-arrange-menu-" + (locale == 1 ? "zh" : "en") + ".png"));
                yield return new WaitForEndOfFrame();
                ItemContextHandler.current.Stop();
                yield return OfflineTouchSmoke.Frame();
            }
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale =
                UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.GetLocale("zh");
            yield return new WaitForSecondsRealtime(.5f);

            // Start through the real touch entry, then toggle before the worker can publish.
            yield return OpenMenu(inventory);
            var point = OfflineTouchSmoke.Center(NativeSmartMenu.Button.rectTransform);
            yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Began));
            yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Ended));
            // Left-button release occurs next frame. Observe before yielding to the game again.
            yield return OfflineTouchSmoke.Frame();
            Require(ModEntry.Busy, "Actual production solver pending at cancellation boundary");
            var pendingPose = items.ToDictionary(i => i, Pose);
            long epoch = StaticPort.Epoch;
            ModLoader.SetModEnabled(id, false);
            var native = ContextNative.SortWindow(ItemContextHandler.current).childElement as GridPixelElement;
            Require(native != null && native.gridHeight == 5 && NativeSmartMenu.Button == null, "Disable restores native five rows and releases extension");
            ModLoader.SetModEnabled(id, true);
            Require(StaticPort.Epoch > epoch && NativeSmartMenu.Grid == null, "Re-enable starts clean without touching a hidden window");
            yield return WaitSolver();
            Require(items.All(i => pendingPose[i] == Pose(i)), "Old worker cannot commit after disable/re-enable");
            Verify(inventory, items, states);
            yield return OpenMenu(inventory);
            Require(NativeSmartMenu.Grid != null && NativeSmartMenu.Grid.gridHeight == 7, "Next real context open attaches one extension");

            foreach (var item in items) { inventory.Expel(item); ((GameItemElement)item).Destroy(); }
            ItemContextHandler.current.Stop();
            Require(inventory.childItems.Count == 0, "Unsaved fixture window is empty after removal");
            window.Hide();
            // Match the two-process ItemDetails lifecycle check: off first, on after restart.
            ModLoader.SetModEnabled(id, restart);
            File.WriteAllText(Path.Combine(output, "smart-arrange-production.json"), new JObject {
                ["restart"] = restart, ["checks"] = Checks, ["savedEnabled"] = StaticPort.Enabled }.ToString());
        }

        private static void Verify(GameGridInventory inventory, List<GameItem> items, Dictionary<GameItem, string> states)
        {
            Require(inventory.childItems.Count == items.Count && items.All(i => inventory.childItems.Any(c => ReferenceEquals(c, i)) &&
                ReferenceEquals(i.parentInventory, inventory)), "Same instances and membership conserved");
            Require(items.All(i => State(i) == states[i]), "Quantities, IDs, item state and tags unchanged");
            var captured = InventoryTransaction.Capture(inventory, true);
            Require(Native34Solver.ValidateLayout(captured.Problem, captured.OriginalPlacements), "Result passes complete native-mask layout validation");
        }

        // Real TMP metrics: a label wider than its row mask would be clipped in the shipped UI.
        private static void CheckLabels(bool chinese)
        {
            string[] expected = chinese
                ? new[] { "智能排列", "智能排列（不动固定物品）" }
                : new[] { "Smart Arrange", "Smart Arrange (Keep Fixed Items)" };
            var buttons = new[] { NativeSmartMenu.Button, NativeSmartMenu.PreserveButton };
            for (int i = 0; i < 2; i++)
            {
                var text = buttons[i].GetText().text;
                Require(text.text == expected[i], "Menu label is real " + (chinese ? "Chinese" : "English") + " text " + i);
                Require(text.preferredWidth <= buttons[i].widthPixels - 4.9f,
                    "Label fits its row without clipping: " + expected[i] + " preferred=" + text.preferredWidth +
                    " row=" + buttons[i].widthPixels);
            }
        }
    }
}
#endif
