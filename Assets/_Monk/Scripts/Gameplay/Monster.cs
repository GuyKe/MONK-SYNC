using Monk.Cosmetics;
using Monk.Audio;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>
    /// The thing that roams the village: the survivor's model gone wrong. Freakishly tall, a stretched body, a squashed
    /// hood, too many limbs of the wrong lengths, walking on its long arms. It cannot enter the safe house, and it gives
    /// up the chase if you are inside. It leaves when you leave the map.
    /// </summary>
    public class Monster : MonoBehaviour, IShootable
    {
        public Material template;
        public PlayerHealth player;
        public Vector3 safeCenter;
        public float safeRadius = 20f;
        public float roamRadius = 230f;
        public float roamSpeed = 2.4f, chaseSpeed = 5.6f;
        public float senseRange = 48f, loseRange = 80f;

        private sealed class Limb
        {
            public HazmatModel.ArmRig rig;
            public Transform glove;
            public Vector3 shoulder;   // in body space
            public float phase;
            public bool stub;
        }

        public int hitPoints = 10;
        private int _hp;
        private bool _dead;
        private float _stun, _respawnAt;

        public bool Alive => !_dead && isActiveAndEnabled;
        public float HitRadius => 1.0f;
        public int HitPoints => 4;
        public Vector3 HitPoint(int i) => transform.position + Vector3.up * (1.2f + i * 1.0f);

        public void Hit(int damage)
        {
            if (_dead) return;
            _hp -= damage;
            _stun = 0.35f;
            if (_hp <= 0)
            {
                _dead = true;
                _respawnAt = Time.time + 40f;
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
                PlayerWallet.Add(40);
            }
        }

        private void OnEnable() { Shootables.All.Add(this); }
        private void OnDisable() { Shootables.All.Remove(this); }

        private readonly Limb[] _limbs = new Limb[4];
        private Transform _body;
        private Vector3 _goal;
        private bool _chasing;
        private float _walk, _yaw, _bodyH = 3.1f;
        private static readonly RaycastHit[] Hits = new RaycastHit[24];

        private void Start()
        {
            Build();
            _hp = hitPoints;
            _goal = transform.position;
            PickGoal();
            var a = gameObject.AddComponent<AudioSource>();
            a.clip = ProceduralAudio.Rumble();
            a.loop = true;
            a.spatialBlend = 1f;
            a.minDistance = 6f;
            a.maxDistance = 70f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.volume = 0.35f;
            a.pitch = 0.6f;
            a.time = Random.value;
            a.Play();
        }

        private void Build()
        {
            var m = HazmatModel.CreateMats(template);
            m.suit.color = new Color(0.55f, 0.52f, 0.34f);          // sickly, dirty
            m.visor.color = new Color(1f, 0.12f, 0.08f);
            m.glove.color = new Color(0.08f, 0.08f, 0.08f);

            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);

            // Stretched, lumpy torso.
            var torso = new GameObject("Torso").transform;
            torso.SetParent(_body, false);
            torso.localScale = new Vector3(0.95f, 2.7f, 0.85f);
            HazmatModel.Torso(torso, m, 0);
            HazmatModel.Prim(PrimitiveType.Sphere, torso, new Vector3(0.12f, 0.05f, 0.17f), new Vector3(0.12f, 0.06f, 0.05f), m.visor, 0);   // an eye on the belly
            HazmatModel.Prim(PrimitiveType.Sphere, torso, new Vector3(-0.15f, -0.2f, -0.12f), new Vector3(0.22f, 0.3f, 0.2f), m.suit, 0);    // a growth on its back

            // A hood that is too small, too wide and on crooked.
            var head = new GameObject("Head").transform;
            head.SetParent(_body, false);
            head.localPosition = new Vector3(0.1f, 1.45f, 0.1f);
            head.localRotation = Quaternion.Euler(18f, 0f, -24f);
            head.localScale = new Vector3(1.5f, 0.75f, 1.2f);
            HazmatModel.Hood(head, m, 0);
            HazmatModel.Prim(PrimitiveType.Sphere, head, new Vector3(-0.12f, 0.1f, 0.12f), Vector3.one * 0.08f, m.visor, 0);              // a second eye

            // Three arms far too long, one far too short.
            Vector3[] shoulders = { new Vector3(-0.38f, 0.95f, 0f), new Vector3(0.38f, 0.95f, 0f), new Vector3(0f, 0.55f, -0.34f), new Vector3(0.22f, 1.15f, 0.2f) };
            for (int i = 0; i < 4; i++)
            {
                var l = new Limb { shoulder = shoulders[i], phase = i * 0.333f, stub = i == 3 };
                l.rig = HazmatModel.Arm(transform, m, 0);
                if (l.stub) { l.rig.upperLen = 0.32f; l.rig.foreLen = 0.22f; l.rig.widthMul = 1.5f; }
                else { l.rig.upperLen = 1.75f; l.rig.foreLen = 1.75f; l.rig.widthMul = 0.75f; }
                l.glove = HazmatModel.Glove(transform, m, i % 2 == 0, 0);
                l.glove.localScale = Vector3.one * (l.stub ? 1.6f : 2.4f);
                _limbs[i] = l;
            }
        }

        private static float Ground(Vector3 p, float fallback)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, p.y + 400f, p.z), Vector3.down, Hits, 800f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                var sp = Hits[i].collider.GetComponentInParent<SurfaceProperties>();
                if (sp != null && sp.kind == SurfaceKind.Grass && Hits[i].point.y > best) best = Hits[i].point.y;
            }
            return best == float.NegativeInfinity ? fallback : best;
        }

        private void PickGoal()
        {
            for (int i = 0; i < 20; i++)
            {
                Vector2 c = Random.insideUnitCircle * roamRadius;
                var g = new Vector3(c.x, 0f, c.y);
                if (Vector2.Distance(c, new Vector2(safeCenter.x, safeCenter.z)) > safeRadius + 25f) { _goal = g; return; }
            }
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private void Update()
        {
            if (player == null || Time.deltaTime <= 0f) return;
            float dt = Time.deltaTime;
            if (_dead)
            {
                if (Time.time < _respawnAt) return;
                _dead = false;
                _hp = hitPoints;
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
                PickGoal();
                transform.position = new Vector3(_goal.x, transform.position.y, _goal.z);
                PickGoal();
            }
            Vector3 me = transform.position;
            Vector3 pp = player.BodyPosition;
            bool safe = Flat(pp, safeCenter) < safeRadius - 2f;
            float d = Flat(pp, me);

            if (!safe && d < senseRange) _chasing = true;
            if (safe || d > loseRange) _chasing = false;

            Vector3 target;
            if (_chasing) target = pp;
            else
            {
                if (Flat(me, _goal) < 4f) PickGoal();
                target = _goal;
            }
            Vector3 dir = new Vector3(target.x - me.x, 0f, target.z - me.z);
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.zero;

            // The safe house repels it.
            Vector3 fromSafe = new Vector3(me.x - safeCenter.x, 0f, me.z - safeCenter.z);
            float sd = fromSafe.magnitude;
            if (sd < safeRadius + 6f)
            {
                Vector3 away = fromSafe / Mathf.Max(0.01f, sd);
                float push = Mathf.InverseLerp(safeRadius + 6f, safeRadius - 4f, sd);
                dir = Vector3.Lerp(dir, away, Mathf.Clamp01(push * 1.4f)).normalized;
            }

            float speed = _chasing ? chaseSpeed : roamSpeed;
            if (_stun > 0f) { _stun -= dt; speed = 0f; }
            Vector3 next = me + dir * speed * dt;
            next.y = Ground(next, me.y);
            transform.position = Vector3.Lerp(me, next, 1f);
            if (dir.sqrMagnitude > 0.01f)
                _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, dt * 3f);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _walk += speed * dt / 2.6f;

            Animate(speed > 0.1f);

            // Caught?
            if (!safe)
            {
                float reach = 1.3f;
                bool hit = Flat(pp, transform.position) < reach && pp.y < transform.position.y + 4.5f;
                foreach (var l in _limbs)
                    if (!l.stub && l.glove != null && Vector3.Distance(l.glove.position, pp) < 0.9f) hit = true;
                if (hit)
                {
                    player.Damage(200f, "Caught by the tall one");
                    _chasing = false;
                    PickGoal();
                }
            }
        }

        private void Animate(bool moving)
        {
            float t = Time.time;
            float bodyH = _bodyH + Mathf.Sin(t * 1.3f) * 0.12f;
            _body.localPosition = new Vector3(Mathf.Sin(t * 0.7f) * 0.15f, bodyH, 0f);
            _body.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 6f, Mathf.Sin(t * 0.5f) * 10f, Mathf.Sin(t * 1.1f) * 7f);

            foreach (var l in _limbs)
            {
                Vector3 shoulderW = transform.TransformPoint(_body.localPosition + _body.localRotation * l.shoulder);
                Vector3 handW;
                if (l.stub)
                {
                    handW = shoulderW + transform.TransformDirection(new Vector3(Mathf.Sin(t * 7f) * 0.25f, -0.35f + Mathf.Cos(t * 9f) * 0.2f, 0.35f));
                }
                else
                {
                    float p = Mathf.Repeat(_walk + l.phase, 1f);
                    float side = Mathf.Sign(l.shoulder.x == 0f ? 1f : l.shoulder.x);
                    float stride = moving ? 1.5f : 0.2f;
                    float fwd, lift;
                    if (p < 0.6f) { fwd = Mathf.Lerp(stride, -stride, p / 0.6f); lift = 0f; }
                    else { float q = (p - 0.6f) / 0.4f; fwd = Mathf.Lerp(-stride, stride, q); lift = Mathf.Sin(q * Mathf.PI) * 1.1f; }
                    Vector3 local = new Vector3(l.shoulder.x * 3.2f + side * 0.4f, 0f, fwd + (l.shoulder.z < 0f ? -1.2f : 0.3f));
                    Vector3 w = transform.TransformPoint(local);
                    w.y = Ground(w, transform.position.y) + lift + 0.08f;
                    handW = w;
                }
                Vector3 hint = transform.TransformDirection(new Vector3(l.shoulder.x * 2f, 1.6f, -0.3f));
                l.rig.Pose(shoulderW, handW, hint);
                l.glove.position = handW;
                Vector3 look = handW - shoulderW;
                if (look.sqrMagnitude > 0.001f) l.glove.rotation = Quaternion.LookRotation(Vector3.down * 0.6f + transform.forward * 0.8f, Vector3.up);
            }
        }
    }
}
