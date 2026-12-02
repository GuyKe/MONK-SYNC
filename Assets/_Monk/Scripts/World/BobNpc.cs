using Monk.Cosmetics;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// A small, harmless version of the survivor with a name tag, wandering the Poolrooms. It keeps to the dry floor,
    /// stops to look at you when you get close, and never goes near a pool edge.
    /// </summary>
    public class BobNpc : MonoBehaviour
    {
        public string displayName = "Bob";
        public Color suitColour = new Color(0.86f, 0.66f, 0.14f);
        public Color tagColour = Color.white;
        public Material template;
        public float scale = 0.45f;
        public float speed = 0.9f;

        private Transform _figure, _tag;
        private float _yaw, _turnTimer, _pause;
        private float _floorY;
        private static readonly RaycastHit[] Hits = new RaycastHit[12];

        private void Start()
        {
            var mats = HazmatModel.CreateMats(template);
            mats.suit.color = suitColour;
            var fig = HazmatModel.BuildFigure(transform, mats, 0);
            _figure = fig.root;
            _figure.localScale = Vector3.one * scale;
            _figure.localPosition = new Vector3(0f, 0.62f * scale, 0f);

            var tag = new GameObject("NameTag");
            tag.transform.SetParent(transform, false);
            tag.transform.localPosition = new Vector3(0f, 1.45f * scale + 0.45f, 0f);
            var tm = tag.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            tag.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = displayName;
            tm.fontSize = 64;
            tm.characterSize = 0.012f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = tagColour;
            _tag = tag.transform;

            _floorY = Floor(transform.position, transform.position.y);
            _yaw = Random.value * 360f;
        }

        private static float Floor(Vector3 p, float fallback)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, p.y + 1.5f, p.z), Vector3.down, Hits, 6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i = 0; i < n; i++) if (Hits[i].point.y > best) best = Hits[i].point.y;
            return best == float.NegativeInfinity ? fallback - 100f : best;
        }

        private bool Walkable(Vector3 p)
        {
            float f = Floor(p, _floorY - 100f);
            return Mathf.Abs(f - _floorY) < 0.25f;
        }

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null || _figure == null) return;
            float dt = Time.deltaTime;
            Vector3 to = cam.transform.position - transform.position; to.y = 0f;
            bool near = to.magnitude < 6f;

            if (_tag != null)
            {
                Vector3 look = _tag.position - cam.transform.position; look.y = 0f;
                if (look.sqrMagnitude > 0.001f) _tag.rotation = Quaternion.LookRotation(look);
            }

            if (near && to.magnitude > 0.1f)
            {
                // Stop and look at you, with a little bounce.
                _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, dt * 4f);
                _figure.localPosition = new Vector3(0f, 0.62f * scale + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.04f, 0f);
            }
            else
            {
                _turnTimer -= dt;
                if (_turnTimer <= 0f) { _turnTimer = Random.Range(2f, 6f); _yaw += Random.Range(-70f, 70f); if (Random.value < 0.25f) _pause = Random.Range(1f, 3f); }
                if (_pause > 0f) _pause -= dt;
                else
                {
                    Vector3 dir = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
                    Vector3 next = transform.position + dir * speed * dt;
                    bool wall = Physics.Raycast(transform.position + Vector3.up * 0.3f, dir, 0.7f, ~0, QueryTriggerInteraction.Ignore);
                    if (wall || !Walkable(transform.position + dir * 0.9f)) { _yaw += 120f + Random.value * 60f; _turnTimer = 1f; }
                    else { next.y = _floorY; transform.position = next; }
                }
                _figure.localPosition = new Vector3(0f, 0.62f * scale + Mathf.Abs(Mathf.Sin(Time.time * 5f)) * 0.015f, 0f);
            }
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }
    }
}
