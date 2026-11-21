using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProbablyStolen.Port
{
    // Pick one target/meaning on entry. A pinch over a list is not global zoom,
    // and adding a second finger to a held item never changes its stack/rotation.
    public sealed class PortTwoFingerRouter
    {
        private enum Route { None, Scroll, Grid, Panel, Workspace }
        private Route route;
        private StoreUI zoom;
        private UIDragHandler panel;
        private float scrollTravel, pinchTravel;
        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        public void Update(PortPointerFrame frame, float pixelsPerPoint)
        {
            if (!frame.TwoFinger) { route = Route.None; zoom = null; panel = null; return; }
            if (frame.Cancelled)
            {
                route = Route.None; zoom = null; panel = null; scrollTravel = pinchTravel = 0;
                if (ItemMouseDragHandler.current != null && ItemMouseDragHandler.current.IsDraggingItem) return;
                if (ItemMultiSelectHandler.current != null && ItemMultiSelectHandler.current.IsGroupDragging) return;
                var focus = PortPhoneFocus.Instance;
                if (focus != null && focus.Current != PortPhoneFocus.View.Overview &&
                    focus.Current != PortPhoneFocus.View.Trade && focus.Workspace.Contains(frame.Position))
                { route = Route.Workspace; return; }
                var system = EventSystem.current;
                if (system == null) return;
                hits.Clear(); system.RaycastAll(new PointerEventData(system) { position = frame.Position }, hits);
                if (hits.Count == 0) return;
                var hit = hits[0].gameObject;
                if (hit.GetComponentInParent<ScrollRect>() != null) { route = Route.Scroll; return; }
                var node = hit.GetComponentInParent<TreeNodeRender>();
                for (var n = node; n != null; n = n.parent)
                    if (n.element is GameGridScrollableInventory || (n.element as GameItem)?.parentInventory is GameGridScrollableInventory)
                    { route = Route.Grid; return; }
                panel = hit.GetComponentInParent<UIDragHandler>();
                zoom = hit.GetComponentInParent<StoreUI>();
                if (panel != null || (zoom != null && zoom.zoomable)) route = Route.Panel;
                return;
            }
            if (route == Route.Scroll) PortInput.Scroll = -frame.Pan / 24f;
            else if (route == Route.Workspace) PortPhoneFocus.Instance?.Gesture(frame.Pan * pixelsPerPoint, frame.Pinch);
            else if (route == Route.Grid)
            {
                scrollTravel -= frame.Pan.y;
                int steps = (int)(scrollTravel / 24f);
                if (steps != 0) { PortInput.Scroll = new Vector2(0, Mathf.Sign(steps)); scrollTravel -= Mathf.Sign(steps) * 24f; }
            }
            else if (route == Route.Panel)
            {
                // Both operations use existing panel APIs and saved zoom steps.
                if (panel != null && frame.Pan.sqrMagnitude > 0) panel.PanTouch(frame.Pan * pixelsPerPoint);
                if (zoom != null && zoom.zoomable)
                {
                    pinchTravel += frame.Pinch;
                    if (Mathf.Abs(pinchTravel) >= 48)
                    { zoom.StepTouchZoom(pinchTravel > 0 ? 1 : -1); pinchTravel = 0; }
                }
            }
        }
    }
}
