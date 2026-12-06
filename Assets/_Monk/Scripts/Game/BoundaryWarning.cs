using Monk.Locomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.Game
{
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
