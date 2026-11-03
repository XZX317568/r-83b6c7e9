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
    // Same real first-day queue in callback mode or raw-contact input mode.
    internal static class OfflineBusinessDaySmoke
    {
        private static string output;
        private static JArray events;
        private static bool touch;

        public static IEnumerator Run(string directory, bool touchInput = false)
        {
            OfflineSaveSmoke.RequireDomain();
            output = directory;
            touch = touchInput;
            events = new JArray();
            var store = PlayerStore.Instance;
            if (StoreStation.Instance.dayCounter != 1 || store.devMode || store.skipIntro)
                throw new Exception("Business-day test requires a normal new tutorial game");
            Record("open-shutter");
            yield return World(StoreShutterButton.Instance);
            yield return new WaitForSecondsRealtime(4);
            if (store.storeState != PlayerStore.StoreState.OPEN || store.storeClientManager.clientStack.Count < 5)
                throw new Exception("Shutter did not open the normal first-day queue");
            var bell = UnityEngine.Object.FindObjectOfType<StoreBell>();
            int visited = 0, purchases = 0, sales = 0;
            while (store.currentClientInstance != null || store.storeClientManager.clientStack.Count > 0)
            {
                if (++visited > 20) throw new Exception("Unexpected first-day customer loop");
                if (store.currentClientInstance == null)
                {
                    yield return World(bell);
                    yield return new WaitForSecondsRealtime(5);
                }
                var instance = store.currentClientInstance;
                if (instance == null) throw new Exception("Bell did not admit next customer");
                var client = instance.GetClientBlueprint();
                Record("customer", new JObject { ["id"] = client.identifier, ["intent"] = client.clientIntent.ToString() });
                yield return Screenshot(visited + "-arrival");
                yield return AdvanceDialogue();
                if (DialogSettingUIManager.Instance.optionPanel.activeSelf)
                {
                    if (touch) yield return OfflineTouchSmoke.Tap(OfflineTouchSmoke.ButtonForMethod("CloseUI", DialogSettingUIManager.Instance));
                    else DialogSettingUIManager.Instance.CloseUI();
                }

                if (store.currentClientInstance == instance && client.IsClientSelling())
                {
                    var items = EmporiumEntry.Instance.GetAllNonOwnedItem().ToArray();
                    if (items.Length == 0) throw new Exception("Tutorial seller provided no items");
                    foreach (var item in items) yield return Move(item, EmporiumEntry.Instance.backInvinvElement);
                    if (!touch) PlayerStore.Instance.RefreshCounterItem();
                    yield return TradeWindow(true);
                    yield return new WaitForSecondsRealtime(1);
                    yield return Screenshot(visited + "-buy-tablet");
                    long price = items.Sum(i => i.GetNegociatedValue());
                    int before = store.playerCash;
                    yield return ClickPrimaryTrade();
                    yield return AdvanceDialogue();
                    if (store.playerCash != before - price || items.Any(i => !GeneralHelper.IsItemOwned(i)))
                        throw new Exception("Purchase did not transfer ownership and exact agreed credits");
                    purchases++;
                    Record("purchase", new JObject { ["items"] = items.Length, ["price"] = price, ["before"] = before });
                    if (touch) yield return TradeWindow(false);
                    foreach (var item in items) yield return Move(item, EmporiumEntry.Instance.invElement);
                    if (!touch) yield return TradeWindow(false);
                }
                else if (store.currentClientInstance == instance && client.IsClientBuying())
                {
                    var item = store.FindAllItem().FirstOrDefault(i => client.IsClientBuyingThisItem(i) &&
                        i.GetNegociatedValue() > 0 && i.GetNegociatedValue() <= client.GetBudget());
                    if (item == null) throw new Exception("No affordable item for tutorial buyer " + client.identifier);
                    yield return Move(item, EmporiumEntry.Instance.backInvinvElement);
                    if (!touch) store.RefreshCounterItem();
                    yield return TradeWindow(true);
                    yield return new WaitForSecondsRealtime(1);
                    yield return Screenshot(visited + "-sell-tablet");
                    long price = item.GetNegociatedValue();
                    int before = store.playerCash;
                    yield return ClickPrimaryTrade();
                    yield return AdvanceDialogue();
                    if (store.playerCash != before + price || store.FindAllItem().Contains(item))
                        throw new Exception("Sale did not remove the item and credit the agreed price");
                    sales++;
                    Record("sale", new JObject { ["price"] = price, ["before"] = before });
                    yield return TradeWindow(false);
                }
                if (store.currentClientInstance == instance)
                {
                    if (!store.IsClientDimissable()) throw new Exception("Customer remains non-dismissable after dialogue: " + client.identifier);
                    yield return World(bell);
                    yield return AdvanceDialogue();
                    yield return new WaitForSecondsRealtime(4);
                    if (store.currentClientInstance == instance) throw new Exception("Bell failed to dismiss " + client.identifier);
                }
            }
            if (purchases < 1 || sales < 2) throw new Exception("First-day flow did not include both tutorial buyers and the seller");
            if (!store.CanEndDay()) throw new Exception("Normal close-day rule rejected completed customer queue");
            yield return World(StoreShutterButton.Instance);
            yield return new WaitForSecondsRealtime(5);
            if (store.storeState != PlayerStore.StoreState.CLOSED) throw new Exception("Shutter failed to close");
            yield return World(UnityEngine.Object.FindObjectOfType<StoreBedroll>());
            yield return new WaitForSecondsRealtime(1);
            yield return Screenshot("end-day-tablet");
            var frame = UnityEngine.Object.FindObjectOfType<EndOfDayTabletFrame>();
            yield return Click(frame.buttonHost.GetComponentsInChildren<Button>().Single(b => b.IsActive() && b.IsInteractable()));
            yield return new WaitForSecondsRealtime(8);
            if (StoreStation.Instance.dayCounter != 2 || store.storeState != PlayerStore.StoreState.MORNING)
                throw new Exception("End-day UI failed to enter day two");
            // EndOfDayUIManager already called the production SaveGame. Capture
            // expected state without another save masking a failed auto-save.
            File.WriteAllText(Path.Combine(output, touch ? "touch-day-expected.json" : "business-day-expected.json"), OfflineSaveSmoke.Capture().ToString());
            Record("day-two-auto-saved", new JObject { ["visited"] = visited, ["purchases"] = purchases, ["sales"] = sales });
            yield return Screenshot("day-two");
        }

        private static IEnumerator AdvanceDialogue()
        {
            float deadline = Time.realtimeSinceStartup + 70, quietSince = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < deadline)
            {
                var dialog = DialogUIManager.Instance;
                if (dialog.GetCurrentDialog() != null || StoreUIManager.Instance.isAboutToStartMainDialog || StoreClientMono.Instance.IsMoving())
                {
                    quietSince = Time.realtimeSinceStartup;
                    var choice = dialog.dialogChoiceBubbles.FirstOrDefault(c => c.gameObject.activeInHierarchy && c.IsInteractable());
                    if (choice != null)
                    {
                        Record("dialogue-choice", new JObject { ["text"] = choice.TMP.text, ["index"] = choice.index });
                        if (touch) yield return OfflineTouchSmoke.Tap(choice.GetComponent<Button>());
                        else choice.OnDialogChoiceClick();
                    }
                    else if (touch) yield return OfflineTouchSmoke.Toolbar("Continue");
                    else dialog.OnAdvancePressed();
                }
                else if (Time.realtimeSinceStartup - quietSince >= 1.5f) yield break;
                yield return new WaitForSecondsRealtime(0.3f);
            }
            Record("dialogue-timeout");
            yield return Screenshot("dialogue-timeout");
            throw new Exception("Production dialogue failed to settle within 70 seconds");
        }

        private static IEnumerator Move(GameItem item, GameGridInventory target)
        {
            if (item.parentInventory == target) yield break;
            int count = item.unitCount;
            if (touch)
            {
                if (NegociationUIManager.Instance.IsOpen) yield return TradeWindow(false);
                yield return OfflineTouchSmoke.DragItem(item, target);
            }
            else if (GraphUtils.TryAcceptAll(target, item) != 0 || item.parentInventory != target)
                throw new Exception("Production placement rejected " + item.identifier);
            Record("inventory-placement", new JObject { ["item"] = item.identifier, ["count"] = count,
                ["target"] = target == EmporiumEntry.Instance.invElement ? "inventory" : "counter" });
        }

        private static IEnumerator ClickPrimaryTrade()
        {
            var frame = UnityEngine.Object.FindObjectOfType<NegotiationTabletFrame>();
            var buttons = frame.buttonHost.GetComponentsInChildren<TabletButton>();
            yield return Click(buttons.First(b => b.kind == TabletButton.Kind.Large && b.Interactable).button);
        }

        private static IEnumerator Click(Button button)
        {
            if (!button.IsActive() || !button.IsInteractable()) throw new Exception("Production button is not usable");
            if (touch) yield return OfflineTouchSmoke.Tap(button);
            else button.onClick.Invoke();
        }

        private static IEnumerator World(Component target)
        {
            if (touch) yield return OfflineTouchSmoke.WorldControl(target);
            else ((IClickable)target).OnClick();
            Record("world-control", new JObject { ["control"] = target.GetType().Name });
        }

        private static IEnumerator TradeWindow(bool open)
        {
            if (!touch)
            {
                if (open) NegociationUIManager.Instance.OpenUI();
                else NegociationUIManager.Instance.CloseUI();
                yield break;
            }
            if (NegociationUIManager.Instance.IsOpen == open) yield break;
            if (open) yield return World(UnityEngine.Object.FindObjectOfType<StoreTablet>());
            else yield return OfflineTouchSmoke.Tap(UnityEngine.Object.FindObjectOfType<NegotiationTabletFrame>().closeButton);
            if (NegociationUIManager.Instance.IsOpen != open) throw new Exception("Trade window did not change state");
        }

        private static IEnumerator Screenshot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "day-" + name + ".png"));
            yield return new WaitForSecondsRealtime(0.5f);
        }

        private static void Record(string name, JObject details = null)
        {
            var row = details ?? new JObject();
            row["event"] = name;
            row["cash"] = PlayerStore.Instance.playerCash;
            row["day"] = StoreStation.Instance.dayCounter;
            row["input"] = touch ? "raw-contacts" : "production-callbacks";
            events.Add(row);
            File.WriteAllText(Path.Combine(output, "business-day.json"), events.ToString());
        }
    }
}
#endif
