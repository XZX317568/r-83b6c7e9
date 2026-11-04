#if PORT_OFFLINE_DESKTOP
using System;
using System.Collections;
using System.IO;
using System.Linq;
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
            Require(mod != null && ModLoader.Mods.Count == 2 && ModLoader.Mods.All(m => m.LoadError == null),
                "Two real bundled author mods registered, no external assemblies");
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
                yield return OfflineTouchSmoke.Tap(window.frame.closeButton);
                yield return OfflineTouchSmoke.Tap(OfflineTouchSmoke.ButtonForMethod("CloseModPanel"));
            }
            // Restore the loaded save's language before comparing its original settings.
            menu.OnLocaleChanged(1);
            yield return new WaitForSecondsRealtime(2);
            if (!mod.IsEnabled) ModLoader.SetModEnabled(ItemDetails.StaticPort.Id, true);
            if (!SmartInventoryArrange.StaticPort.Enabled) ModLoader.SetModEnabled(SmartInventoryArrange.StaticPort.Id, true);
            yield return Ready();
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

        internal static IEnumerator Game(string output, bool restart)
        {
            yield return Ready();
            var config = ModConfig.Find(ItemDetails.StaticPort.Id);
            yield return OfflineTouchSmoke.Toolbar("Back"); // Existing isolated day-two report.
            // End-of-day load hides the front counter. Present the unsaved fixture
            // through its normal window API before testing real pointer hit/hover.
            EmporiumEntry.Instance.ShowFrontWindow();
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
