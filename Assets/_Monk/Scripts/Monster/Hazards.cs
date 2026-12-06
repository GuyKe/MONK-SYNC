using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.Monsters
{
    /// <summary>
    /// Murky water. Falling in splashes loudly, and an aquatic predator rapidly closes in on every splash. Climb out
    /// quickly: push off the walls and the platforms.
    /// </summary>
    public class WaterVolume : MonoBehaviour
    {
        public Bounds area;           // world-space; the top face is the surface
        public AquaticPredator predator;

        public bool PlayerInWater { get; private set; }
        public Vector3 LastSplash { get; private set; }
        public float SplashTime { get; private set; } = -99f;

        private float _thrash;
        private LocomotionProfile _saved, _waterProfile;

        private void SetSlow(bool slow)
        {
            var loco = GameManager.Instance.Locomotion;
            if (slow && _saved == null)
            {
                _saved = loco.profile;
                _waterProfile = Instantiate(_saved);
                _waterProfile.jumpMultiplier *= 0.35f; _waterProfile.maxJumpSpeed *= 0.4f; _waterProfile.gravity = 3f; _waterProfile.drag = 1.6f; _waterProfile.maxPushSpeed *= 0.6f;
                loco.profile = _waterProfile;
            }
            else if (!slow && _saved != null)
            {
                if (loco.profile == _waterProfile) loco.profile = _saved;
                _saved = null;
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.InGame) { if (PlayerInWater && gm != null) SetSlow(false); PlayerInWater = false; return; }
            Vector3 p = gm.Locomotion.BodyPosition;
            bool inside = area.Contains(new Vector3(p.x, area.center.y, p.z)) && p.y < area.max.y;
            if (inside && !PlayerInWater) Splash(p, 1f);
            if (inside && Time.time > _thrash && gm.Locomotion.Velocity.magnitude > 1.5f) { _thrash = Time.time + 1.2f; Splash(p, 0.7f); }
            if (inside != PlayerInWater) SetSlow(inside);
            PlayerInWater = inside;
        }

        private void Splash(Vector3 p, float loud)
        {
            LastSplash = new Vector3(p.x, area.max.y, p.z);
            SplashTime = Time.time;
            AudioSource.PlayClipAtPoint(Sfx.Splash(), LastSplash, 0.9f);
            Noise.Emit(LastSplash, loud, NoiseKind.Splash);
            Haptics.Both(0.7f, 0.15f);
        }
    }

    /// <summary>A serpent-like predator under the surface: it patrols the depths and shoots toward any splash.</summary>
    public class AquaticPredator : MonoBehaviour
    {
        public WaterVolume water;
        public float cruiseSpeed = 3f, attackSpeed = 11f, biteRange = 2.6f;

        private Transform[] _seg;
        private Vector3 _target;
        private float _retarget;
        private AudioSource _audio;
        private const int Segments = 9;

        private void Start()
        {
            var sph = Shapes.Sphere(8, 6);
            var skin = Mats.Lit(new Color(0.08f, 0.1f, 0.12f), 0.7f, 0f, null, "pred_skin");
            var eye = Mats.Emissive(new Color(0.9f, 1f, 0.9f), 4f);
            _seg = new Transform[Segments];
            for (int i = 0; i < Segments; i++)
            {
                float k = 1f - i / (float)Segments;
                _seg[i] = Shapes.Part(transform, sph, skin, Vector3.zero, new Vector3(1.3f * k + 0.3f, 1.1f * k + 0.3f, 2f), null, 0, "Segment").transform;
            }
            Shapes.Part(_seg[0], sph, eye, new Vector3(-0.2f, 0.15f, 0.45f), Vector3.one * 0.12f, null, 0, "Eye");
            Shapes.Part(_seg[0], sph, eye, new Vector3(0.2f, 0.15f, 0.45f), Vector3.one * 0.12f, null, 0, "Eye");
            for (int i = 0; i < Segments; i++) _seg[i].position = transform.position + Vector3.back * (i * 1.4f);
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 1f; _audio.minDistance = 4f; _audio.maxDistance = 50f; _audio.rolloffMode = AudioRolloffMode.Linear;
            PickTarget();
        }

        private void PickTarget()
        {
            var a = water.area;
            _target = new Vector3(Random.Range(a.min.x, a.max.x), a.min.y + Random.Range(1.5f, 5f), Random.Range(a.min.z, a.max.z));
            _retarget = Time.time + Random.Range(6f, 12f);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (_seg == null || gm == null || !gm.InGame) return;
            bool hunting = Time.time - water.SplashTime < 12f || water.PlayerInWater;
            Vector3 head = _seg[0].position;
            float speed = cruiseSpeed;
            if (hunting)
            {
                speed = attackSpeed;
                _target = water.PlayerInWater ? gm.Locomotion.BodyPosition : water.LastSplash + Vector3.down * 1.2f;
            }
            else if (Time.time > _retarget || Vector3.Distance(head, _target) < 2f) PickTarget();

            Vector3 d = _target - head;
            if (d.sqrMagnitude > 0.01f)
            {
                _seg[0].rotation = Quaternion.Slerp(_seg[0].rotation, Quaternion.LookRotation(d.normalized), Time.deltaTime * 4f);
                _seg[0].position += d.normalized * speed * Time.deltaTime;
            }
            for (int i = 1; i < Segments; i++)
            {
                Vector3 prev = _seg[i - 1].position, cur = _seg[i].position;
                Vector3 dir = (cur - prev);
                if (dir.sqrMagnitude < 0.001f) dir = -_seg[i - 1].forward;
                _seg[i].position = prev + dir.normalized * 1.3f;
                _seg[i].rotation = Quaternion.LookRotation((prev - _seg[i].position).normalized);
            }
            if (water.PlayerInWater && Vector3.Distance(_seg[0].position, gm.Locomotion.BodyPosition) < biteRange && !gm.PlayerProtected)
            {
                _audio.PlayOneShot(Sfx.Roar(), 1f);
                gm.PlayerDowned("Taken by something in the water");
            }
        }
    }

    /// <summary>
    /// A metal platform that physically tilts and sinks two seconds after you put a hand on it, then slowly floats back.
    /// </summary>
    public class SinkingPlatform : MonoBehaviour, IHandPressable
    {
        public float delay = 1.5f, sinkDepth = 4f, tiltDegrees = 16f, recoverAfter = 12f;

        private Vector3 _home;
        private Quaternion _homeRot;
        private float _touchedAt = -1f, _fell;
        private Vector3 _tiltAxis = Vector3.right;
        private Collider[] _cols;
        private Vector3 _prev;

        private void Start() { _home = transform.position; _homeRot = transform.rotation; _prev = _home; }

        public void Press(HandContactEvent e)
        {
            if (_touchedAt < 0f)
            {
                _touchedAt = Time.time;
                Vector3 off = Vector3.ProjectOnPlane(e.point - transform.position, Vector3.up);
                _tiltAxis = off.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, off.normalized) : Vector3.right;
                Core.Noise.Emit(transform.position, 0.25f, NoiseKind.Other);
            }
        }

        private void Update()
        {
            if (_touchedAt < 0f) return;
            float t = Time.time - _touchedAt;
            float sink = 0f, tilt = 0f;
            if (t > delay)
            {
                float u = Mathf.Clamp01((t - delay) / 3f);
                sink = Mathf.SmoothStep(0f, 1f, u) * sinkDepth;
                tilt = Mathf.SmoothStep(0f, 1f, u) * tiltDegrees;
                if (t > delay + recoverAfter)
                {
                    float r = Mathf.Clamp01((t - delay - recoverAfter) / 5f);
                    sink *= 1f - r; tilt *= 1f - r;
                    if (r >= 1f) _touchedAt = -1f;
                }
            }
            Vector3 np = _home + Vector3.down * sink;
            // carry the player down with it if they are standing on it (hands on it)
            var gm = GameManager.Instance;
            transform.SetPositionAndRotation(np, Quaternion.AngleAxis(tilt, _tiltAxis) * _homeRot);
            _prev = np;
        }
    }
}
