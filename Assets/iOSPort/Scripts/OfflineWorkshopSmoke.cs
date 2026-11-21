#if PORT_OFFLINE_DESKTOP
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyStolen.Port
{
    // Opt-in tests in the real isolated player. Fixtures never enter a saved inventory.
    internal static class OfflineWorkshopSmoke
    {
        private static readonly JArray Checks = new JArray();
        private static void Require(bool value, string message)
        {
            if (!value) throw new Exception("Offline workshop: " + message);
            Checks.Add(message);
        }

        private static IEnumerator Ready()
        {
            float deadline = Time.realtimeSinceStartup + 35;
            while (!ItemDetails.StaticPort.HooksReady && Time.realtimeSinceStartup < deadline) yield return null;
            Require(ItemDetails.StaticPort.HooksReady, "Static lifecycle ready with no activation error");
        }

        internal static IEnumerator Menu(string output, bool restart)
        {
            Screen.SetResolution(1440, 1080, false);
            yield return new WaitForSecondsRealtime(2);
            var menu = MainMenuUIController.Instance;
            if (menu.welcomePanel.activeSelf) menu.CloseWelcomePanel();
            var mod = ItemDetails.StaticPort.Mod;
            Require(mod != null && ModLoader.Mods.Count == 7 && ModLoader.Mods.All(m => m.LoadError == null),
                "Seven real bundled mods registered, no external assemblies");
            var config = ModConfig.Find(ItemDetails.StaticPort.Id);
            Require(config != null && config.Entries.Count == 23, "All 23 original settings registered");
            if (restart)
            {
                Require(!mod.IsEnabled && !ItemDetails.StaticPort.HooksReady &&
                    !ModLoader.EnabledMods.Contains(ItemDetails.StaticPort.Id), "Disabled choice survives cold startup");
                Require(!(bool)config.Get("show_authenticity").BoxedValue, "Feature choice survives cold startup");
                Require(!SmartInventoryArrange.StaticPort.Enabled && !ModLoader.EnabledMods.Contains(SmartInventoryArrange.StaticPort.Id),
                    "Smart Arrange disabled choice survives cold startup");
            }
            else Require(mod.IsEnabled, "First-install default is enabled");

            foreach (int language in new[] { 1, 0 })
            {
                menu.OnLocaleChanged(language);
                yield return new WaitForSecondsRealtime(2);
                // Allow one frame after the locale wait before resolving the current button rect.
                yield return null;
                yield return OfflineTouchSmoke.Tap(OfflineTouchSmoke.ButtonForMethod("OpenModPanel"));
                yield return new WaitForSecondsRealtime(1);
                var handle = OfflineModMenu.Handle;
                string label = handle.Get("item_details_settings").text.text;
                Require(label == (language == 1 ? "功能设置" : "Feature settings"), "Menu language " + language);
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-menu-" + language + ".png"));
                yield return null;
                if (language == 1)
                {
                    var toggle = handle.Get("item_details_enabled").toggle;
                    bool previous = toggle.isOn;
                    yield return TapToggle(toggle);
                    Require(mod.IsEnabled != previous, "Main toggle changes actual lifecycle");
                    yield return TapToggle(toggle);
                    Require(mod.IsEnabled == previous, "Main toggle restores actual lifecycle");
                }
                yield return OfflineTouchSmoke.Tap(handle.Get("item_details_settings").button);
                yield return new WaitForSecondsRealtime(1);
                var window = CustomUIManager.Instance.GetWindow("mod_config:item_details");
                Require(window != null && window.IsVisible, "Full production configuration window opens");
                var rows = new JArray();
                foreach (var entry in config.Entries)
                {
                    Require(window.Get(entry.Key) != null, "Production widget: " + entry.Key);
                    rows.Add(new JObject { ["key"] = entry.Key, ["label"] = entry.Label(), ["section"] = entry.Section });
                }
                Require(config.Sections.Count() == 4, "Four original settings sections localized without duplicate groups");
                File.WriteAllText(Path.Combine(output, "workshop-settings-" + language + ".json"), rows.ToString());
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-settings-" + language + ".png"));
                yield return new WaitForSecondsRealtime(.3f);
                var history = window.Get("show_customer_history").toggle;
                bool wasHistory = (bool)config.Get("show_customer_history").BoxedValue;
                yield return TapToggle(history);
                yield return OfflineTouchSmoke.Tap(window.Get("apply").button);
                Require((bool)config.Get("show_customer_history").BoxedValue != wasHistory,
                    "Production Apply reads touch-edited author widget");
                var stored = JObject.Parse(File.ReadAllText(config.FilePath));
                Require((string)stored["entries"].Single(e => (string)e["key"] == "show_customer_history")["value"] == ConfigEntry.Format(!wasHistory),
                    "Production Apply persists the edited author setting");
                yield return TapToggle(history);
                yield return OfflineTouchSmoke.Tap(window.Get("apply").button);
                Require((bool)config.Get("show_customer_history").BoxedValue == wasHistory, "Production Apply restores original setting");
                yield return ScrollSettings(window, config, output);
                yield return OfflineTouchSmoke.Tap(window.frame.closeButton);
                yield return OfflineTouchSmoke.Tap(OfflineTouchSmoke.ButtonForMethod("CloseModPanel"));
            }
            // Restore the loaded save's language before comparing its original settings.
            menu.OnLocaleChanged(1);
            yield return new WaitForSecondsRealtime(2);
            if (!mod.IsEnabled) ModLoader.SetModEnabled(ItemDetails.StaticPort.Id, true);
            if (!SmartInventoryArrange.StaticPort.Enabled) ModLoader.SetModEnabled(SmartInventoryArrange.StaticPort.Id, true);
            yield return Ready();
            yield return OfflineBundledModsSmoke.Menu(output, restart);
        }

        private static IEnumerator TapToggle(Toggle toggle)
        {
            Require(toggle != null && toggle.IsActive() && toggle.IsInteractable(), "Toggle is usable");
            Vector2 point = OfflineTouchSmoke.Center(toggle.transform as RectTransform);
            yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Began));
            yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Ended));
            yield return OfflineTouchSmoke.Frame();
            yield return OfflineTouchSmoke.Frame();
        }

        // The 23 author settings are taller than one screen. Scroll to the last row with
        // real touch drags, then edit that row through the same production widgets.
        private static IEnumerator ScrollSettings(CustomUIWindow window, ModConfig config, string output)
        {
            var scroll = window.root.GetComponentsInChildren<ScrollRect>(true)
                .FirstOrDefault(s => s.vertical && s.content != null);
            Require(scroll != null, "Production settings window exposes a vertical scroll view");
            var viewport = scroll.viewport != null ? scroll.viewport : scroll.transform as RectTransform;
            Require(viewport != null, "Scroll view has a usable viewport");
            Require(scroll.content.rect.height > viewport.rect.height + 1f,
                "Author settings exceed the viewport; content=" + scroll.content.rect.height + " viewport=" + viewport.rect.height);
            Require(scroll.verticalNormalizedPosition > .95f, "Settings start scrolled to the top");
            float originY = scroll.content.anchoredPosition.y;
            Vector2 center = OfflineTouchSmoke.Center(viewport);
            Vector2 origin = new Vector2(center.x - viewport.rect.width * .3f, center.y + viewport.rect.height * .2f);
            for (int attempt = 0; attempt < 8 && scroll.verticalNormalizedPosition > .02f; attempt++)
            {
                float step = viewport.rect.height * .1f;
                yield return OfflineTouchSmoke.Frame(new PortContact(72, origin, TouchPhase.Began));
                for (int i = 1; i <= 8; i++)
                    yield return OfflineTouchSmoke.Frame(new PortContact(72, origin + new Vector2(0, step * i), TouchPhase.Moved));
                yield return OfflineTouchSmoke.Frame(new PortContact(72, origin + new Vector2(0, step * 8), TouchPhase.Stationary));
                yield return OfflineTouchSmoke.Frame(new PortContact(72, origin + new Vector2(0, step * 8), TouchPhase.Ended));
                yield return OfflineTouchSmoke.Frame();
                yield return new WaitForSecondsRealtime(.25f);
            }
            Require(scroll.content.anchoredPosition.y > originY + 10f,
                "Touch drag scrolls the author settings (" + originY + " -> " + scroll.content.anchoredPosition.y + ")");
            Require(scroll.verticalNormalizedPosition <= .05f,
                "Repeated touch drags reach the end of the settings list; position=" + scroll.verticalNormalizedPosition);
            var last = config.Entries[config.Entries.Count - 1];
            Require(last.ValueType == typeof(bool), "Last author setting is a toggle: " + last.Key);
            var widget = window.Get(last.Key);
            Require(widget != null && widget.toggle != null, "Last author toggle exists: " + last.Key);
            Vector2 togglePoint = OfflineTouchSmoke.Center(widget.Rect);
            var canvas = widget.Rect.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Require(RectTransformUtility.RectangleContainsScreenPoint(viewport, togglePoint, camera),
                "Last author toggle scrolled into the viewport: " + last.Key + " at " + togglePoint);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-settings-bottom.png"));
            yield return new WaitForEndOfFrame();
            bool previous = (bool)config.Get(last.Key).BoxedValue;
            yield return TapToggle(widget.toggle);
            yield return OfflineTouchSmoke.Tap(window.Get("apply").button);
            Require((bool)config.Get(last.Key).BoxedValue != previous,
                "Touch-edited last author setting applies: " + last.Key);
            var stored = JObject.Parse(File.ReadAllText(config.FilePath));
            Require((string)stored["entries"].Single(e => (string)e["key"] == last.Key)["value"] == ConfigEntry.Format(!previous),
                "Last author setting persists to the author config file: " + last.Key);
            yield return TapToggle(widget.toggle);
            yield return OfflineTouchSmoke.Tap(window.Get("apply").button);
            Require((bool)config.Get(last.Key).BoxedValue == previous, "Last author setting restored: " + last.Key);
            // Return the view to the top so the screenshots and later checks stay comparable.
            scroll.verticalNormalizedPosition = 1f;
            yield return null;
        }

        private static PixelWindow ContextMenuWindow()
            => typeof(ItemContextHandler)
                .GetField("contextWindow", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(ItemContextHandler.current) as PixelWindow;

        // A packed store is a real game state, so a placement failure must say which
        // container refused the fixture instead of only "the fixture was not stored".
        private static string DescribePlacement(params GameItem[] fixtures)
        {
            var entry = EmporiumEntry.Instance;
            string[] names = { "back", "front", "main", "showcase", "docs" };
            GraphNodeStorage[] nodes =
            {
                entry.backInvinvElement, entry.frontInvinvElement, entry.invElement,
                entry.showcaseElement, entry.docInvElement
            };
            var parts = new System.Collections.Generic.List<string>();
            for (int i = 0; i < nodes.Length; i++)
            {
                var node = nodes[i];
                var grid = node as GameGridInventory;
                parts.Add(names[i] + "[" + (grid == null ? "slot" : grid.inventoryShape.width + "x" + grid.inventoryShape.height) +
                    " items=" + (node == null ? -1 : GraphUtils.FindAllChildrenType<GameItem>(node).Count) + "]");
            }
            foreach (var fixture in fixtures)
            {
                if (fixture == null)
                {
                    parts.Add("null->none");
                    continue;
                }
                var owner = fixture.parentInventory == null
                    ? null
                    : GraphUtils.FindParentType<GameItem>(fixture.parentInventory);
                parts.Add(fixture.identifier + "->" + (fixture.parentInventory == null
                    ? "none"
                    : owner != null ? owner.identifier : fixture.parentInventory.GetType().Name));
            }
            return string.Join(" ", parts);
        }

        // The author scan row is the only Item Details feature that rebuilds a native grid
        // (Rev16 native 1x8 -> 1x9 with the scan row), so it needs its own production-path touch regression.
        private static int MenuHeightPixels(PixelWindow window)
            => window?.childElement is GridPixelElement grid ? grid.heightPixels : -1;

        private static GameObject ScanRow(PixelWindow window)
            => window == null
                ? null
                : window.handler.GetComponentsInChildren<Transform>(true)
                    .Select(t => t.gameObject)
                    .FirstOrDefault(g => g.name == "nodeButtonItemDetailsScan");

        private static IEnumerator LongPress(Vector2 point, int finger)
        {
            yield return OfflineTouchSmoke.Frame(new PortContact(finger, point, TouchPhase.Began));
            float until = Time.realtimeSinceStartup + .6f;
            while (Time.realtimeSinceStartup < until)
                yield return OfflineTouchSmoke.Frame(new PortContact(finger, point, TouchPhase.Stationary));
            Require(PortInput.GetMouseButton(1), "Long press produced the right-button menu trigger");
            yield return OfflineTouchSmoke.Frame(new PortContact(finger, point, TouchPhase.Ended));
            yield return OfflineTouchSmoke.Frame();
            yield return OfflineTouchSmoke.Frame();
        }

        private static IEnumerator ScanMenu(string output, bool restart)
        {
            var config = ModConfig.Find(ItemDetails.StaticPort.Id);
            Require(PlayerStore.Instance != null, "Scan row requires the production store");
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale =
                UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.GetLocale("zh");
            yield return new WaitForSecondsRealtime(1);
            ItemContextHandler.current.Stop();
            yield return OfflineTouchSmoke.Frame();
            // DirectoryMaster.Item is the production factory: it stamps IS_OWNED_TAG and a unique id,
            // which Create<GameItem> skips. A raw Create item is never accepted by the store grids.
            var scanner = (GameItemElement)DirectoryMaster.Item("chem_scanner");
            var tablet = (GameItemElement)DirectoryMaster.Item("water_tablet");
            Require(tablet.IsTag("CHEM_ITEM_TAG"), "Vanilla water tablet carries the chem tag");
            int ownedBefore = EmporiumEntry.Instance.GetAllOwnedItems().Count;
            // The store floor is packed on a loaded business day; use the game's own
            // "put it wherever it fits" helper instead of assuming one container has room.
            GraphUtils.EmporiumTryAdd(scanner);
            bool scannerStored = scanner.parentInventory != null;
            Require(scannerStored && GeneralHelper.IsItemOwned(scanner),
                "Scanner fixture stored through the production emporium placement rules; " + DescribePlacement(scanner, tablet));
            Require(GraphUtils.TryAcceptAll(EmporiumEntry.Instance.frontInvinvElement, tablet) == 0,
                "Chem fixture placed through production inventory rules; " + DescribePlacement(scanner, tablet));
            config.Get("context_menu_scan").ApplyBoxed(true);
            config.Get("double_click_scan").ApplyBoxed(false);
            ItemDetails.ScannerInventory.Stop();
            yield return new WaitForSecondsRealtime(.3f);
            Vector2 point = OfflineTouchSmoke.Center(tablet.rotator.rectTransform);
            Require(RenderHandler.RaycastElement<GameItem>(point) == tablet, "Chem fixture is actually hit at " + point);
            yield return LongPress(point, 74);
            var window = ContextMenuWindow();
            Require(window != null && window.IsVisible(), "Long press opens the native item context menu");
            var grid = window.childElement as GridPixelElement;
            Require(grid != null && grid.gridHeight == 9,
                "Author scan row extends the native 1x8 menu to 1x9; grid=" + (grid == null ? "null" : grid.gridWidth + "x" + grid.gridHeight));
            var row = ScanRow(window);
            Require(row != null && row.activeInHierarchy, "Scan row is shown while the matching device is owned");
            Vector2 rowPoint = OfflineTouchSmoke.Center((RectTransform)row.transform);
            var label = ItemContextHandler.current.FindRichTextNode(rowPoint, ItemContextHandler.current.overlayCanvas);
            Require(label != null && label.GetText().text.text == "扫描",
                "Scan row renders the Chinese author label: " + (label == null ? "no node" : label.GetText().text.text));
            // The context menu is a RenderHandler pixel grid, not a sized RectTransform:
            // handler.rect is (0,0), while heightPixels is the real menu height.
            int heightShown = MenuHeightPixels(window);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-scan-menu-" + (restart ? "restart" : "first") + ".png"));
            yield return new WaitForEndOfFrame();
            yield return OfflineTouchSmoke.Frame(new PortContact(75, rowPoint, TouchPhase.Began));
            yield return OfflineTouchSmoke.Frame(new PortContact(75, rowPoint, TouchPhase.Ended));
            yield return OfflineTouchSmoke.Frame();
            yield return new WaitForSecondsRealtime(.4f);
            var ui = ChemScannerUIManager.Instance;
            Require(ui != null && ui.panel.activeSelf && ReferenceEquals(ui.currentScannedItem, tablet),
                "Touching Scan opens the production chem scanner for the tapped item");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-scan-result-" + (restart ? "restart" : "first") + ".png"));
            yield return new WaitForEndOfFrame();
            ui.Close();
            yield return new WaitForSecondsRealtime(.2f);
            // Each author option is independent: the row must disappear without touching the rest.
            config.Get("context_menu_scan").ApplyBoxed(false);
            ItemDetails.ScannerInventory.Stop();
            ItemContextHandler.current.Stop();
            yield return new WaitForSecondsRealtime(.3f);
            yield return LongPress(point, 76);
            window = ContextMenuWindow();
            Require(window != null && window.IsVisible(), "Menu still opens with the scan option off");
            row = ScanRow(window);
            Require(row == null || !row.activeInHierarchy, "Turning the option off hides the scan row");
            int heightHidden = MenuHeightPixels(window);
            Require(heightShown > 0 && heightHidden > 0 && heightHidden < heightShown,
                "Hidden scan row costs no menu height: shown=" + heightShown + " hidden=" + heightHidden);
            ItemContextHandler.current.Stop();
            config.Get("context_menu_scan").ApplyBoxed(true);
            ItemDetails.ScannerInventory.Stop();
            yield return new WaitForSecondsRealtime(.3f);
            yield return LongPress(point, 77);
            window = ContextMenuWindow();
            row = ScanRow(window);
            Require(row != null && row.activeInHierarchy, "Re-enabling the option restores the scan row");
            ItemContextHandler.current.Stop();
            yield return new WaitForSecondsRealtime(.2f);
            // Double-click scan is a separate switch that shares the same scanner lookup.
            config.Get("double_click_scan").ApplyBoxed(true);
            ItemDetails.ScannerInventory.Stop();
            yield return new WaitForSecondsRealtime(.4f);
            yield return OfflineTouchSmoke.Frame(new PortContact(78, point, TouchPhase.Began));
            yield return OfflineTouchSmoke.Frame(new PortContact(78, point, TouchPhase.Ended));
            yield return OfflineTouchSmoke.Frame(new PortContact(78, point, TouchPhase.Began));
            yield return OfflineTouchSmoke.Frame(new PortContact(78, point, TouchPhase.Ended));
            yield return OfflineTouchSmoke.Frame();
            yield return new WaitForSecondsRealtime(.4f);
            Require(ui.panel.activeSelf && ReferenceEquals(ui.currentScannedItem, tablet),
                "Touch double-tap opens the scanner when double-click scan is enabled");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-double-tap-scan-" + (restart ? "restart" : "first") + ".png"));
            yield return new WaitForEndOfFrame();
            ui.Close();
            config.Get("double_click_scan").ApplyBoxed(false);
            yield return new WaitForSecondsRealtime(.2f);
            if (scanner.parentInventory != null) scanner.parentInventory.Expel(scanner);
            if (tablet.parentInventory != null) tablet.parentInventory.Expel(tablet);
            scanner.Destroy();
            tablet.Destroy();
            ItemContextHandler.current.Stop();
            yield return new WaitForSecondsRealtime(.2f);
            Require(EmporiumEntry.Instance.GetAllOwnedItems().Count == ownedBefore,
                "Scan fixtures leave no item behind in the production inventories");
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale =
                UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.GetLocale("en");
            yield return new WaitForSecondsRealtime(1);
        }

        // The scratch ticket is the only vanilla feature that is driven by a sustained
        // touch drag: every move paints the brush shader into a 56x56 mask RenderTexture
        // and the game reveals the symbol once 75% of the centre 32x32 is scratched.
        private static IEnumerator ScratcherTicket(string output, bool restart)
        {
            var ui = ScratcherUIManager.Instance;
            Require(ui != null && ui.scratchInputs != null && ui.scratchInputs.Count == 3,
                "Vanilla scratcher UI exposes three scratch slots");
            int ownedBefore = EmporiumEntry.Instance.GetAllOwnedItems().Count;
            var card = (GameItemElement)DirectoryMaster.Item("scratcher");
            Require(card.IsTag("SCRATCHER_TAG") && !ScratcherHelper.IsAnySymbolScratched(card),
                "Fresh ticket starts unscratched");
            Require(GraphUtils.TryAcceptAll(EmporiumEntry.Instance.frontInvinvElement, card) == 0,
                "Ticket placed on the front counter; " + DescribePlacement(card));
            yield return OfflineTouchSmoke.Frame();
            // The production activation callback is what the context-menu "激活" row runs;
            // it falls through to OpenUI because a fresh ticket cannot be redeemed yet.
            card.onActivateSlotItemFunc(card, card.parentInventory,
                card.parentInventory.GetIncompleteItemInventorySlot(card));
            yield return new WaitForSecondsRealtime(.5f);
            Require(ui.ui.activeSelf && ReferenceEquals(ui.currentActiveScratcherItem, card),
                "Production activation opens the scratch UI for that ticket");
            var slot = ui.scratchInputs[0];
            var rect = (RectTransform)slot.transform;
            Vector2 center = OfflineTouchSmoke.Center(rect);
            // The item tooltip from the double-tap fixture still sits above the modal and
            // would hide the covered ticket in the screenshot: move the pointer off the item
            // (a tap on empty wall, outside the ticket) before capturing the "not yet scratched"
            // state. The scratch modal swallows it; no store action runs.
            Vector2 away = new Vector2(Screen.width * .88f, Screen.height * .12f);
            yield return OfflineTouchSmoke.Frame(new PortContact(80, away, TouchPhase.Began));
            yield return OfflineTouchSmoke.Frame(new PortContact(80, away, TouchPhase.Ended));
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-scratch-before-" + (restart ? "restart" : "first") + ".png"));
            yield return new WaitForEndOfFrame();
            // Only the centre 32x32 of the mask is counted, so paint exactly that box:
            // nine rows, spaced four mask pixels apart, twelve steps per row.
            float halfW = rect.rect.width * 16f / 56f;
            float halfH = rect.rect.height * 16f / 56f;
            const int rows = 9;
            int passes = 0;
            yield return OfflineTouchSmoke.Frame(new PortContact(81, center + new Vector2(-halfW, halfH), TouchPhase.Began));
            while (card.GetTagReadonly("SCRATCHER_STATE1").GetInt() != 1 && passes < 4)
            {
                for (int row = 0; row < rows; row++)
                {
                    float y = halfH - 2f * halfH * row / (rows - 1);
                    for (int i = 0; i <= 12; i++)
                    {
                        float x = -halfW + 2f * halfW * i / 12f;
                        yield return OfflineTouchSmoke.Frame(new PortContact(81, center + new Vector2(x, y), TouchPhase.Moved));
                    }
                }
                passes++;
            }
            yield return OfflineTouchSmoke.Frame(new PortContact(81, center, TouchPhase.Ended));
            yield return new WaitForSecondsRealtime(.3f);
            Require(card.GetTagReadonly("SCRATCHER_STATE1").GetInt() == 1,
                "Real touch drag scratches the first symbol through the brush mask; sweeps=" + passes);
            Require(card.GetTagReadonly("SCRATCHER_STATE2").GetInt() == 0 && card.GetTagReadonly("SCRATCHER_STATE3").GetInt() == 0,
                "Scratching one slot leaves the other two covered");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-scratch-after-" + (restart ? "restart" : "first") + ".png"));
            yield return new WaitForEndOfFrame();
            ui.CloseUI();
            yield return new WaitForSecondsRealtime(.3f);
            Require(!ui.ui.activeSelf, "Scratch UI closes back to the store");
            if (card.parentInventory != null) card.parentInventory.Expel(card);
            card.Destroy();
            yield return new WaitForSecondsRealtime(.3f);
            Require(EmporiumEntry.Instance.GetAllOwnedItems().Count == ownedBefore,
                "Scratch fixture leaves no item behind in the production inventories");
        }

        internal static IEnumerator Game(string output, bool restart)
        {
            yield return Ready();
            var config = ModConfig.Find(ItemDetails.StaticPort.Id);
            yield return OfflineTouchSmoke.Toolbar("Back"); // Existing isolated day-two report.
            // End-of-day load hides the front counter. Present the unsaved fixture
            // through its normal window API before testing real pointer hit/hover.
            EmporiumEntry.Instance.ShowFrontWindow();
            yield return OfflineBundledModsSmoke.Game(output);
            yield return OfflineSmartArrangeSmoke.Run(output, restart);
            var stamp = (GameItemElement)DirectoryMaster.Create<GameItem>("food_stamp");
            stamp.AddItemFeature(ItemFeatureList.StampFakeAuthenticity());
            InsStampHelper.SetGenuine(stamp, 160);
            stamp.EnableTag(InsStampHelper.STAMP_CHIP_ISSUE);
            var fuel = (GameItemElement)DirectoryMaster.Create<GameItem>("plasma_fuel");
            PlasmaHelper.InitPlasmaItem(fuel); // Same complete initialization used by actual plasma appraisal encounters.
            Require(GraphUtils.TryAcceptAll(EmporiumEntry.Instance.frontInvinvElement, stamp) == 0,
                "Unsaved tooltip fixture placed through production inventory rules");
            var data = new JArray();
            foreach (string code in new[] { "zh", "en" })
            {
                UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale =
                    UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.Locales.Single(l => l.Identifier.Code == code);
                yield return new WaitForSecondsRealtime(1);
                config.Get("show_authenticity").ApplyBoxed(true);
                string on = stamp.GetTooltip().nakedText;
                // Hidden-truth is a separate author option; match the authenticity conclusion, not any mention of a fake condition.
                string token = code == "zh" ? "× 赝品（" : "× Counterfeit (";
                Require(on.Contains(token), "Real GetTooltip contains author authenticity in " + code);
                config.Get("show_authenticity").ApplyBoxed(false);
                string featureOff = stamp.GetTooltip().nakedText;
                Require(!featureOff.Contains(token), "Feature switch removes author authenticity in " + code);
                config.Get("show_authenticity").ApplyBoxed(true);
                var valuation = fuel.GetTooltip();
                File.WriteAllText(Path.Combine(output, "workshop-valuation-" + code + ".txt"), valuation.nakedText);
                Require(valuation.nakedText.Contains(code == "zh" ? "总价：" : "Total:"), "Real appraisal value rendering in " + code);
                // Use the actual transformed shape, including orientation, as in the drag smoke test.
                Vector2 point = OfflineTouchSmoke.Center(stamp.rotator.rectTransform);
                yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Began));
                var hit = RenderHandler.RaycastElement<TooltipListener>(point);
                if (!ReferenceEquals(hit, stamp))
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-hover-failure.png"));
                    var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                    UnityEngine.EventSystems.EventSystem.current.RaycastAll(
                        new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = point }, hits);
                    File.WriteAllText(Path.Combine(output, "workshop-hover-failure.txt"),
                        "frontVisible=" + EmporiumEntry.Instance.frontInvWindow.IsVisible() + "\n" +
                        string.Join("\n", hits.Select(h => h.gameObject.name + " / " + h.gameObject.transform.parent?.name)));
                    yield return new WaitForEndOfFrame();
                }
                Require(ReferenceEquals(hit, stamp), "Real hover ray hits stamp fixture at " + point + "; hit=" + hit);
                var tip = (PixelWindow)typeof(OverlayHandler).GetField("tooltipWindow", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .GetValue(OverlayHandler.current);
                Require(tip.handler.gameObject.activeInHierarchy, "Production hover displays actual tooltip window in " + code);
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-tooltip-" + code + ".png"));
                yield return new WaitForEndOfFrame();
                yield return OfflineTouchSmoke.Frame(new PortContact(71, point, TouchPhase.Canceled));
                OverlayHandler.current.HideTooltip();
                ModLoader.SetModEnabled(ItemDetails.StaticPort.Id, false);
                string off = stamp.GetTooltip().nakedText;
                Require(!off.Contains(token) && !ItemDetails.StaticPort.HooksReady, "Disabled mod restores vanilla tooltip in " + code);
                ModLoader.SetModEnabled(ItemDetails.StaticPort.Id, true);
                yield return Ready();
                Require(stamp.GetTooltip().nakedText.Contains(token), "Re-enable reattaches real tooltip once in " + code);
                data.Add(new JObject { ["locale"] = code, ["enabled"] = on, ["featureDisabled"] = featureOff,
                    ["modDisabled"] = off, ["valuation"] = valuation.nakedText });
            }
            // Exercise the actual production inspection method, including statically wired result prefill.
            config.Get("double_click_inspect").ApplyBoxed(true);
            yield return new WaitForSecondsRealtime(.3f);
            Vector2 tapPoint = OfflineTouchSmoke.Center(stamp.rotator.rectTransform);
            Require(RenderHandler.RaycastElement<GameItem>(tapPoint) == stamp, "Double-tap fixture is actually hit");
            yield return OfflineTouchSmoke.Frame(new PortContact(76, tapPoint, TouchPhase.Began));
            yield return OfflineTouchSmoke.Frame(new PortContact(76, tapPoint, TouchPhase.Ended));
            yield return OfflineTouchSmoke.Frame(new PortContact(76, tapPoint, TouchPhase.Began));
            yield return OfflineTouchSmoke.Frame(new PortContact(76, tapPoint, TouchPhase.Ended));
            yield return OfflineTouchSmoke.Frame();
            yield return new WaitForSecondsRealtime(.5f);
            Require(ReferenceEquals(InspectionUIManager.Instance.currentInspectingItem, stamp),
                "Touch double-tap opens the production inspection panel for the tapped item");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "workshop-double-tap-" + (restart ? "restart" : "first") + ".png"));
            yield return new WaitForEndOfFrame();
            InspectionUIManager.Instance.CloseUI();
            yield return new WaitForSecondsRealtime(.2f);
            yield return ScanMenu(output, restart);
            yield return ScratcherTicket(output, restart);
            stamp.parentInventory.Expel(stamp); // Confrontation uses the original unowned-item contract.
            config.Get("show_result_prefill").ApplyBoxed(true);
            InspectionUIManager.Instance.OnInspectItem(stamp);
            yield return new WaitForSecondsRealtime(.3f);
            Require(InspectionUIManager.Instance.currentInspectingItem == stamp && InspectionUIManager.Instance.toggle5.isOn,
                "Production inspection prefill marks actual stamp chip fault");
            InspectionUIManager.Instance.CloseUI();
            config.Get("show_result_prefill").ApplyBoxed(false);
            stamp.Destroy();
            fuel.Destroy();
            config.Get("show_authenticity").ApplyBoxed(restart);
            config.Save();
            // First process leaves off + auth off; second verifies cold startup then restores on + auth on.
            ModLoader.SetModEnabled(ItemDetails.StaticPort.Id, restart);
            OfflineBundledModsSmoke.Finish(restart);
            if (restart) yield return Ready();
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale =
                UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.GetLocale("zh");
            yield return new WaitForSecondsRealtime(1);
            OfflineSaveSmoke.Verify(output, "touch-day-expected");
            File.WriteAllText(Path.Combine(output, "workshop-production.json"), new JObject {
                ["restart"] = restart, ["checks"] = Checks, ["tooltipComparisons"] = data,
                ["savedEnabled"] = ItemDetails.StaticPort.Enabled,
                ["savedAuthenticity"] = (bool)config.Get("show_authenticity").BoxedValue }.ToString());
        }
    }
}
#endif
