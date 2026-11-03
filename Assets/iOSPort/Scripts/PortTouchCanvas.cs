using UnityEngine;

namespace ProbablyStolen.Port
{
    // LetterboxManager routes this root to its existing full-screen dock camera.
    // No separate camera/scaler and no repeated fight over Canvas.renderMode.
    [RequireComponent(typeof(Canvas))]
    public sealed class PortTouchCanvas : MonoBehaviour { }
}
