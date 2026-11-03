#if PORT_OFFLINE_DESKTOP
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ProbablyStolen.Port
{
    // Test fixtures are only compiled into the isolated Windows smoke build.
    // All serialization and reconstruction goes through the production save system.
    internal static class OfflineSaveSmoke
    {
        public static void PrepareFixture()
        {
            RequireDomain();
            var store = PlayerStore.Instance;
            store.storeName = "存档回归 / Save smoke";
            store.playerCash += 17;
            store.storeClientData.scalperFirstVisitDay = 2;
            store.storeClientData.lunAddictionLevel = 3;
            // Junk is not stackable in the original rules. Place three distinct
            // items through normal slot validation rather than fabricating a stack.
            for (int i = 0; i < 3; i++)
            {
                var item = DirectoryMaster.Item("junk");
                var inventory = EmporiumEntry.Instance.invElement;
                SlotMarker slot = null;
                for (int y = 1; y < inventory.inventoryShape.globalHeight && (slot == null || !slot.IsValid()); y++)
                for (int x = 1; x < inventory.inventoryShape.globalWidth && (slot == null || !slot.IsValid()); x++)
                    slot = inventory.TryInventorySlot(item, new GridShapeBuilder(item.modifiedShape).SetTransform(x, y, true, 1));
                if (slot == null || slot.TryAcceptOnce() != 1)
                    throw new Exception("Could not place rotated/flipped persistence fixture " + i);
            }
            var option = EmporiumOption.Instance;
            option.musicVolume = 0.37f;
            option.dialogSpeed = 0.73f;
            option.singleClickChoice = false;
            option.ApplySetting(false);
        }

        public static JObject Capture()
        {
            RequireDomain();
            var store = PlayerStore.Instance;
            var entry = EmporiumEntry.Instance;
            var inventories = new Dictionary<string, GameInventory> {
                { "main", entry.invElement }, { "back", entry.backInvinvElement },
                { "hidden", entry.hiddenElement }, { "showcase", entry.showcaseElement },
                { "sold", entry.soldElement }, { "hireling", entry.hirelingInv },
                { "vendingMachine", entry.vendingMachineElement }, { "vendingFountain", entry.vendingFountainElement },
                { "cassettePlayer", entry.cassettePlayerElement },
                { "trash", (GameInventory)entry.trashcan.contentWindow.child },
                { "documents", (GameInventory)entry.dossier.contentWindow.child }
            };
            var items = new JObject();
            var features = store.savedItemFeatureList;
            store.savedItemFeatureList = new List<ItemFeature>();
            try
            {
                foreach (var pair in inventories)
                    items[pair.Key] = JObject.Parse(JsonUtility.ToJson(new SaveState { saveItems = SaveManager.EncodeNodes(pair.Value) }));
            }
            finally { store.savedItemFeatureList = features; }
            var option = EmporiumOption.Instance;
            return new JObject {
                ["slot"] = store.saveSlotId, ["runId"] = store.runID, ["storeName"] = store.storeName,
                ["cash"] = store.playerCash, ["day"] = StoreStation.Instance.dayCounter,
                ["rentDue"] = store.dayUntilRent, ["loanDue"] = store.dayUntilLoan,
                ["difficulty"] = store.difficultyId, ["scenario"] = store.startScenarioId,
                ["story"] = JObject.FromObject(store.storeClientData), ["inventories"] = items,
                ["settings"] = new JObject { ["musicVolume"] = option.musicVolume,
                    ["dialogSpeed"] = option.dialogSpeed, ["singleClickChoice"] = option.singleClickChoice,
                    ["locale"] = LocHelper.GetCurrentLocaleCode() }
            };
        }

        public static void SaveExpected(string output, string name)
        {
            PlayerStore.Instance.SaveGame();
            File.WriteAllText(Path.Combine(output, name + ".json"), Capture().ToString());
        }

        public static void Verify(string output, string name)
        {
            var expected = JObject.Parse(File.ReadAllText(Path.Combine(output, name + ".json")));
            // Compare the same JSON boundary on both sides. Constructed JValues
            // retain System.Single, while JSON parsing yields Double; comparing
            // those directly falsely rejects identical round-trip floats (0.37).
            var actual = JObject.Parse(Capture().ToString());
            File.WriteAllText(Path.Combine(output, name + "-loaded.json"), actual.ToString());
            var differences = new List<string>();
            Diff(expected, actual, "", differences);
            File.WriteAllText(Path.Combine(output, name + "-comparison.json"), new JObject {
                ["slot"] = actual["slot"], ["freshProcess"] = true, ["entryPoint"] = "LoadGameUI production button listeners",
                ["inventoryCount"] = actual["inventories"].Count(), ["differences"] = new JArray(differences)
            }.ToString());
            if (differences.Count != 0) throw new Exception("Save restart mismatch: " + string.Join(", ", differences.Take(20)));
        }

        private static void Diff(JToken expected, JToken actual, string path, List<string> differences)
        {
            if (JToken.DeepEquals(expected, actual)) return;
            if (expected is JObject obj && actual is JObject actualObj)
            {
                foreach (var key in obj.Properties().Select(p => p.Name).Union(actualObj.Properties().Select(p => p.Name)))
                    Diff(obj[key], actualObj[key], path + "." + key, differences);
            }
            else if (expected is JArray array && actual is JArray actualArray && array.Count == actualArray.Count)
                for (int i = 0; i < array.Count; i++) Diff(array[i], actualArray[i], path + "[" + i + "]", differences);
            else differences.Add(path);
        }

        internal static void RequireDomain()
        {
            if (Application.companyName != "ProbablyStolenPortTests" || Application.productName != "ProbablyStolen-WindowsSmoke")
                throw new Exception("Refusing save fixtures outside the isolated smoke save domain");
        }
    }
}
#endif
