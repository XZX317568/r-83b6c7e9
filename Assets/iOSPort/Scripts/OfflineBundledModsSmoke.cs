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
    internal static class OfflineBundledModsSmoke
    {
        private static readonly string[] Ids =
        {
            BundledMods.LowerDialogue.StaticPort.Id,
            BundledMods.BargainPanelLeft.StaticPort.Id,
            BundledMods.ReputationPop.StaticPort.Id,
            BundledMods.ShowItemNames.StaticPort.Id,
            BundledMods.TradeDisplay.StaticPort.Id
        };
        private static readonly JArray Checks = new JArray();
        private static void Require(bool value, string message)
        {
            if (!value) throw new Exception("Rev16 workshop: " + message);
            Checks.Add(message);
        }
        private static LoadedMod Mod(string id) => ModLoader.Mods.Single(m => m.Manifest.ID == id);

        internal static IEnumerator Menu(string output, bool restart)
        {
            if (restart)
                for (int i = 0; i < Ids.Length; i++)
                    Require(Mod(Ids[i]).IsEnabled == (i % 2 == 0) &&
                        ModLoader.EnabledMods.Contains(Ids[i]) == (i % 2 == 0),
                        "Cold startup preserves independent choice: " + Ids[i]);
            yield return OfflineTouchSmoke.Tap(OfflineTouchSmoke.ButtonForMethod("OpenModPanel"));
            yield return new WaitForSecondsRealtime(.3f);
            var handle = OfflineModMenu.Handle;
            for (int i = 0; i < Ids.Length; i++)
            {
                string id = Ids[i];
                var toggle = handle.Get(id + "_enabled").toggle;
                yield return Reveal(toggle.transform as RectTransform);
                bool before = Mod(id).IsEnabled;
                var others = ModLoader.Mods.Where(m => m.Manifest.ID != id).ToDictionary(m => m.Manifest.ID, m => m.IsEnabled);
                yield return Tap(toggle);
                Require(Mod(id).IsEnabled == !before && ModLoader.EnabledMods.Contains(id) == !before,
                    "Touch changes lifecycle and saved selection: " + id);
                Require(others.All(p => Mod(p.Key).IsEnabled == p.Value), "Other choices remain independent: " + id);
                yield return Tap(toggle);
                Require(Mod(id).IsEnabled == before && Mod(id).LoadError == null, "Repeated toggle restores choice: " + id);
                if (id == BundledMods.ShowItemNames.StaticPort.Id)
                {
                    if (!Mod(id).IsEnabled) yield return Tap(toggle);
                    var button = handle.Get(id + "_settings").button;
                    yield return Reveal(button.transform as RectTransform);
                    yield return OfflineTouchSmoke.Tap(button);
                    yield return new WaitForSecondsRealtime(.2f);
                    Require(BundledMods.ShowItemNames.Hook.SettingsOpen, "Item-name settings open through touch without a keyboard");
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, "rev16-item-name-settings.png"));
                    yield return new WaitForEndOfFrame();
                    yield return NameSettings(output);
                    Require(!BundledMods.ShowItemNames.Hook.SettingsOpen, "Item-name settings close through their touch save button");
                    if (!before) yield return Tap(toggle);
                }
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "rev16-workshop-" + i + ".png"));
                yield return new WaitForEndOfFrame();
            }
            Require(!ModLoader.RestartRequired, "Bundled toggles require no restart");
            yield return OfflineTouchSmoke.Tap(OfflineTouchSmoke.ButtonForMethod("CloseModPanel"));
            File.WriteAllText(Path.Combine(output, "rev16-workshop-menu.json"),
                new JObject { ["restart"] = restart, ["checks"] = Checks }.ToString());
        }

        private static IEnumerator Tap(Toggle toggle)
        {
            Require(toggle.IsActive() && toggle.IsInteractable(), "Visible workshop toggle accepts input");
            Vector2 point = OfflineTouchSmoke.Center(toggle.transform as RectTransform);
            yield return OfflineTouchSmoke.Frame(new PortContact(83, point, TouchPhase.Began));
            yield return OfflineTouchSmoke.Frame(new PortContact(83, point, TouchPhase.Ended));
            yield return OfflineTouchSmoke.Frame();
            yield return OfflineTouchSmoke.Frame();
        }

        private static IEnumerator Reveal(RectTransform target)
        {
            var scroll = target.GetComponentInParent<ScrollRect>();
            Require(scroll != null && scroll.content != null, "Workshop provides scrollable content");
            var viewport = scroll.viewport != null ? scroll.viewport : scroll.transform as RectTransform;
            for (int step = 0; step <= 100; step++)
            {
                scroll.verticalNormalizedPosition = 1f - step / 100f;
                yield return null;
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, target);
                if (bounds.min.y >= viewport.rect.yMin + 4f && bounds.max.y <= viewport.rect.yMax - 4f) yield break;
            }
            throw new Exception("Workshop control could not be revealed: " + target.name);
        }

        private static IEnumerator NameSettings(string output)
        {
            var window = CustomUIManager.Instance.GetWindow("snd_settings");
            Require(window.root.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)
                .Any(t => t.text.Contains("名称位置")), "Item-name settings contain the real Chinese labels");
            var scroll = window.root.GetComponentInChildren<ScrollRect>();
            Require(scroll != null && scroll.content != null, "Item-name settings have a real scroll viewport");
            var viewport = scroll.viewport != null ? scroll.viewport : scroll.transform as RectTransform;
            var canvas = viewport.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4];
            window.Rect.GetWorldCorners(corners);
            Require(corners.Select(c => RectTransformUtility.WorldToScreenPoint(camera, c))
                .All(p => p.x >= 0 && p.x <= Screen.width && p.y >= 0 && p.y <= Screen.height),
                "Item-name settings fit inside the screen");
            Vector2 center = OfflineTouchSmoke.Center(viewport);
            Vector2 origin = center + new Vector2(-viewport.rect.width * .35f, -viewport.rect.height * .25f);
            for (int attempt = 0; attempt < 10 && scroll.verticalNormalizedPosition > .02f; attempt++)
            {
                yield return OfflineTouchSmoke.Frame(new PortContact(84, origin, TouchPhase.Began));
                for (int i = 1; i <= 8; i++)
                    yield return OfflineTouchSmoke.Frame(new PortContact(84, origin + new Vector2(0, i * 28), TouchPhase.Moved));
                yield return OfflineTouchSmoke.Frame(new PortContact(84, origin + new Vector2(0, 224), TouchPhase.Ended));
                yield return OfflineTouchSmoke.Frame();
                yield return new WaitForSecondsRealtime(.2f);
            }
            var save = window.Get("do_close").button;
            Require(RectTransformUtility.RectangleContainsScreenPoint(viewport,
                OfflineTouchSmoke.Center((RectTransform)save.transform), camera),
                "Touch scrolling reaches the item-name save button");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "rev16-item-name-settings-bottom.png"));
            yield return new WaitForEndOfFrame();
            yield return OfflineTouchSmoke.Tap(save);
        }

        internal static IEnumerator Game(string output)
        {
            var dialog = DialogUIManager.Instance;
            string id = BundledMods.LowerDialogue.StaticPort.Id;
            bool enabled = Mod(id).IsEnabled;
            ModLoader.SetModEnabled(id, false);
            dialog.SetNormalMode();
            float normal = dialog.clientBubble.transform.localPosition.y;
            ModLoader.SetModEnabled(id, true);
            dialog.SetNormalMode();
            float lowered = dialog.clientBubble.transform.localPosition.y;
            Require(Mathf.Approximately(lowered, normal - 40f), "Lower Dialogue changes the real dialog position by 40");
            dialog.SetNormalMode();
            Require(Mathf.Approximately(dialog.clientBubble.transform.localPosition.y, lowered), "Repeated dialog refresh does not accumulate offsets");
            ModLoader.SetModEnabled(id, false);
            Require(Mathf.Approximately(dialog.clientBubble.transform.localPosition.y, normal), "Disabling Lower Dialogue restores the real position");
            ModLoader.SetModEnabled(id, enabled);
            dialog.SetNormalMode();

            var bargain = BargainUIManager.Instance;
            var dock = typeof(BargainUIManager).GetMethod("DockToTablet", BindingFlags.Instance | BindingFlags.NonPublic);
            id = BundledMods.BargainPanelLeft.StaticPort.Id;
            enabled = Mod(id).IsEnabled;
            ModLoader.SetModEnabled(id, false);
            dock.Invoke(bargain, null);
            var rect = (RectTransform)bargain.uiObject.transform;
            float original = rect.anchoredPosition.x;
            ModLoader.SetModEnabled(id, true);
            dock.Invoke(bargain, null);
            float left = rect.anchoredPosition.x;
            Require(left < original, "Bargain panel actually docks on the left");
            dock.Invoke(bargain, null);
            Require(Mathf.Approximately(left, rect.anchoredPosition.x), "Repeated docking keeps the same left position");
            ModLoader.SetModEnabled(id, false);
            Require(Mathf.Approximately(original, rect.anchoredPosition.x), "Disabling Bargain Panel Left restores the original position");
            ModLoader.SetModEnabled(id, enabled);
            dock.Invoke(bargain, null);
            yield return null;
            yield return DisplayMods(output);
            Require(ModLoader.Mods.All(m => string.IsNullOrEmpty(m.LoadError)), "All bundled lifecycles remain healthy in the game");
            File.WriteAllText(Path.Combine(output, "rev16-workshop-game.json"), new JObject { ["checks"] = Checks }.ToString());
        }

        private static IEnumerator DisplayMods(string output)
        {
            string names = BundledMods.ShowItemNames.StaticPort.Id;
            string trade = BundledMods.TradeDisplay.StaticPort.Id;
            string reputation = BundledMods.ReputationPop.StaticPort.Id;
            bool namesWas = Mod(names).IsEnabled, tradeWas = Mod(trade).IsEnabled, repWas = Mod(reputation).IsEnabled;
            bool labelWas = global::ShowItemNames.Settings.Enabled;
            var store = PlayerStore.Instance;
            var oldClient = store.currentClientInstance;
            var rep = StoreReputation.GetStoreReputation("FACTION_LOWER_LEVEL");
            double amount = rep.GetReputationExact();
            int favor = store.wildFavor;
            var item = (GameItemElement)DirectoryMaster.Item("soda_red");
            try
            {
                Require(GraphUtils.TryAcceptAll(EmporiumEntry.Instance.frontInvinvElement, item) == 0,
                    "Display fixture enters the real counter inventory");
                ModLoader.SetModEnabled(names, true);
                global::ShowItemNames.Settings.SetEnabled(true);
                GeneralHelper.SetCustomName(item, "名称测试");
                item.ValidateSelect();
                yield return new WaitForSecondsRealtime(.35f);
                Require(ItemLabel(item, "名称测试"), "Custom name renders on the actual item");
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "rev16-item-name.png"));
                yield return new WaitForEndOfFrame();
                ModLoader.SetModEnabled(names, false);
                yield return null;
                Require(!ItemLabel(item, "名称测试"), "Disabling Show Item Names removes its rendered label");
                ModLoader.SetModEnabled(names, true);
                item.ValidateSelect();
                yield return new WaitForSecondsRealtime(.35f);
                Require(ItemLabel(item, "名称测试"), "Re-enabling Show Item Names restores the existing custom name");
                GeneralHelper.RemoveCustomName(item);
                yield return null;
                Require(!ItemLabel(item, "名称测试"), "Removing a custom name removes its rendered label");

                item.parentInventory.Expel(item);
                item.DisableTag("IS_OWNED_TAG");
                Require(GraphUtils.TryAcceptAll(EmporiumEntry.Instance.backInvinvElement, item) == 0,
                    "Trade fixture enters the real negotiation counter");
                var client = StoreClientListStory.CreateFoodSellerStory();
                store.currentClientInstance = StoreClientInstance.CreateClientInstance(client);
                var negotiation = NegociationUIManager.Instance;
                ModLoader.SetModEnabled(trade, true);
                negotiation.OpenUI();
                yield return new WaitForSecondsRealtime(.4f);
                Require(negotiation.uiObject.GetComponentsInChildren<TMPro.TextMeshProUGUI>()
                    .Any(t => t.text.Contains("预计赚")), "Enhanced Trade Display renders profit in the real negotiation panel");
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "rev16-trade-display.png"));
                yield return new WaitForEndOfFrame();
                ModLoader.SetModEnabled(trade, false);
                negotiation.RefreshUI();
                yield return new WaitForSecondsRealtime(.4f);
                Require(!negotiation.uiObject.GetComponentsInChildren<TMPro.TextMeshProUGUI>()
                    .Any(t => t.text.Contains("预计赚")), "Disabling Enhanced Trade Display removes displayed profit");
                negotiation.CloseUI();

                ModLoader.SetModEnabled(reputation, true);
                StoreReputation.OnItemTraded(rep.factionId, 400, 400, client, false, item);
                yield return new WaitForSecondsRealtime(.3f);
                Require(RenderHandler.current.overlayRoot.GetComponentsInChildren<TMPro.TextMeshProUGUI>()
                    .Any(t => t.text.Contains("声望") && !t.text.Contains("rep_label")),
                    "Real trade creates the localized reputation popup");
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "rev16-reputation.png"));
                yield return new WaitForSecondsRealtime(2f);
                ModLoader.SetModEnabled(reputation, false);
                StoreReputation.OnItemTraded(rep.factionId, 400, 400, client, false, item);
                yield return new WaitForSecondsRealtime(.3f);
                Require(!RenderHandler.current.overlayRoot.GetComponentsInChildren<TMPro.TextMeshProUGUI>()
                    .Any(t => t.text.Contains("声望")), "Disabled Reputation Pop creates no popup after a trade");
            }
            finally
            {
                NegociationUIManager.Instance.CloseUI();
                store.currentClientInstance = oldClient;
                store.wildFavor = favor;
                rep.SetReputation(amount);
                item.Destroy();
                global::ShowItemNames.Settings.SetEnabled(labelWas);
                ModLoader.SetModEnabled(names, namesWas);
                ModLoader.SetModEnabled(trade, tradeWas);
                ModLoader.SetModEnabled(reputation, repWas);
            }
        }

        private static bool ItemLabel(GameItemElement item, string value) =>
            item.handler.GetComponentsInChildren<TMPro.TextMeshProUGUI>()
                .Any(t => t.name == "SND_Label_Text" && t.text.Replace("\r", "").Replace("\n", "") == value &&
                    t.enabled && t.textInfo.characterCount > 0);

        internal static void Finish(bool restart)
        {
            for (int i = 0; i < Ids.Length; i++)
                ModLoader.SetModEnabled(Ids[i], !restart && i % 2 == 0);
        }
    }
}
#endif
