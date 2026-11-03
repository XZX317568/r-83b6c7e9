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
    // Runs the real first-day customer queue. UI callbacks and the production
    // inventory placement API are exercised; this is not a touch-input test.
    internal static class OfflineBusinessDaySmoke
    {
        private static string output;
        private static JArray events;

        public static IEnumerator Run(string directory)
        {
            OfflineSaveSmoke.RequireDomain();
            output = directory;
            events = new JArray();
            var store = PlayerStore.Instance;
            if (StoreStation.Instance.dayCounter != 1 || store.devMode || store.skipIntro)
                throw new Exception("Business-day test requires a normal new tutorial game");
            Record("open-shutter");
            StoreShutterButton.Instance.OnClick();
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
                    bell.OnClick();
                    yield return new WaitForSecondsRealtime(5);
                }
                var instance = store.currentClientInstance;
                if (instance == null) throw new Exception("Bell did not admit next customer");
                var client = instance.GetClientBlueprint();
                Record("customer", new JObject { ["id"] = client.identifier, ["intent"] = client.clientIntent.ToString() });
                yield return Screenshot(visited + "-arrival");
                yield return AdvanceDialogue();
                if (DialogSettingUIManager.Instance.optionPanel.activeSelf)
                    DialogSettingUIManager.Instance.CloseUI();

                if (store.currentClientInstance == instance && client.IsClientSelling())
                {
                    var items = EmporiumEntry.Instance.GetAllNonOwnedItem().ToArray();
                    if (items.Length == 0) throw new Exception("Tutorial seller provided no items");
                    foreach (var item in items) Move(item, EmporiumEntry.Instance.backInvinvElement);
                    PlayerStore.Instance.RefreshCounterItem();
                    NegociationUIManager.Instance.OpenUI();
                    yield return new WaitForSecondsRealtime(1);
                    yield return Screenshot(visited + "-buy-tablet");
                    long price = items.Sum(i => i.GetNegociatedValue());
                    int before = store.playerCash;
                    ClickPrimaryTrade();
                    yield return AdvanceDialogue();
                    if (store.playerCash != before - price || items.Any(i => !GeneralHelper.IsItemOwned(i)))
                        throw new Exception("Purchase did not transfer ownership and exact agreed credits");
                    purchases++;
                    Record("purchase", new JObject { ["items"] = items.Length, ["price"] = price, ["before"] = before });
                    foreach (var item in items) Move(item, EmporiumEntry.Instance.invElement);
                    NegociationUIManager.Instance.CloseUI();
                }
                else if (store.currentClientInstance == instance && client.IsClientBuying())
                {
                    var item = store.FindAllItem().FirstOrDefault(i => client.IsClientBuyingThisItem(i) &&
                        i.GetNegociatedValue() > 0 && i.GetNegociatedValue() <= client.GetBudget());
                    if (item == null) throw new Exception("No affordable item for tutorial buyer " + client.identifier);
                    Move(item, EmporiumEntry.Instance.backInvinvElement);
                    store.RefreshCounterItem();
                    NegociationUIManager.Instance.OpenUI();
                    yield return new WaitForSecondsRealtime(1);
                    yield return Screenshot(visited + "-sell-tablet");
                    long price = item.GetNegociatedValue();
                    int before = store.playerCash;
                    ClickPrimaryTrade();
                    yield return AdvanceDialogue();
                    if (store.playerCash != before + price || store.FindAllItem().Contains(item))
                        throw new Exception("Sale did not remove the item and credit the agreed price");
                    sales++;
                    Record("sale", new JObject { ["price"] = price, ["before"] = before });
                    NegociationUIManager.Instance.CloseUI();
                }
                if (store.currentClientInstance == instance)
                {
                    if (!store.IsClientDimissable()) throw new Exception("Customer remains non-dismissable after dialogue: " + client.identifier);
                    bell.OnClick();
                    yield return AdvanceDialogue();
                    yield return new WaitForSecondsRealtime(4);
                    if (store.currentClientInstance == instance) throw new Exception("Bell failed to dismiss " + client.identifier);
                }
            }
            if (purchases < 1 || sales < 2) throw new Exception("First-day flow did not include both tutorial buyers and the seller");
            if (!store.CanEndDay()) throw new Exception("Normal close-day rule rejected completed customer queue");
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            if (store.storeState != PlayerStore.StoreState.CLOSED) throw new Exception("Shutter failed to close");
            UnityEngine.Object.FindObjectOfType<StoreBedroll>().OnClick();
            yield return new WaitForSecondsRealtime(1);
            yield return Screenshot("end-day-tablet");
            var frame = UnityEngine.Object.FindObjectOfType<EndOfDayTabletFrame>();
            Click(frame.buttonHost.GetComponentsInChildren<Button>().Single(b => b.IsActive() && b.IsInteractable()));
            yield return new WaitForSecondsRealtime(8);
            if (StoreStation.Instance.dayCounter != 2 || store.storeState != PlayerStore.StoreState.MORNING)
                throw new Exception("End-day UI failed to enter day two");
            // EndOfDayUIManager already called the production SaveGame. Capture
            // expected state without another save masking a failed auto-save.
            File.WriteAllText(Path.Combine(output, "business-day-expected.json"), OfflineSaveSmoke.Capture().ToString());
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
                        choice.OnDialogChoiceClick();
                    }
                    else dialog.OnAdvancePressed();
                }
                else if (Time.realtimeSinceStartup - quietSince >= 1.5f) yield break;
                yield return new WaitForSecondsRealtime(0.3f);
            }
            Record("dialogue-timeout");
            yield return Screenshot("dialogue-timeout");
            throw new Exception("Production dialogue failed to settle within 70 seconds");
        }

        private static void Move(GameItem item, GameInventory target)
        {
            if (item.parentInventory == target) return;
            int count = item.unitCount;
            if (GraphUtils.TryAcceptAll(target, item) != 0 || item.parentInventory != target)
                throw new Exception("Production placement rejected " + item.identifier);
            Record("inventory-placement", new JObject { ["item"] = item.identifier, ["count"] = count,
                ["target"] = target == EmporiumEntry.Instance.invElement ? "inventory" : "counter" });
        }

        private static void ClickPrimaryTrade()
        {
            var frame = UnityEngine.Object.FindObjectOfType<NegotiationTabletFrame>();
            var buttons = frame.buttonHost.GetComponentsInChildren<TabletButton>();
            Click(buttons.First(b => b.kind == TabletButton.Kind.Large && b.Interactable).button);
        }

        private static void Click(Button button)
        {
            if (!button.IsActive() || !button.IsInteractable()) throw new Exception("Production button is not usable");
            button.onClick.Invoke();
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
            events.Add(row);
            File.WriteAllText(Path.Combine(output, "business-day.json"), events.ToString());
        }
    }
}
#endif
