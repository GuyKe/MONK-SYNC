using Monk.Locomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.Game
{
    /// <summary>Snap or smooth turning with the right thumbstick (there is no walking input: you move with your arms).</summary>
    public class TurnController : MonoBehaviour
    {
        public ArmLocomotion locomotion;
        public float smoothSpeed = 90f;
        private bool _ready = true;

        private void Update()
        {
            var mode = ComfortSettings.Turn;
            if (mode == TurnMode.Off) return;
            var d = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (!d.isValid || !d.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 axis)) return;
            float amount = 0f;
            if (mode == TurnMode.Smooth) amount = axis.x * smoothSpeed * Time.deltaTime;
            else if (Mathf.Abs(axis.x) > 0.7f) { if (_ready) { amount = Mathf.Sign(axis.x) * (mode == TurnMode.Snap30 ? 30f : 45f); _ready = false; } }
            else if (Mathf.Abs(axis.x) < 0.3f) _ready = true;
            if (Mathf.Abs(amount) < 0.001f) return;
            // rotate the whole rig about your head so your view turns on the spot
            locomotion.transform.RotateAround(locomotion.head.position, Vector3.up, amount);
        }
    }
}
