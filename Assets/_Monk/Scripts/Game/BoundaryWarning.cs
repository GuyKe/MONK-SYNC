using Monk.Locomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.Game
{
    /// <summary>Warns you when your real head gets close to the edge of your play area (boundary safety).</summary>
    public class BoundaryWarning : MonoBehaviour
    {
        public Transform head;
        public float warnDistance = 0.45f;
        private readonly System.Collections.Generic.List<UnityEngine.Vector3> _points = new System.Collections.Generic.List<Vector3>();
        private TextMesh _text;
        private float _next;

        private void Start()
        {
            var go = new GameObject("Boundary Warning");
            go.transform.SetParent(head, false);
            go.transform.localPosition = new Vector3(0f, -0.15f, 0.7f);
            _text = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            _text.text = "PLAY AREA EDGE";
            _text.fontSize = 64; _text.characterSize = 0.012f; _text.anchor = TextAnchor.MiddleCenter;
            _text.color = new Color(1f, 0.3f, 0.2f);
            go.SetActive(false);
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
                // head position in tracking space
                Vector3 p = head.localPosition;
                float best = float.MaxValue;
                for (int i = 0; i < _points.Count; i++)
                {
                    Vector3 a = _points[i], b = _points[(i + 1) % _points.Count];
                    best = Mathf.Min(best, DistToSegment(new Vector2(p.x, p.z), new Vector2(a.x, a.z), new Vector2(b.x, b.z)));
                }
                near = best < warnDistance;
            }
            _text.gameObject.SetActive(near);
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
