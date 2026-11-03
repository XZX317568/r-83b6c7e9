using UnityEngine.EventSystems;

namespace ProbablyStolen.Port
{
    public sealed class PortStandaloneInputModule : StandaloneInputModule
    {
        public override bool ShouldActivateModule() => PortInput.TouchMode || base.ShouldActivateModule();
        public override void UpdateModule()
        {
            // Cancel before StandaloneInputModule's focus-loss ReleaseMouse path can click/drop.
            if (PortInput.Cancelled) CancelPointers();
            base.UpdateModule();
        }
        public override void Process()
        {
            if (PortInput.Cancelled) { CancelPointers(); return; }
            base.Process();
        }
        public void CancelPointers()
        {
            foreach (var pair in m_PointerData)
            {
                var p = pair.Value;
                p.eligibleForClick = false;
                // Focus loss can happen between Updates, before Cancelled is
                // published. Cancel hold confirmation before sending pointerUp.
                if (p.pointerPress != null) p.pointerPress.GetComponent<Interactable>()?.CancelTouchHold();
                ExecuteEvents.Execute(p.pointerPress, p, ExecuteEvents.pointerUpHandler);
                if (p.dragging) ExecuteEvents.Execute(p.pointerDrag, p, ExecuteEvents.endDragHandler);
                p.pointerPress = p.rawPointerPress = p.pointerClick = p.pointerDrag = null;
                p.dragging = false;
                HandlePointerExitAndEnter(p, null);
            }
            m_PointerData.Clear();
        }
    }
}
