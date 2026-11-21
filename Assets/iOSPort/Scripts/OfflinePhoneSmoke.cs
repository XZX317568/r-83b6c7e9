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
    internal static class OfflinePhoneSmoke
    {
        private sealed class Case
        {
            internal string Name;
            internal int Width, Height;
            internal float Scale;
            internal bool PhoneIdiom;
            internal float InsetX, InsetBottom;
        }
        private static void Require(bool value, string why) { if (!value) throw new Exception("Phone smoke: " + why); }
        private static string FullPath(Transform t)
        {
            string path = t.name;
            while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
            return path;
        }
        private static JArray Describe(List<RaycastResult> hits) => new JArray(hits.Select(h => new JObject {
            ["name"] = h.gameObject.name, ["path"] = FullPath(h.gameObject.transform),
            ["canvas"] = h.gameObject.GetComponentInParent<Canvas>()?.name,
            ["order"] = h.gameObject.GetComponentInParent<Canvas>()?.sortingOrder ?? 0,
            ["element"] = h.gameObject.GetComponent<TreeNodeRender>()?.element?.GetType().Name
        }));
        internal static IEnumerator Run(string output)
        {
            OfflineSaveSmoke.RequireDomain();
            StoreUIManager.Instance.CloseAllUI();
            if (StoreUIManager.Instance.controlHintOverlay.activeSelf) StoreUIManager.Instance.ToggleControlHintOverlay();
            var results = new JArray();
            var entry = EmporiumEntry.Instance;
            var homeParent = entry.invWindow.rectTransform.parent;
            // Pixel proxies preserve the real point sizes. The Duo inner screen is
            // 2670x1878@3 = 890x626pt; 1335x939@1.5 tests the same logical viewport.
            var cases = new[] {
                new Case { Name = "iphone-15-pro-max", Width = 1704, Height = 786, Scale = 2, InsetX = 88, InsetBottom = 42 },
                new Case { Name = "iphone-se", Width = 1334, Height = 750, Scale = 2, InsetX = 66, InsetBottom = 34 },
                new Case { Name = "duo-outer", Width = 1356, Height = 932, Scale = 2, InsetX = 70, InsetBottom = 36 },
                new Case { Name = "duo-inner", Width = 1335, Height = 939, Scale = 1.5f, PhoneIdiom = true, InsetX = 80, InsetBottom = 40 }
            };
            foreach (var c in cases)
            {
                PortScreen.PreviewPhoneIdiom = c.PhoneIdiom;
                PortScreen.PreviewScale = c.Scale;
                Screen.SetResolution(c.Width, c.Height, false);
                yield return new WaitForSecondsRealtime(2);
                PortScreen.PreviewSafeArea = new Rect(c.InsetX, c.InsetBottom,
                    c.Width - c.InsetX * 2, c.Height - c.InsetBottom);
                yield return new WaitForSecondsRealtime(1);
                Require(PortScreen.Compact, c.Name + " did not select compact layout");
                yield return OfflineTouchSmoke.Toolbar("Bag");
                var focus = PortPhoneFocus.Instance;
                Require(focus.Current == PortPhoneFocus.View.Inventory, c.Name + ": Bag did not open from raw touch");
                Require(entry.invWindow.rectTransform.parent != homeParent, c.Name + ": Inventory not enlarged");
                yield return new WaitForSecondsRealtime(1);
                yield return Capture(output, "phone-" + c.Name + "-bag");
                // A real inventory item remains hittable after reparent/scale.
                // The grid may be larger than the viewport; find one visible item.
                var first = entry.invElement.childItems.OfType<GameItemElement>().First();
                var firstPoint = OfflineTouchSmoke.Center(first.background.rectTransform);
                var probe = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = firstPoint }, probe);
                File.WriteAllText(Path.Combine(output, "phone-raycast.json"), new JObject {
                    ["case"] = c.Name, ["screen"] = Screen.width + "x" + Screen.height,
                    ["ppi"] = PortScreen.PixelsPerPoint, ["panel"] = entry.invWindow.widthPixels + "x" + entry.invWindow.heightPixels,
                    ["workspace"] = PortPhoneFocus.Instance.Workspace.ToString(),
                    ["item"] = first.name, ["point"] = firstPoint.ToString(),
                    ["canvas"] = first.handler.GetComponentInParent<Canvas>()?.name,
                    ["hits"] = Describe(probe),
                    ["canvases"] = new JArray(UnityEngine.Object.FindObjectsOfType<Canvas>().Select(c => new JObject {
                        ["name"] = c.name, ["mode"] = c.renderMode.ToString(), ["camera"] = c.worldCamera?.name,
                        ["order"] = c.sortingOrder, ["root"] = c.isRootCanvas
                    })),
                    ["items"] = new JArray(entry.invElement.childItems.OfType<GameItemElement>().Select(i => {
                        var p = OfflineTouchSmoke.Center(i.background.rectTransform);
                        var hs = new List<RaycastResult>();
                        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = p }, hs);
                        return new JObject { ["name"] = i.name, ["point"] = p.ToString(),
                            ["inside"] = PortPhoneFocus.Instance.Workspace.Contains(p), ["hits"] = Describe(hs) };
                    })),
                    ["images"] = new JArray(first.handler.GetComponentsInChildren<Image>(true).Select(i => new JObject {
                        ["name"] = i.name, ["raycast"] = i.raycastTarget, ["enabled"] = i.enabled,
                        ["alpha"] = i.alphaHitTestMinimumThreshold
                    }))
                }.ToString());
                Debug.Log("[PhoneSmoke] case=" + c.Name + " screen=" + Screen.width + "x" + Screen.height +
                    " ppi=" + PortScreen.PixelsPerPoint + " panel=" + entry.invWindow.widthPixels + "x" + entry.invWindow.heightPixels +
                    " workspace=" + PortPhoneFocus.Instance.Workspace + " item=" + first.name + " point=" + firstPoint +
                    " canvas=" + first.handler.GetComponentInParent<Canvas>()?.name +
                    " hits=" + string.Join(",", probe.Select(h => h.gameObject.name)));
                GameItemElement item = null;
                foreach (var candidate in entry.invElement.childItems.OfType<GameItemElement>())
                {
                    Vector2 candidatePoint = OfflineTouchSmoke.Center(candidate.background.rectTransform);
                    if (RenderHandler.RaycastElement<GameItem>(candidatePoint) == candidate) { item = candidate; break; }
                }
                Require(item != null, c.Name + ": No visible inventory item is hittable");
                yield return OfflineTouchSmoke.Toolbar("Overview");
                Require(entry.invWindow.rectTransform.parent == homeParent, c.Name + ": Inventory parent not restored");
                // The loaded fixture starts with an empty counter. Move one real,
                // small bag item there so the counter and trade rows are exercised.
                GameItemElement tradeItem = null;
                foreach (var candidate in entry.invElement.childItems.OfType<GameItemElement>())
                {
                    if (candidate.background == null || candidate.background.image == null ||
                        !candidate.background.image.enabled || candidate.background.image.sprite == null ||
                        candidate.widthPixels <= 0 || candidate.heightPixels <= 0) continue;
                    int moved = GraphUtils.TryAcceptOnce(entry.backInvWindow, candidate);
                    if (moved == 0 && candidate.parentInventory != entry.invElement)
                    { tradeItem = candidate; break; }
                }
                Require(tradeItem != null, c.Name + ": No movable item for counter/trade");
                // The seller's list is the store's non-owned stock. Flip the test
                // item's ownership tag so the real BuildSelling path produces rows.
                tradeItem.DisableTag("IS_OWNED_TAG");
                yield return OfflineTouchSmoke.Toolbar("Counter");
                Require(focus.Current == PortPhoneFocus.View.Counter, c.Name + ": Counter did not open");
                yield return Capture(output, "phone-" + c.Name + "-counter");
                yield return OfflineTouchSmoke.Toolbar("Overview");
                // Reuse production seller logic, with unsaved test client/items.
                var store = PlayerStore.Instance;
                var client = StoreClientListStory.CreateFoodSellerStory();
                store.currentClientInstance = StoreClientInstance.CreateClientInstance(client);
                client.isIntroduced = true;
                NegociationUIManager.Instance.OpenUI();
                yield return new WaitForSecondsRealtime(1);
                Require(focus.Current == PortPhoneFocus.View.Trade, c.Name + ": Opening trade did not focus on phone");
                var frame = UnityEngine.Object.FindObjectOfType<NegotiationTabletFrame>();
                Require(frame.scroll.name == "Phone trade list", c.Name + ": Trade list not adapted");
                yield return Capture(output, "phone-" + c.Name + "-trade");
                NegociationUIManager.Instance.CloseUI();
                yield return new WaitForSecondsRealtime(1);
                tradeItem.EnableTag("IS_OWNED_TAG");
                int returned = GraphUtils.TryAcceptOnce(entry.invWindow, tradeItem);
                Require(returned == 0 && tradeItem.parentInventory == entry.invElement,
                    c.Name + ": Could not restore counter fixture");
                foreach (var control in PortTouchControl.Controls.Where(c => c.isActiveAndEnabled))
                {
                    var rect = control.transform as RectTransform;
                    Vector2 center = OfflineTouchSmoke.Center(rect);
                    Require(PortScreen.SafeArea.Contains(center), c.Name + ": Toolbar outside safe area");
                    Require(rect.rect.height / PortScreen.PixelsPerPoint >= 44, c.Name + ": Toolbar below 44pt");
                }
                results.Add(new JObject { ["case"] = c.Name, ["width"] = c.Width, ["height"] = c.Height, ["scale"] = c.Scale,
                    ["phoneIdiom"] = c.PhoneIdiom, ["safeArea"] = PortScreen.SafeArea.ToString(), ["compact"] = true,
                    ["inventoryRaycast"] = true, ["toolbar44pt"] = true });
                // Live fold/resize must restore shared panels and change mode.
                PortScreen.PreviewPhoneIdiom = false;
                Screen.SetResolution(1440, 1080, false); PortScreen.PreviewScale = 1;
                PortScreen.PreviewSafeArea = null;
                yield return new WaitForSecondsRealtime(2);
                Require(!PortScreen.Compact && focus.Current == PortPhoneFocus.View.Overview, c.Name + ": Expanded viewport kept compact workspace");
                Require(frame.scroll.name != "Phone trade list" && entry.invWindow.rectTransform.parent == homeParent, c.Name + ": Expanded viewport did not restore live UI");
                yield return Capture(output, "expanded-after-" + c.Name);
                yield return new WaitForSecondsRealtime(1);
            }
            File.WriteAllText(Path.Combine(output, "phone-layout.json"), results.ToString());
            PortScreen.PreviewScale = 0; PortScreen.PreviewSafeArea = null; PortScreen.PreviewPhoneIdiom = false;
        }
        private static IEnumerator Capture(string output, string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(output, name + ".png"));
            yield return new WaitForSecondsRealtime(.3f);
        }
    }
}
#endif
