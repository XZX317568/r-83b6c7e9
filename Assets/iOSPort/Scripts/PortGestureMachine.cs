using System.Collections.Generic;
using UnityEngine;

namespace ProbablyStolen.Port
{
    public struct PortContact
    {
        public int Id;
        public Vector2 Position;
        public TouchPhase Phase;
        public PortContact(int id, Vector2 position, TouchPhase phase) { Id = id; Position = position; Phase = phase; }
    }

    // One owner writes this snapshot; consumers never consume/clear edges.
    public sealed class PortPointerFrame
    {
        public Vector2 Position, Delta, Pan;
        public float Pinch;
        public bool Cancelled, TwoFinger;
        public readonly bool[] Held = new bool[3], Down = new bool[3], Up = new bool[3];
        internal void Begin()
        {
            Delta = Pan = Vector2.zero; Pinch = 0; Cancelled = TwoFinger = false;
            for (int i = 0; i < 3; i++) Down[i] = Up[i] = false;
        }
        internal void Button(int index, bool held)
        {
            if (Held[index] == held) return;
            Held[index] = held;
            if (held) Down[index] = true; else Up[index] = true;
        }
    }

    // Deterministic production state machine, independent of Unity frame timing.
    public sealed class PortGestureMachine
    {
        private enum Mode { Idle, Pending, LeftHold, Drag, Right, TapRelease, DragFinalMove, DragRelease, Dual, Blocked }
        private Mode mode;
        private int primary;
        private Vector2 origin, previousCenter, finalPosition;
        private float started, previousDistance;
        private bool cancelRequested, pendingLeftHold;
        public readonly PortPointerFrame Frame = new PortPointerFrame();
        public float LongPressSeconds = 0.4f;
        public float DragPoints = 8f;
        // Resolve only at gesture start. Explicit hold-to-confirm controls keep
        // their left-button hold semantics instead of becoming a right click.
        public System.Func<Vector2, bool> RequiresLeftHold;

        public void Cancel() { cancelRequested = true; }

        public PortPointerFrame Step(IReadOnlyList<PortContact> contacts, float time, float pixelsPerPoint)
        {
            Frame.Begin();
            Vector2 before = Frame.Position;
            int active = 0;
            PortContact first = default, second = default, own = default;
            bool found = false, cancelled = false;
            for (int i = 0; i < contacts.Count; i++)
            {
                var c = contacts[i];
                if (c.Id == primary) { own = c; found = true; }
                if (c.Phase == TouchPhase.Canceled) cancelled = true;
                if (c.Phase == TouchPhase.Ended || c.Phase == TouchPhase.Canceled) continue;
                if (active == 0) first = c;
                if (active == 1) second = c;
                active++;
            }
            if (cancelRequested || cancelled)
            {
                cancelRequested = false;
                CancelButtons(); mode = active == 0 ? Mode.Idle : Mode.Blocked;
                return Frame;
            }
            if (mode == Mode.Blocked)
            {
                if (active == 0) mode = Mode.Idle;
                return Frame;
            }
            if (active >= 2)
            {
                Vector2 center = (first.Position + second.Position) * 0.5f;
                float distance = Vector2.Distance(first.Position, second.Position);
                if (mode != Mode.Dual)
                {
                    CancelButtons(); mode = Mode.Dual;
                }
                else
                {
                    Frame.Pan = (center - previousCenter) / Mathf.Max(1, pixelsPerPoint);
                    Frame.Pinch = (distance - previousDistance) / Mathf.Max(1, pixelsPerPoint);
                }
                Frame.TwoFinger = true;
                // Keep the original hit target, not whatever the moving centroid passes over.
                if (Frame.Cancelled) Frame.Position = center;
                previousCenter = center; previousDistance = distance;
                return Frame;
            }
            if (mode == Mode.Dual)
            {
                mode = active == 0 ? Mode.Idle : Mode.Blocked;
                return Frame;
            }
            // Deferred release is essential: the production manager processes Up before Down.
            if (mode == Mode.DragFinalMove)
            {
                Frame.Position = finalPosition; Frame.Delta = finalPosition - before;
                mode = Mode.DragRelease;
                return Frame;
            }
            if (mode == Mode.TapRelease || mode == Mode.DragRelease)
            {
                Frame.Button(0, false); mode = Mode.Idle;
                if (active == 1)
                {
                    primary = first.Id; origin = first.Position; started = time;
                    pendingLeftHold = RequiresLeftHold != null && RequiresLeftHold(origin);
                    mode = Mode.Pending;
                }
                return Frame;
            }
            if (mode == Mode.Idle)
            {
                if (active == 0) return Frame;
                primary = first.Id; origin = first.Position; started = time;
                Frame.Position = origin; mode = Mode.Pending;
                pendingLeftHold = RequiresLeftHold != null && RequiresLeftHold(origin);
                if (pendingLeftHold)
                { Frame.Button(0, true); mode = Mode.LeftHold; }
            }
            else if (!found || own.Phase == TouchPhase.Ended)
            {
                if (!found) { CancelButtons(); mode = Mode.Idle; return Frame; }
                if (mode == Mode.Pending)
                {
                    // No left edge was emitted during the hold; a completed tap becomes a pulse.
                    Frame.Position = origin; Frame.Button(0, true); mode = Mode.TapRelease;
                    if (Vector2.Distance(origin, own.Position) >= DragPoints * Mathf.Max(1, pixelsPerPoint))
                    {
                        finalPosition = own.Position; mode = Mode.DragFinalMove;
                    }
                }
                else if (mode == Mode.Drag || mode == Mode.LeftHold)
                {
                    Frame.Position = own.Position; mode = Mode.DragRelease;
                }
                else { Frame.Button(1, false); mode = Mode.Idle; }
            }
            else if (mode == Mode.Pending)
            {
                float movement = Vector2.Distance(origin, own.Position) / Mathf.Max(1, pixelsPerPoint);
                if (pendingLeftHold)
                { Frame.Position = origin; Frame.Button(0, true); mode = Mode.LeftHold; }
                else if (movement >= DragPoints)
                {
                    // Emit Down at the original item, then movement next frame. Both UGUI
                    // and ItemMouseDragHandler must see the same source before displacement.
                    Frame.Position = origin; Frame.Button(0, true); mode = Mode.Drag;
                }
                else if (time - started >= LongPressSeconds)
                {
                    Frame.Position = own.Position; Frame.Button(1, true); mode = Mode.Right;
                }
                else Frame.Position = own.Position;
            }
            else Frame.Position = own.Position;
            Frame.Delta = Frame.Position - before;
            return Frame;
        }

        private void CancelButtons()
        {
            Frame.Cancelled = true;
            for (int i = 0; i < 3; i++) Frame.Button(i, false);
        }
    }
}
