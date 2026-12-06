using Monk.Locomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.Game
{
    public enum TurnMode { Snap30, Snap45, Smooth, Off }

    /// <summary>Comfort options, saved on this device.</summary>
    public static class ComfortSettings
    {
        public static TurnMode Turn { get => (TurnMode)PlayerPrefs.GetInt("monk.turn", 0); set => PlayerPrefs.SetInt("monk.turn", (int)value); }
        public static bool BoundaryWarning { get => PlayerPrefs.GetInt("monk.boundary", 1) == 1; set => PlayerPrefs.SetInt("monk.boundary", value ? 1 : 0); }
        public static float MicSensitivity { get => PlayerPrefs.GetFloat("monk.mic", 1f); set => PlayerPrefs.SetFloat("monk.mic", value); }
    }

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

    /// <summary>
    /// Warns you when your real head gets close to the edge of your play area. The warning is a small red triangle with an
    /// exclamation mark made of shapes (no text), low in your view.
    /// </summary>
    public class BoundaryWarning : MonoBehaviour
    {
        public Transform head;
        public float warnDistance = 0.45f;
        private readonly System.Collections.Generic.List<Vector3> _points = new System.Collections.Generic.List<Vector3>();
        private GameObject _icon;
        private float _next;

        private void Start()
        {
            _icon = new GameObject("Boundary Warning");
            _icon.transform.SetParent(head, false);
            _icon.transform.localPosition = new Vector3(0f, -0.2f, 0.6f);
            var red = Core.Mats.Unlit(new Color(1f, 0.25f, 0.15f));
            var white = Core.Mats.Unlit(Color.white);
            Core.Shapes.Part(_icon.transform, Core.Shapes.Cone(3), red, Vector3.zero, new Vector3(0.1f, 0.09f, 0.004f), new Vector3(0f, 0f, 0f));
            Core.Shapes.Part(_icon.transform, Core.Shapes.Box(), white, new Vector3(0f, -0.004f, -0.004f), new Vector3(0.008f, 0.03f, 0.002f));
            Core.Shapes.Part(_icon.transform, Core.Shapes.Box(), white, new Vector3(0f, -0.027f, -0.004f), new Vector3(0.008f, 0.008f, 0.002f));
            _icon.SetActive(false);
        }

        private void Update()
        {
            if (!ComfortSettings.BoundaryWarning || Time.time < _next) return;
            _next = Time.time + 0.2f;
            var subsystems = new System.Collections.Generic.List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            bool near = false;
            foreach (var s in subsystems)
            {
                if (!s.TryGetBoundaryPoints(_points) || _points.Count < 3) continue;
                Vector3 p = head.localPosition;
                float best = float.MaxValue;
                for (int i = 0; i < _points.Count; i++)
                {
                    Vector3 a = _points[i], b = _points[(i + 1) % _points.Count];
                    best = Mathf.Min(best, DistToSegment(new Vector2(p.x, p.z), new Vector2(a.x, a.z), new Vector2(b.x, b.z)));
                }
                near = best < warnDistance;
            }
            _icon.SetActive(near);
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
