using UnityEngine;
using UnityEngine.EventSystems;
using RawInput = UnityEngine.Input;

namespace ProbablyStolen.Port
{
    public sealed class PortUIInput : BaseInput
    {
        public override bool mousePresent => true;
        public override bool touchSupported => false;
        public override int touchCount => 0;
        public override Vector2 mousePosition => PortInput.mousePosition;
        public override Vector2 mouseScrollDelta => PortInput.mouseScrollDelta;
        public override bool GetMouseButton(int button) => PortInput.GetMouseButton(button);
        public override bool GetMouseButtonDown(int button) => PortInput.GetMouseButtonDown(button);
        public override bool GetMouseButtonUp(int button) => PortInput.GetMouseButtonUp(button);
        public override float GetAxisRaw(string name) => PortInput.TouchMode ? 0 : RawInput.GetAxisRaw(name);
        // Game continuation/back bindings have one owner, not an additional UI Submit pulse.
        public override bool GetButtonDown(string name) => !PortInput.TouchMode && RawInput.GetButtonDown(name);
    }
}
