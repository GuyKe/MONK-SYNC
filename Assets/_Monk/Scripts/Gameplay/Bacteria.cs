using Monk.Cosmetics;
using Monk.World;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>
    /// The things that hunt you outside the safe room. <b>Bacteria</b>: tall, large, black stick-figure humanoids, all
    /// identical. <b>Crawlers</b>: low, pale and fast, on all fours (the monster on the poster). They wander, hunt you when you
    /// come near, and can be shot; they come back after a while.
    /// </summary>
    public class Bacteria : MonoBehaviour, IShootable
    {
        public enum Kind { Bacteria, Crawler }

        public Kind kind;
        public Material template;
        public PlayerHealth player;
        public float minRespawnDistance = 60f;

        private Transform _legL, _legR, _armL, _armR, _body;
        private bool _chasing, _dead, _hasStep;
        private float _walk, _yaw, _repath, _stun, _respawnAt;
        private int _hp;
        private Vector3 _goal, _step;

        private float RoamSpeed => kind == Kind.Bacteria ? 1.8f : 2.4f;
        private float ChaseSpeed => kind == Kind.Bacteria ? 4.6f : 5.8f;
        private float Sense => kind == Kind.Bacteria ? 26f : 36f;
        private float Lose => kind == Kind.Bacteria ? 55f : 70f;
        private int MaxHp => kind == Kind.Bacteria ? 5 : 3;

        public bool Alive => !_dead && isActiveAndEnabled;
        public float HitRadius => kind == Kind.Bacteria ? 0.5f : 0.5f;
        public int HitPoints => 3;
        public Vector3 HitPoint(int i) => transform.position + Vector3.up * (kind == Kind.Bacteria ? 0.9f + i * 0.85f : 0.3f + i * 0.4f);

        public void Hit(int damage)
        {
            if (_dead) return;
            _hp -= damage;
            _stun = 0.45f;
            if (_hp <= 0)
            {
                _dead = true;
                _body.gameObject.SetActive(false);
                _respawnAt = Time.time + 25f;
                PlayerWallet.Add(kind == Kind.Bacteria ? 20 : 15);
            }
        }

        private void OnEnable() => Shootables.All.Add(this);
        private void OnDisable() => Shootables.All.Remove(this);

        private void Start()
        {
            Build();
            _hp = MaxHp;
            _goal = _step = transform.position;
        }

        private Transform Limb(Transform parent, Vector3 pivot, float length, float thick, Material m)
        {
            var p = new GameObject("Pivot").transform;
            p.SetParent(parent, false);
            p.localPosition = pivot;
            var seg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(seg.GetComponent<Collider>());
            seg.transform.SetParent(p, false);
            seg.transform.localPosition = new Vector3(0f, -length * 0.5f, 0f);
            seg.transform.localScale = new Vector3(thick, length * 0.5f, thick);
            seg.GetComponent<MeshRenderer>().sharedMaterial = m;
            seg.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }

        private static GameObject Blob(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, Material m, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(t);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        private void Build()
        {
            var m = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.mainTexture = null;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);

            if (kind == Kind.Bacteria)
            {
                m.color = new Color(0.01f, 0.01f, 0.012f);
                _body.localRotation = Quaternion.Euler(9f, 0f, 0f);    // a slight stoop under the ceiling
                Blob(_body, PrimitiveType.Capsule, new Vector3(0f, 1.95f, 0f), new Vector3(0.2f, 0.62f, 0.13f), m);
                Blob(_body, PrimitiveType.Sphere, new Vector3(0f, 2.68f, 0.03f), new Vector3(0.2f, 0.26f, 0.22f), m);
                Blob(_body, PrimitiveType.Cylinder, new Vector3(0f, 2.5f, 0f), new Vector3(0.06f, 0.12f, 0.06f), m);
                _legL = Limb(_body, new Vector3(-0.1f, 1.4f, 0f), 1.4f, 0.09f, m);
                _legR = Limb(_body, new Vector3(0.1f, 1.4f, 0f), 1.4f, 0.09f, m);
                _armL = Limb(_body, new Vector3(-0.23f, 2.4f, 0f), 1.45f, 0.07f, m);
                _armR = Limb(_body, new Vector3(0.23f, 2.4f, 0f), 1.45f, 0.07f, m);
            }
            else
            {
                // The Crawler: a pale, long, hairless thing on all fours, with a too-wide head.
                m.color = new Color(0.78f, 0.74f, 0.68f);
                Blob(_body, PrimitiveType.Capsule, new Vector3(0f, 0.78f, 0f), new Vector3(0.3f, 0.6f, 0.26f), m, new Vector3(90f, 0f, 0f));
                Blob(_body, PrimitiveType.Sphere, new Vector3(0f, 0.82f, 0.78f), new Vector3(0.34f, 0.26f, 0.3f), m);
                var dark = new Material(m) { color = new Color(0.02f, 0.02f, 0.02f) };
                Blob(_body, PrimitiveType.Sphere, new Vector3(-0.09f, 0.86f, 0.93f), Vector3.one * 0.07f, dark);
                Blob(_body, PrimitiveType.Sphere, new Vector3(0.09f, 0.86f, 0.93f), Vector3.one * 0.07f, dark);
                Blob(_body, PrimitiveType.Cube, new Vector3(0f, 0.74f, 0.95f), new Vector3(0.2f, 0.015f, 0.03f), dark);   // a grin
                _armL = Limb(_body, new Vector3(-0.22f, 0.85f, 0.4f), 1.0f, 0.07f, m);
                _armR = Limb(_body, new Vector3(0.22f, 0.85f, 0.4f), 1.0f, 0.07f, m);
                _legL = Limb(_body, new Vector3(-0.2f, 0.8f, -0.4f), 1.0f, 0.08f, m);
                _legR = Limb(_body, new Vector3(0.2f, 0.8f, -0.4f), 1.0f, 0.08f, m);
            }
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private void Update()
        {
            var nav = Level0Nav.Active;
            if (nav == null || player == null || Time.deltaTime <= 0f || !GameFlow.Armed) return;
            float dt = Time.deltaTime;

            if (_dead)
            {
                if (Time.time < _respawnAt) return;
                _dead = false;
                _hp = MaxHp;
                _body.gameObject.SetActive(true);
                if (nav.RandomFar(player.BodyPosition, minRespawnDistance, out var rp)) { transform.position = rp; _goal = _step = rp; }
            }

            Vector3 me = transform.position, pp = player.BodyPosition;
            float d = Flat(me, pp);
            bool safe = GameFlow.PlayerSafe;
            if (safe) _chasing = false;
            else if (d < Sense) _chasing = true;
            else if (d > Lose) _chasing = false;

            _repath -= dt;
            if (_repath <= 0f)
            {
                _repath = 0.35f;
                Vector3 target;
                if (_chasing) target = new Vector3(pp.x, me.y, pp.z);
                else
                {
                    if (Flat(me, _goal) < 1.5f && !nav.RandomNear(me, 28f, out _goal)) _goal = me;
                    target = _goal;
                }
                _hasStep = nav.NextStep(me, target, 9000, out _step);
                if (!_hasStep && !_chasing) _goal = me;
            }

            float speed = _chasing ? ChaseSpeed : RoamSpeed;
            if (_stun > 0f) { _stun -= dt; speed = 0f; }
            if (_hasStep && speed > 0f)
            {
                Vector3 dir = _step - me; dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    dir.Normalize();
                    transform.position = me + dir * speed * dt;
                    _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, dt * 6f);
                    _walk += speed * dt * (kind == Kind.Bacteria ? 2.2f : 3.2f);
                }
            }
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            float sw = Mathf.Sin(_walk) * (kind == Kind.Bacteria ? 32f : 40f);
            _legL.localRotation = Quaternion.Euler(sw, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(-sw, 0f, 0f);
            _armL.localRotation = Quaternion.Euler(-sw * 0.8f, 0f, 4f);
            _armR.localRotation = Quaternion.Euler(sw * 0.8f, 0f, -4f);

            if (!safe && d < 1.0f && pp.y < me.y + 3.2f)
            {
                player.Damage(kind == Kind.Bacteria ? 200f : 45f, kind == Kind.Bacteria ? "The Bacteria got you" : "A Crawler got you");
                _stun = 0.8f;
            }
        }
    }
}
