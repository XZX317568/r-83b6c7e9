using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProbablyStolen.Port
{
    // Toolbar contacts are reserved from Began through Ended, even after moving
    // outside the rect. They never become a second game finger or a mouse click.
    public sealed class PortTouchControl : MonoBehaviour
    {
        internal static readonly List<PortTouchControl> Controls = new List<PortTouchControl>();
        public Action Pressed, Released, Clicked;
        public Action<bool> HoldEnded;
        private RectTransform rect;
        private Button button;
        private void Awake() { rect = GetComponent<RectTransform>(); button = GetComponent<Button>(); }
        private void OnEnable() { Controls.Add(this); }
        private void OnDisable() { Controls.Remove(this); }
        internal bool Contains(Vector2 position)
        {
            if (!isActiveAndEnabled || (button != null && !button.IsInteractable())) return false;
            var canvas = GetComponentInParent<Canvas>();
            return RectTransformUtility.RectangleContainsScreenPoint(rect, position,
                canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera);
        }
        internal void Begin()
        {
            if (button != null) button.OnPointerDown(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            Pressed?.Invoke();
        }
        internal void End(Vector2 position, bool cancelled)
        {
            if (button != null) button.OnPointerUp(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            Released?.Invoke();
            bool accepted = !cancelled && Contains(position);
            HoldEnded?.Invoke(accepted);
            if (accepted) Clicked?.Invoke();
        }
    }

    public sealed class PortContactRouter
    {
        private readonly Dictionary<int, PortTouchControl> owners = new Dictionary<int, PortTouchControl>();
        private readonly HashSet<int> seen = new HashSet<int>();
        private readonly List<int> missing = new List<int>();
        public void Filter(IReadOnlyList<PortContact> raw, List<PortContact> game)
        {
            game.Clear(); seen.Clear();
            foreach (var c in raw)
            {
                seen.Add(c.Id);
                if (!owners.ContainsKey(c.Id) && c.Phase == TouchPhase.Began)
                {
                    for (int i = PortTouchControl.Controls.Count - 1; i >= 0; i--)
                    {
                        var control = PortTouchControl.Controls[i];
                        if (!control.Contains(c.Position)) continue;
                        owners.Add(c.Id, control); control.Begin(); break;
                    }
                }
                if (owners.TryGetValue(c.Id, out var owner))
                {
                    if (c.Phase == TouchPhase.Ended || c.Phase == TouchPhase.Canceled)
                    {
                        if (owner != null) owner.End(c.Position, c.Phase == TouchPhase.Canceled);
                        owners.Remove(c.Id);
                    }
                }
                else game.Add(c);
            }
            missing.Clear();
            foreach (var id in owners.Keys) if (!seen.Contains(id)) missing.Add(id);
            foreach (var id in missing)
            {
                if (owners[id] != null) owners[id].End(Vector2.zero, true);
                owners.Remove(id);
            }
        }
        public void Cancel()
        {
            foreach (var owner in owners.Values) if (owner != null) owner.End(Vector2.zero, true);
            // Retain ids until their contacts end, so resumed touches cannot leak.
            missing.Clear(); missing.AddRange(owners.Keys);
            foreach (int id in missing) owners[id] = null;
        }
    }
}
