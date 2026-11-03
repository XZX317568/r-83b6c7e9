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
    internal static class OfflineBargainSmoke
    {
        public static IEnumerator Run(string output)
        {
            OfflineSaveSmoke.RequireDomain();
            // An explicit unsaved layout fixture: do not advance the player's
            // story to day eight merely to exercise the unlocked bargain panel.
            var store = PlayerStore.Instance;
            StoreUIManager.Instance.CloseAllUI();
            store.isBargainIntroduced = true;
            var client = StoreClientListStory.CreateFoodSellerStory();
            store.currentClientInstance = StoreClientInstance.CreateClientInstance(client);
            var report = new JArray();
            var sizes = new[] { new Vector2Int(1920, 1080), new Vector2Int(1440, 1080),
                new Vector2Int(1440, 1080), new Vector2Int(1440, 1080), new Vector2Int(1440, 1080), new Vector2Int(1920, 1080) };
            for (int sample = 0; sample < sizes.Length; sample++)
            {
                var size = sizes[sample];
                Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(2);
                NegociationUIManager.Instance.OpenUI();
                var tablet = UnityEngine.Object.FindObjectOfType<NegotiationTabletFrame>();
                if (!tablet.bargainButton.IsActive() || !tablet.bargainButton.IsInteractable())
                    throw new Exception("Unlocked bargain button is unavailable in production UI");
                if (sample == 0) tablet.bargainButton.onClick.Invoke();
                if (sample >= 2 && sample <= 4) tablet.resizeButton.onClick.Invoke();
                yield return new WaitForSecondsRealtime(1);
                var frame = UnityEngine.Object.FindObjectOfType<BargainPanelFrame>();
                if (frame == null || !frame.footer.gameObject.activeInHierarchy)
                    throw new Exception("Bargain footer did not become visible for the seller");
                var icon = frame.footer.GetComponentsInChildren<Image>().Single(i => i.name == "Info" && i.transform.parent == frame.footer);
                float expectedX = (314f + Mathf.Ceil(frame.repHeader.preferredWidth)) * 0.5f + 8f;
                if (Mathf.Abs(icon.rectTransform.anchoredPosition.x - expectedX) > 0.5f)
                    throw new Exception("Bargain reputation info icon is not aligned to rendered header");
                var corners = new Vector3[4];
                frame.panel.GetWorldCorners(corners);
                var canvas = frame.GetComponentInParent<Canvas>();
                var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                var points = corners.Select(c => RectTransformUtility.WorldToScreenPoint(camera, c)).ToList();
                tablet.panel.GetWorldCorners(corners);
                points.AddRange(corners.Select(c => RectTransformUtility.WorldToScreenPoint(camera, c)));
                var viewport = camera == null ? new Rect(0, 0, Screen.width, Screen.height) : camera.pixelRect;
                bool fits = points.All(p => p.x >= viewport.xMin - 1 && p.y >= viewport.yMin - 1 && p.x <= viewport.xMax + 1 && p.y <= viewport.yMax + 1);
                report.Add(new JObject { ["sample"] = sample, ["scale"] = tablet.transform.localScale.x,
                    ["width"] = Screen.width, ["height"] = Screen.height,
                    ["header"] = frame.repHeader.text, ["headerWidth"] = frame.repHeader.preferredWidth,
                    ["infoX"] = icon.rectTransform.anchoredPosition.x, ["fitsScreen"] = fits,
                    ["minX"] = points.Min(p => p.x), ["maxX"] = points.Max(p => p.x),
                    ["minY"] = points.Min(p => p.y), ["maxY"] = points.Max(p => p.y) });
                File.WriteAllText(Path.Combine(output, "bargain-layout.json"), report.ToString());
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "bargain-" + sample + "-" + size.x + ".png"));
                yield return new WaitForSecondsRealtime(1);
            }
            UnityEngine.Object.FindObjectOfType<NegotiationTabletFrame>().bargainButton.onClick.Invoke();
            if (BargainUIManager.Instance.IsOpen) throw new Exception("Bargain toggle failed to close");
            NegociationUIManager.Instance.CloseUI();
            if (report.Any(r => !(bool)r["fitsScreen"]))
                throw new Exception("Bargain panel extends outside the screen; inspect layout evidence");
        }
    }
}
#endif
