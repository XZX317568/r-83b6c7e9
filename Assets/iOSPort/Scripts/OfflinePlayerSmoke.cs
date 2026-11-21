#if PORT_OFFLINE_DESKTOP
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Newtonsoft.Json.Linq;

namespace ProbablyStolen.Port
{
    // Opt-in observer in the actual Windows smoke player, not a replacement scene.
    internal sealed class OfflinePlayerSmoke : MonoBehaviour
    {
        [Serializable] private class Evidence
        {
            public string unity, scene, company, product, savePath, stage;
            public bool offline, steamInitialized, analyticsInitialized, touchMode, touchBridgeRunning;
            public int loadedMods, guardedMethods, errorCount;
            public string[] hotReloadAssemblies, errors, warnings;
        }

        private readonly List<string> errors = new List<string>();
        private readonly List<string> warnings = new List<string>();
        private int errorCount;
        private string output;
        private string stage = "startup";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (!Environment.GetCommandLineArgs().Contains("-port-smoke-report")) return;
            var probe = new GameObject("OfflinePlayerSmoke").AddComponent<OfflinePlayerSmoke>();
            DontDestroyOnLoad(probe.gameObject);
        }

        private void Awake()
        {
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-notice"))
            {
                OfflineSaveSmoke.RequireDomain();
                ES3.DeleteKey(PortNoticeUI.AcceptedKey);
            }
            output = Path.Combine(Application.persistentDataPath, "PortSmoke");
            System.IO.Directory.CreateDirectory(output);
            Application.logMessageReceived += OnLog;
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errorCount++;
                string detail = message + "\n" + stack;
                if (errors.Count < 100 && !errors.Contains(detail)) errors.Add(detail);
            }
            if (type == LogType.Warning && warnings.Count < 100 && !warnings.Contains(message)) warnings.Add(message);
        }

        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(15);
            WriteEvidence();
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "menu.png"));
            var args = Environment.GetCommandLineArgs();
            if (args.Contains("-port-smoke-new-game") || args.Contains("-port-smoke-load") || args.Contains("-port-smoke-load-history"))
            {
                var flow = args.Contains("-port-smoke-new-game") ? NewGameFlow() : LoadFlow(args.Contains("-port-smoke-load-history"));
                // Flatten nested flows here so a failed sub-flow is recorded and
                // terminates the player instead of leaving a hung coroutine.
                var flows = new Stack<IEnumerator>();
                flows.Push(flow);
                while (flows.Count > 0)
                {
                    bool next;
                    var current = flows.Peek();
                    try { next = current.MoveNext(); }
                    catch (Exception e) { errors.Add(e.ToString()); WriteEvidence(); Application.Quit(1); yield break; }
                    if (!next) { flows.Pop(); continue; }
                    if (current.Current is IEnumerator nested) flows.Push(nested);
                    else yield return current.Current;
                }
                WriteEvidence();
                Application.Quit(errors.Count == 0 ? 0 : 1);
            }
        }

        private IEnumerator NewGameFlow()
        {
            bool touchDay = Environment.GetCommandLineArgs().Contains("-port-smoke-touch-day");
            bool touch = touchDay || Environment.GetCommandLineArgs().Contains("-port-smoke-touch");
            if (touchDay)
            {
                Screen.SetResolution(1440, 1080, false);
                yield return new WaitForSecondsRealtime(2);
            }
            var menu = MainMenuUIController.Instance;
            if (menu == null) throw new Exception("Menu controller did not initialize");
            if (menu.welcomePanel.activeSelf) menu.CloseWelcomePanel();
            yield return null;
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-notice-restart"))
            {
                if (!PortNoticeUI.IsAccepted || PortNoticeUI.IsOpen) throw new Exception("Accepted port notice repeated after restart");
                stage = "notice-restart-verified";
                yield break;
            }
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-notice")) yield return NoticeFlow(menu);
            menu.OnLocaleChanged(0);
            yield return new WaitForSecondsRealtime(3);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "menu-en.png"));
            yield return new WaitForSecondsRealtime(1);
            menu.OnLocaleChanged(1);
            yield return new WaitForSecondsRealtime(3);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "menu-zh.png"));
            yield return new WaitForSecondsRealtime(1);
            stage = "specialization";
            if (touch) yield return OfflineTouchSmoke.Tap(OfflineTouchSmoke.ButtonForMethod("OnNewGameClick"));
            else menu.OnNewGameClick();
            yield return new WaitForSecondsRealtime(2);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "specialization.png"));
            yield return new WaitForSecondsRealtime(1);
            if (touch) yield return OfflineTouchSmoke.Tap(FindObjectOfType<NewGameSpecializationFrame>().continueButton);
            else ClickFrame<NewGameSpecializationFrame>();
            yield return new WaitForSecondsRealtime(1);
            if (menu.confirmPanelUIManager.panel.activeSelf)
            {
                if (touch) yield return OfflineTouchSmoke.Tap(menu.confirmPanelUIManager.yesTMP.GetComponentInParent<Button>());
                else menu.confirmPanelUIManager.OnYesClick();
            }
            stage = "perks";
            yield return new WaitForSecondsRealtime(2);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "perks.png"));
            yield return new WaitForSecondsRealtime(1);
            if (touch) yield return OfflineTouchSmoke.Tap(FindObjectOfType<NewGamePerksFrame>().continueButton);
            else ClickFrame<NewGamePerksFrame>();
            stage = "difficulty";
            yield return new WaitForSecondsRealtime(2);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "difficulty.png"));
            yield return new WaitForSecondsRealtime(1);
            if (touch) yield return OfflineTouchSmoke.Tap(FindObjectOfType<NewGameDifficultyFrame>().continueButton);
            else ClickFrame<NewGameDifficultyFrame>();
            stage = "loading-game";
            float deadline = Time.realtimeSinceStartup + 45;
            while (SceneManager.GetActiveScene().name != "InventoryScene" && Time.realtimeSinceStartup < deadline) yield return null;
            if (SceneManager.GetActiveScene().name != "InventoryScene") throw new Exception("New game failed to load InventoryScene");
            yield return new WaitForSecondsRealtime(20);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "new-game.png"));
            yield return new WaitForSecondsRealtime(2);
            if (errors.Count != 0 || PlayerStore.Instance == null || PlayerStore.Instance.saveSlotId < 0 ||
                EmporiumEntry.Instance.invElement == null || RenderHandler.current.outside == null)
                throw new Exception("Game scene did not complete initialization; inspect runtime errors and screenshot.");
            stage = "new-game-initialized";
            ValidateLoot();
            if (StoreUIManager.Instance.controlHintOverlay.activeSelf) StoreUIManager.Instance.ToggleControlHintOverlay();
            yield return new WaitForSecondsRealtime(2);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "game-without-overlay.png"));
            if (touch && !touchDay)
            {
                stage = "touch-production";
                yield return OfflineTouchSmoke.Game(output);
                stage = "touch-production-verified";
            }
            if (touchDay || Environment.GetCommandLineArgs().Contains("-port-smoke-day"))
            {
                stage = "business-day";
                yield return OfflineBusinessDaySmoke.Run(output, touchDay);
                stage = touchDay ? "touch-day-saved" : "business-day-saved";
            }
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-save"))
            {
                OfflineSaveSmoke.PrepareFixture();
                yield return new WaitForSecondsRealtime(2);
                OfflineSaveSmoke.SaveExpected(output, "save-history-expected");
                yield return new WaitForSecondsRealtime(2);
                PlayerStore.Instance.playerCash += 29;
                OfflineSaveSmoke.SaveExpected(output, "save-latest-expected");
                if (SaveFiles.LoadHistory(PlayerStore.Instance.saveSlotId).Count == 0)
                    throw new Exception("Production save history was not created");
                stage = "saved-awaiting-fresh-process";
            }
            yield return new WaitForSecondsRealtime(2);
        }

        private IEnumerator NoticeFlow(MainMenuUIController menu)
        {
            Screen.SetResolution(1440, 1080, false);
            yield return new WaitForSecondsRealtime(2);
            yield return new WaitForSecondsRealtime(1);
            if (!PortNoticeUI.IsOpen || PortNoticeUI.IsAccepted) throw new Exception("First-launch notice did not appear");
            foreach (int locale in new[] { 0, 1 })
            {
                menu.OnLocaleChanged(locale);
                yield return new WaitForSecondsRealtime(2);
                var root = GameObject.Find("PortNotice");
                var texts = root.GetComponentsInChildren<TMPro.TextMeshProUGUI>();
                if (!texts.Any(t => t.text.Contains("l3123109756@gmail.com")) || !texts.Any(t => t.text.Contains("海森堡")))
                    throw new Exception("Notice contact/credit is missing");
                var corners = new Vector3[4];
                foreach (var text in texts)
                {
                    if (text.rectTransform.rect.height + 1 < text.preferredHeight) throw new Exception("Notice text is clipped: " + text.name);
                    text.rectTransform.GetWorldCorners(corners);
                    var canvas = text.GetComponentInParent<Canvas>().rootCanvas;
                    foreach (var corner in corners)
                    {
                        var point = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, corner);
                        if (point.y < 0 || point.y > Screen.height || point.x < 0 || point.x > Screen.width)
                            throw new Exception("Notice text is outside screen: " + text.name);
                    }
                }
                string language = locale == 0 ? "en" : "zh";
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "notice-" + language + ".png"));
                File.WriteAllText(Path.Combine(output, "notice-" + language + ".json"), new JObject {
                    ["locale"] = language, ["firstLaunch"] = true,
                    ["text"] = string.Join("\n", texts.Select(t => t.text)), ["screen"] = Screen.width + "x" + Screen.height
                }.ToString());
                yield return new WaitForSecondsRealtime(1);
            }
            var noticeButton = GameObject.Find("PortNotice").GetComponentInChildren<Button>();
            var noticePoint = OfflineTouchSmoke.Center((RectTransform)noticeButton.transform);
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            var events = UnityEngine.EventSystems.EventSystem.current;
            events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) { position = noticePoint }, hits);
            File.WriteAllText(Path.Combine(output, "notice-touch.json"), new JObject {
                ["focused"] = Application.isFocused, ["point"] = noticePoint.ToString(),
                ["module"] = events.currentInputModule?.GetType().FullName,
                ["hits"] = new JArray(hits.Select(h => new JObject {
                    ["name"] = h.gameObject.name, ["module"] = h.module.name,
                    ["depth"] = h.depth, ["distance"] = h.distance,
                    ["camera"] = h.module.eventCamera?.name
                })),
                ["canvases"] = new JArray(FindObjectsOfType<Canvas>().Select(c => new JObject {
                    ["name"] = c.name, ["mode"] = c.renderMode.ToString(),
                    ["camera"] = c.worldCamera?.name, ["order"] = c.sortingOrder
                }))
            }.ToString());
            yield return OfflineTouchSmoke.Tap(noticeButton);
            if (PortNoticeUI.IsOpen || !PortNoticeUI.IsAccepted) throw new Exception("Touch did not acknowledge and persist notice");
            PortNoticeUI.ShowIfNeeded(menu.welcomePanel.transform.parent);
            if (PortNoticeUI.IsOpen) throw new Exception("Acknowledged notice repeated");
            yield return OfflineTouchSmoke.Tap(OfflineTouchSmoke.ButtonForMethod("OpenCreditPanel"));
            yield return new WaitForSecondsRealtime(.5f);
            var credits = FindObjectOfType<CreditsFrame>();
            if (!CreditsUI.IsOpen || !credits.content.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Any(t => t.text.Contains("Bei Ning Pan")) ||
                credits.content.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Any(t => t.name.StartsWith("Port", StringComparison.Ordinal)))
                throw new Exception("Original credits were altered");
            yield return OfflineTouchSmoke.Tap(credits.backButton);
            if (CreditsUI.IsOpen) throw new Exception("Original credits failed to close");
            yield return new WaitForSecondsRealtime(.5f);
        }

        private IEnumerator LoadFlow(bool history)
        {
            bool touchDay = Environment.GetCommandLineArgs().Contains("-port-smoke-touch-day");
            bool businessDay = Environment.GetCommandLineArgs().Contains("-port-smoke-day");
            // The phone-layout stage owns in-game touch, not the menu rail. The full
            // touch-day stage keeps the real load-button path; this avoids the known
            // intermittent injected-click race masking phone layout results.
            bool phone = Environment.GetCommandLineArgs().Contains("-port-smoke-phone");
            string name = touchDay ? "touch-day-expected" : businessDay ? "business-day-expected" : history ? "save-history-expected" : "save-latest-expected";
            var expected = JObject.Parse(File.ReadAllText(Path.Combine(output, name + ".json")));
            int slot = (int)expected["slot"];
            var menu = MainMenuUIController.Instance;
            if (menu.welcomePanel.activeSelf) menu.CloseWelcomePanel();
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-workshop"))
            {
                stage = "workshop-menu";
                yield return OfflineWorkshopSmoke.Menu(output, Environment.GetCommandLineArgs().Contains("-port-smoke-workshop-restart"));
            }
            var slots = SaveUIManager.GetOrderedSlotIds();
            if (!slots.Contains(slot))
                throw new Exception("Expected smoke slot is missing; refusing to load a different save");
            stage = "load-ui";
            if (touchDay && !phone) yield return OfflineTouchSmoke.Tap(OfflineTouchSmoke.ButtonForMethod("OnLoadGameClick"));
            else menu.OnLoadGameClick();
            yield return new WaitForSecondsRealtime(2);
            var frame = FindObjectOfType<LoadGameFrame>();
            // The list is virtualized. Scroll the real view and read its bound slot
            // identity; never change save dates or assume the newest row is ours.
            var boundPlate = typeof(LoadGameUI).GetMethod("BoundPlate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            object plate = null;
            for (int step = 0; step <= 100; step++)
            {
                frame.scroll.verticalNormalizedPosition = 1f - step / 100f;
                yield return null;
                plate = boundPlate.Invoke(null, new object[] { slot });
                if (plate != null) break;
            }
            if (plate == null) throw new Exception("Expected slot not bound after scrolling production load view");
            var root = (RectTransform)plate.GetType().GetField("root").GetValue(plate);
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-touch-text"))
                yield return OfflineTouchSmoke.RenameText(root, slot, output);
            if (history && !root.GetComponentsInChildren<Button>().Any(b => b.name == "Load"))
            {
                root.GetComponentsInChildren<WildNetworkSlot>().Single(s => s.id == "plate").onClick("plate");
                yield return null;
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(output, history ? "load-history-ui.png" : "load-latest-ui.png"));
            yield return new WaitForSecondsRealtime(1);
            var buttons = root.GetComponentsInChildren<Button>();
            var button = buttons.Where(b => b.name == (history ? "Load" : "LoadLatest") && b.IsActive() && b.IsInteractable())
                .OrderByDescending(b => b.transform.position.y).FirstOrDefault();
            if (button == null) throw new Exception("No interactable production load button");
            if (touchDay && !phone) yield return OfflineTouchSmoke.Tap(button);
            else button.onClick.Invoke();
            float deadline = Time.realtimeSinceStartup + 45;
            while (SceneManager.GetActiveScene().name != "InventoryScene" && Time.realtimeSinceStartup < deadline) yield return null;
            if (SceneManager.GetActiveScene().name != "InventoryScene") throw new Exception("Load UI did not enter game");
            yield return new WaitForSecondsRealtime(20);
            OfflineSaveSmoke.Verify(output, name);
            ValidateLoot();
            ScreenCapture.CaptureScreenshot(Path.Combine(output, history ? "loaded-history.png" : "loaded-latest.png"));
            yield return new WaitForSecondsRealtime(2);
            stage = touchDay ? "touch-day-restart-verified" : businessDay ? "business-day-restart-verified" : history ? "history-restart-verified" : "latest-restart-verified";
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-touch-text")) stage = "touch-text-verified";
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-touch-choices"))
            {
                stage = "touch-choices";
                yield return OfflineTouchSmoke.Choices(output);
                stage = "touch-choices-verified";
            }
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-control-hints"))
            {
                stage = "control-hints";
                yield return OfflineTouchSmoke.Hints(output, touchDay);
                stage = "control-hints-verified";
            }
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-touch-grid"))
            {
                stage = "touch-grid";
                yield return OfflineTouchSmoke.GridScroll(output);
                stage = "touch-grid-verified";
            }
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-touch-panels"))
            {
                stage = "touch-panels";
                yield return OfflineTouchSmoke.Panels(output);
                stage = "touch-panels-verified";
            }
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-bargain"))
            {
                stage = "bargain-layout";
                yield return OfflineBargainSmoke.Run(output);
                stage = "bargain-layout-verified";
            }
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-workshop"))
            {
                stage = "workshop-production";
                yield return OfflineWorkshopSmoke.Game(output, Environment.GetCommandLineArgs().Contains("-port-smoke-workshop-restart"));
                stage = "workshop-production-verified";
            }
            if (Environment.GetCommandLineArgs().Contains("-port-smoke-phone"))
            {
                stage = "phone-layout";
                yield return OfflinePhoneSmoke.Run(output);
                stage = "phone-layout-verified";
            }
        }

        private void ValidateLoot()
        {
            var rows = new JArray();
            foreach (var id in LootRegistry.TableIds)
            {
                var entries = LootRegistry.GetTableEntries(id);
                var roll = LootRegistry.Roll(id);
                if (entries.Count == 0 || !entries.Any(e => e.id == roll)) throw new Exception("Empty production loot table: " + id);
                rows.Add(new JObject { ["kind"] = "table", ["id"] = id, ["entries"] = entries.Count, ["sample"] = roll });
            }
            foreach (var id in LootRegistry.GroupIds)
            {
                var entries = LootRegistry.GetGroupEntries(id);
                var roll = LootRegistry.RollGroup(id);
                if (entries.Count == 0 || string.IsNullOrEmpty(roll)) throw new Exception("Empty production loot group: " + id);
                rows.Add(new JObject { ["kind"] = "group", ["id"] = id, ["entries"] = entries.Count, ["sample"] = roll });
            }
            if (rows.Count != 15) throw new Exception("Production loot inventory differs from original 15 lists");
            File.WriteAllText(Path.Combine(output, "loot-runtime.json"), rows.ToString());
        }

        private static void ClickFrame<T>() where T : NewGamePanelFrame
        {
            var frame = FindObjectOfType<T>();
            if (frame == null || !frame.continueButton.IsActive() || !frame.continueButton.IsInteractable())
                throw new Exception("Expected an interactable continue button on " + typeof(T).Name);
            // Exercise the listeners attached by production UI, not a duplicate game setup.
            frame.continueButton.onClick.Invoke();
        }

        private void WriteEvidence()
        {
            var evidence = new Evidence {
                unity = Application.unityVersion, scene = SceneManager.GetActiveScene().name, stage = stage,
                company = Application.companyName, product = Application.productName,
                savePath = Application.persistentDataPath, offline = PortPlatform.Offline,
                touchMode = PortInput.TouchMode, touchBridgeRunning = TouchInputBridge.IsRunning,
                steamInitialized = SteamManager.Initialized, analyticsInitialized = EmporiumAnalytics.isAnalyticsInitialized,
                loadedMods = ModLoader.Mods.Count, guardedMethods = ModSteamGuard.GuardedCount,
                hotReloadAssemblies = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name)
                    .Where(n => n.StartsWith("SingularityGroup.HotReload", StringComparison.Ordinal)).ToArray(),
                errors = errors.ToArray(), warnings = warnings.ToArray(), errorCount = errorCount
            };
            File.WriteAllText(Path.Combine(output, "runtime.json"), JsonUtility.ToJson(evidence, true));
        }

        private void OnApplicationQuit() { WriteEvidence(); }
        private void OnDestroy() { Application.logMessageReceived -= OnLog; }
    }
}
#endif
