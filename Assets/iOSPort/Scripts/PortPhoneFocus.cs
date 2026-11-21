using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyStolen.Port
{
    // Reuse the live inventory/panel objects: their listeners and game rules stay
    // authoritative. Every transform is restored before leaving the workspace.
    [DefaultExecutionOrder(11000)]
    public sealed class PortPhoneFocus : MonoBehaviour
    {
        private sealed class Home
        {
            internal RectTransform Rect;
            internal Transform Parent;
            internal int Sibling;
            internal Vector2 Min, Max, Pivot, Size, Position;
            internal Vector3 Scale;
            internal Home(RectTransform rect)
            {
                Rect = rect; Parent = rect.parent; Sibling = rect.GetSiblingIndex();
                Min = rect.anchorMin; Max = rect.anchorMax; Pivot = rect.pivot;
                Size = rect.sizeDelta; Position = rect.anchoredPosition; Scale = rect.localScale;
            }
            internal void Restore()
            {
                if (Rect == null) return;
                if (Parent == null) { Object.Destroy(Rect.gameObject); return; }
                Rect.SetParent(Parent, false); Rect.SetSiblingIndex(Sibling);
                Rect.anchorMin = Min; Rect.anchorMax = Max; Rect.pivot = Pivot;
                Rect.sizeDelta = Size; Rect.anchoredPosition = Position; Rect.localScale = Scale;
            }
        }
        private sealed class Panel
        {
            internal RectTransform Rect;
            internal float Width, Height;
        }
        public enum View { Overview, Inventory, Counter, Trade }
        public static PortPhoneFocus Instance { get; private set; }
        public View Current { get; private set; }
        public Rect Workspace { get; private set; }
        private readonly List<Home> homes = new List<Home>();
        private readonly List<Panel> panels = new List<Panel>();
        private Canvas canvas;
        private RectTransform viewport, surface;
        private Vector2 pan;
        private float zoom = 1;
        private NegotiationTabletFrame trade;
        private PixelWindow frontCounter, backCounter;
        private GameGridInventory frontCounterGrid, backCounterGrid;
        private float frontCounterTransparency, backCounterTransparency;
        private float frontCounterGridTransparency, backCounterGridTransparency;
        private bool counterTransparencyChanged;
        private ScrollRect originalScroll, readingScroll;
        private RectTransform readingContent;
        private bool releasedDragHandler;
        private UIDragHandler tradeDragger;
        private CanvasGroup tradeGroup;
        private float tradeAlpha;
        private bool tradeRaycasts;
        private bool tradeWasOpen;
        private int layoutWidth, layoutHeight;
        private Rect lastSafe;
        private bool lastCompact;

        private void Awake() { Instance = this; }
        private void OnDestroy() { Close(); if (Instance == this) Instance = null; }
        private void Build()
        {
            var go = new GameObject("Phone workspace", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(PortTouchCanvas));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Below game tooltips and modal windows, above the store.
            canvas.sortingOrder = -101;
            viewport = new GameObject("Workspace viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D)).transform as RectTransform;
            viewport.SetParent(go.transform, false);
            viewport.GetComponent<Image>().color = new Color(.09f, .085f, .12f, .98f);
            surface = new GameObject("Workspace content", typeof(RectTransform)).transform as RectTransform;
            surface.SetParent(viewport, false);
        }
        public void Show(View view)
        {
            if (view == View.Overview) { Close(); return; }
            if (EmporiumEntry.Instance == null || !PortScreen.Compact) return;
            if (Current == view) { Close(); return; }
            Close();
            if (canvas == null) Build();
            canvas.gameObject.SetActive(true);
            Current = view; pan = Vector2.zero; zoom = 1;
            if (view == View.Inventory) AddGrid(EmporiumEntry.Instance.invWindow);
            else if (view == View.Counter)
            {
                frontCounter = EmporiumEntry.Instance.frontInvWindow;
                backCounter = EmporiumEntry.Instance.backInvWindow;
                frontCounterGrid = EmporiumEntry.Instance.frontInvinvElement;
                backCounterGrid = EmporiumEntry.Instance.backInvinvElement;
                frontCounterTransparency = frontCounter.transparencyAmount;
                backCounterTransparency = backCounter.transparencyAmount;
                frontCounterGridTransparency = frontCounterGrid.transparency;
                backCounterGridTransparency = backCounterGrid.transparency;
                // Counter windows are nearly transparent over the store. On the
                // phone workspace that erases their grid, so show them opaque.
                frontCounter.SetTransparency(0f);
                backCounter.SetTransparency(0f);
                frontCounterGrid.SetTransparency(0f);
                backCounterGrid.SetTransparency(0f);
                counterTransparencyChanged = true;
                AddGrid(frontCounter);
                AddGrid(backCounter);
            }
            else
            {
                var manager = NegociationUIManager.Instance;
                // The tab is an adapter, not an opener. Opening a tablet without a
                // live client would create an empty trade screen.
                if (manager == null || !manager.IsOpen) { Close(); return; }
                trade = manager.uiObject.GetComponent<NegotiationTabletFrame>();
                if (trade == null) { Close(); return; }
                BuildTrade();
            }
            Layout();
        }
        private void Remember(RectTransform rect, Transform parent)
        {
            homes.Add(new Home(rect)); rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
        }
        private void AddGrid(PixelWindow window)
        {
            if (window == null || !window.IsVisible()) return;
            Remember(window.rectTransform, surface);
            // RectTransform may still be zero before the window's first layout;
            // PixelWindow's pixel size is authoritative and available immediately.
            panels.Add(new Panel { Rect = window.rectTransform, Width = window.widthPixels, Height = window.heightPixels });
        }
        private void BuildTrade()
        {
            // The portrait tablet's live pieces become a landscape reading view.
            // Headers/footer/actions stay visible; both restrictions and rows scroll.
            originalScroll = trade.scroll;
            tradeDragger = trade.GetComponent<UIDragHandler>();
            releasedDragHandler = tradeDragger != null && tradeDragger.enabled;
            if (releasedDragHandler) tradeDragger.enabled = false;
            tradeGroup = trade.GetComponent<CanvasGroup>();
            if (tradeGroup == null) tradeGroup = trade.gameObject.AddComponent<CanvasGroup>();
            tradeAlpha = tradeGroup.alpha; tradeRaycasts = tradeGroup.blocksRaycasts;
            tradeGroup.alpha = 0; tradeGroup.blocksRaycasts = false;
            var scrollGo = new GameObject("Phone trade list", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(surface, false);
            scrollGo.GetComponent<Image>().color = new Color(.80f, .77f, .65f, 1);
            readingScroll = scrollGo.GetComponent<ScrollRect>();
            readingScroll.horizontal = false; readingScroll.movementType = ScrollRect.MovementType.Clamped;
            readingScroll.viewport = scrollGo.transform as RectTransform;
            readingContent = new GameObject("Reading content", typeof(RectTransform)).transform as RectTransform;
            readingContent.SetParent(scrollGo.transform, false);
            readingScroll.content = readingContent;
            Remember(trade.infoHost, readingContent);
            Remember(trade.content, readingContent);
            Remember(trade.clientName.rectTransform, surface);
            Remember(trade.sectionHeader.rectTransform, surface);
            Remember(trade.footer, surface);
            Remember(trade.buttonHost, surface);
            Remember(trade.confirmRoot.transform as RectTransform, surface);
            // Remember descendants changed by the compact confirmation layout too.
            homes.Add(new Home(trade.confirmText.rectTransform));
            homes.Add(new Home(trade.confirmButtonHost));
            trade.scroll = readingScroll;
        }
        public void Close()
        {
            if (trade != null) trade.scroll = originalScroll;
            // Reverse order restores child relationships before their former roots.
            for (int i = homes.Count - 1; i >= 0; i--) homes[i].Restore();
            homes.Clear(); panels.Clear();
            if (counterTransparencyChanged)
            {
                frontCounter?.SetTransparency(frontCounterTransparency);
                backCounter?.SetTransparency(backCounterTransparency);
                frontCounterGrid?.SetTransparency(frontCounterGridTransparency);
                backCounterGrid?.SetTransparency(backCounterGridTransparency);
                counterTransparencyChanged = false;
            }
            frontCounter = null; backCounter = null; frontCounterGrid = null; backCounterGrid = null;
            if (releasedDragHandler && tradeDragger != null) tradeDragger.enabled = true;
            releasedDragHandler = false; tradeDragger = null;
            if (tradeGroup != null) { tradeGroup.alpha = tradeAlpha; tradeGroup.blocksRaycasts = tradeRaycasts; }
            tradeGroup = null;
            if (readingScroll != null) Destroy(readingScroll.gameObject);
            readingScroll = null; readingContent = null; originalScroll = null; trade = null;
            Current = View.Overview;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }
        public void Gesture(Vector2 screenDelta, float pinch)
        {
            if (Current == View.Overview || Current == View.Trade) return;
            pan += screenDelta;
            zoom = Mathf.Clamp(zoom * Mathf.Exp(pinch / 240f), 1, 2);
        }
        private void LateUpdate()
        {
            bool compact = PortScreen.Compact;
            bool open = NegociationUIManager.Instance != null && NegociationUIManager.Instance.IsOpen;
            if (!compact || EmporiumEntry.Instance == null) Close();
            else if (open && !tradeWasOpen && Current == View.Overview) Show(View.Trade);
            else if (Current == View.Trade && !open) Close();
            tradeWasOpen = open;
            if (layoutWidth != Screen.width || layoutHeight != Screen.height || lastSafe != PortScreen.SafeArea || lastCompact != compact)
            {
                layoutWidth = Screen.width; layoutHeight = Screen.height; lastSafe = PortScreen.SafeArea; lastCompact = compact;
                pan = Vector2.zero;
                TouchInputBridge.ResetState();
            }
            if (Current != View.Overview) Layout();
        }
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
        private void Layout()
        {
            float p = PortScreen.PixelsPerPoint;
            Rect safe = PortScreen.SafeArea;
            // Trade is a modal negotiation; keep it above the store tablet's own
            // home/status window while the toolbar and tooltips keep their layers.
            canvas.sortingOrder = Current == View.Trade ? 1000 : -101;
            Workspace = new Rect(safe.x + 8 * p, safe.y + 60 * p, safe.width - 16 * p, safe.height - 68 * p);
            Place(viewport, Workspace.x, Screen.height - Workspace.yMax, Workspace.width, Workspace.height);
            viewport.GetComponent<Image>().color = Current == View.Trade
                ? new Color(.80f, .77f, .65f, 1)
                : Current == View.Counter
                    ? new Color(.22f, .20f, .22f, .98f)
                    : new Color(.09f, .085f, .12f, .98f);
            if (Current == View.Trade) { LayoutTrade(p); return; }
            float width = 0, height = 0;
            foreach (var panel in panels)
            {
                width = Mathf.Max(width, panel.Width);
                height += panel.Height + 20;
            }
            if (panels.Count == 0) { Close(); return; }
            height -= 20;
            float fit = Mathf.Min(Workspace.width / width, Workspace.height / height);
            float factor = Mathf.Min(2.2f * p, fit) * zoom;
            // Start with the whole panel visible; pinch zooms in for detail.
            float limitX = Mathf.Max(0, (width * factor - Workspace.width) / 2);
            float limitY = Mathf.Max(0, (height * factor - Workspace.height) / 2);
            pan.x = Mathf.Clamp(pan.x, -limitX, limitX); pan.y = Mathf.Clamp(pan.y, -limitY, limitY);
            Place(surface, (Workspace.width - width * factor) / 2 + pan.x,
                (Workspace.height - height * factor) / 2 - pan.y, width, height);
            surface.localScale = new Vector3(factor, factor, 1);
            float top = 0;
            foreach (var panel in panels)
            {
                Place(panel.Rect, (width - panel.Width) / 2, top, panel.Width, panel.Height);
                top += panel.Height + 20;
            }
        }
        private void LayoutTrade(float p)
        {
            if (trade == null) { Close(); return; }
            float factor = Mathf.Min(p, Workspace.width / 562);
            float h = Workspace.height / factor;
            Place(surface, (Workspace.width - 562 * factor) / 2, 0, 562, h);
            surface.localScale = new Vector3(factor, factor, 1);
            Place(trade.clientName.rectTransform, 12, 0, 270, 30);
            Place(trade.sectionHeader.rectTransform, 292, 0, 258, 30);
            Place(readingScroll.transform as RectTransform, 16, 34, 530, Mathf.Max(44, h - 34 - 70 - 56));
            float info = trade.infoHost.gameObject.activeSelf ? trade.infoHost.rect.height + 12 : 0;
            // The list's ContentSizeFitter supplies its live preferred height.
            float rows = LayoutUtility.GetPreferredHeight(trade.content);
            Place(trade.infoHost, 0, 0, 530, Mathf.Max(0, info - 12));
            Place(trade.content, 14, info, 502, rows);
            readingContent.anchorMin = new Vector2(0, 1); readingContent.anchorMax = Vector2.one;
            readingContent.pivot = new Vector2(0, 1); readingContent.sizeDelta = new Vector2(0, info + rows);
            Place(trade.footer, 16, h - 126, 530, 70);
            Place(trade.buttonHost, 0, h - 50, 562, 48);
            int count = trade.buttonHost.childCount;
            for (int i = 0; i < count; i++)
                if (trade.buttonHost.GetChild(i) is RectTransform button)
                    Place(button, 8 + i * (546f / Mathf.Max(1, count)), 0, 546f / Mathf.Max(1, count) - 8, 48);
            Place(trade.confirmRoot.transform as RectTransform, 16, 34, 530, h - 34);
            if (trade.confirmRoot.activeSelf)
            {
                Place(trade.confirmText.rectTransform, 24, 4, 482, Mathf.Max(44, h - 104));
                Place(trade.confirmButtonHost, 0, h - 90, 530, 48);
            }
        }
    }
}
