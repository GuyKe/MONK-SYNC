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

        private sealed class Limb2 { public Transform upper, lower; public float baseZ; }

        private readonly Limb2[] _limbs = new Limb2[4];     // left leg, right leg, left arm, right arm
        private Transform _body, _head, _jaw, _spine, _ribs;
        private static Material _matDark, _matSheen, _matFlesh, _matBelly, _matBone, _matEye, _matClaw;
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

        private static GameObject Blob(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, Material m, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(t);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            g.transform.localScale = scale;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g;
        }

        private Material MakeMat(Color c, float smooth)
        {
            var m = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.mainTexture = null;
            m.color = c;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        /// <summary>A two-part limb: upper, a joint, a lower part and a hand of thin fingers or claws.</summary>
        private Limb2 MakeLimb(Transform parent, Vector3 pivot, float l1, float l2, float t1, float t2, Material m, Material joint, int fingers, float fingerLen, Material tip)
        {
            var up = new GameObject("Upper").transform;
            up.SetParent(parent, false);
            up.localPosition = pivot;
            Blob(up, PrimitiveType.Capsule, new Vector3(0f, -l1 * 0.5f, 0f), new Vector3(t1, l1 * 0.5f, t1), m);
            Blob(up, PrimitiveType.Sphere, Vector3.zero, Vector3.one * t1 * 1.35f, joint);                    // shoulder / hip
            var low = new GameObject("Lower").transform;
            low.SetParent(up, false);
            low.localPosition = new Vector3(0f, -l1, 0f);
            Blob(low, PrimitiveType.Sphere, Vector3.zero, Vector3.one * t1 * 1.3f, joint);                    // elbow / knee
            Blob(low, PrimitiveType.Capsule, new Vector3(0f, -l2 * 0.5f, 0f), new Vector3(t2, l2 * 0.5f, t2), m);
            Blob(low, PrimitiveType.Sphere, new Vector3(0f, -l2, 0f), new Vector3(t2 * 1.6f, t2 * 1.3f, t2 * 1.1f), joint);   // palm / foot
            for (int i = 0; i < fingers; i++)
            {
                float f = fingers == 1 ? 0f : (i / (fingers - 1f) - 0.5f);
                Blob(low, PrimitiveType.Capsule, new Vector3(f * t2 * 1.6f, -l2 - fingerLen * 0.5f, 0.01f), new Vector3(0.022f, fingerLen * 0.5f, 0.022f), tip, new Vector3(8f, 0f, f * 40f));
            }
            return new Limb2 { upper = up, lower = low };
        }

        private void Build()
        {
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            if (kind == Kind.Bacteria) BuildBacteria(); else BuildCrawler();
        }

        private void BuildBacteria()
        {
            if (_matDark == null) _matDark = MakeMat(new Color(0.008f, 0.008f, 0.01f), 0.05f);
            if (_matSheen == null) _matSheen = MakeMat(new Color(0.05f, 0.05f, 0.06f), 0.55f);
            var m = _matDark; var sheen = _matSheen;
            _body.localRotation = Quaternion.Euler(9f, 0f, 0f);    // a slight stoop under the ceiling

            // Torso: a narrow chest with a visible ribcage and a spine, a thin waist and a pelvis.
            Blob(_body, PrimitiveType.Capsule, new Vector3(0f, 1.95f, 0f), new Vector3(0.2f, 0.62f, 0.13f), m);
            _ribs = new GameObject("Ribs").transform;
            _ribs.SetParent(_body, false);
            for (int i = 0; i < 7; i++)
                Blob(_ribs, PrimitiveType.Sphere, new Vector3(0f, 1.72f + i * 0.085f, 0.015f), new Vector3(0.235f - i * 0.006f, 0.016f, 0.15f), sheen);
            _spine = new GameObject("Spine").transform;
            _spine.SetParent(_body, false);
            for (int i = 0; i < 9; i++)
                Blob(_spine, PrimitiveType.Sphere, new Vector3(0f, 1.5f + i * 0.1f, -0.075f), Vector3.one * 0.035f, sheen);
            Blob(_body, PrimitiveType.Sphere, new Vector3(0f, 1.42f, 0f), new Vector3(0.22f, 0.13f, 0.14f), m);                 // pelvis
            Blob(_body, PrimitiveType.Sphere, new Vector3(-0.2f, 2.38f, -0.02f), new Vector3(0.1f, 0.07f, 0.1f), sheen);        // shoulder blades
            Blob(_body, PrimitiveType.Sphere, new Vector3(0.2f, 2.38f, -0.02f), new Vector3(0.1f, 0.07f, 0.1f), sheen);

            // Long neck bending forward, a smooth elongated head with no face.
            _head = new GameObject("Head").transform;
            _head.SetParent(_body, false);
            _head.localPosition = new Vector3(0f, 2.5f, 0f);
            Blob(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0.02f), new Vector3(0.055f, 0.1f, 0.055f), m, new Vector3(12f, 0f, 0f));
            Blob(_head, PrimitiveType.Sphere, new Vector3(0f, 0.32f, 0.07f), new Vector3(0.17f, 0.31f, 0.2f), m);
            Blob(_head, PrimitiveType.Sphere, new Vector3(0f, 0.2f, 0.09f), new Vector3(0.12f, 0.06f, 0.16f), sheen);           // a smooth brow ridge

            // Limbs: legs, arms. Long arms ending in long thin fingers.
            _limbs[0] = MakeLimb(_body, new Vector3(-0.1f, 1.4f, 0f), 0.7f, 0.66f, 0.085f, 0.06f, m, sheen, 3, 0.12f, m);
            _limbs[1] = MakeLimb(_body, new Vector3(0.1f, 1.4f, 0f), 0.7f, 0.66f, 0.085f, 0.06f, m, sheen, 3, 0.12f, m);
            _limbs[2] = MakeLimb(_body, new Vector3(-0.24f, 2.4f, 0f), 0.75f, 0.75f, 0.065f, 0.045f, m, sheen, 5, 0.3f, m);
            _limbs[3] = MakeLimb(_body, new Vector3(0.24f, 2.4f, 0f), 0.75f, 0.75f, 0.065f, 0.045f, m, sheen, 5, 0.3f, m);
            _limbs[2].baseZ = 5f; _limbs[3].baseZ = -5f;
        }

        private void BuildCrawler()
        {
            if (_matFlesh == null) _matFlesh = MakeMat(new Color(0.78f, 0.73f, 0.66f), 0.25f);
            if (_matBelly == null) _matBelly = MakeMat(new Color(0.6f, 0.52f, 0.5f), 0.2f);
            if (_matBone == null) _matBone = MakeMat(new Color(0.9f, 0.88f, 0.8f), 0.3f);
            if (_matEye == null) _matEye = MakeMat(new Color(0.02f, 0.01f, 0.01f), 0.9f);
            if (_matClaw == null) _matClaw = MakeMat(new Color(0.22f, 0.17f, 0.14f), 0.3f);
            var m = _matFlesh;

            // A long, ribbed, hairless body with a ridge of spine and a darker belly.
            Blob(_body, PrimitiveType.Capsule, new Vector3(0f, 0.8f, 0f), new Vector3(0.3f, 0.62f, 0.26f), m, new Vector3(90f, 0f, 0f));
            Blob(_body, PrimitiveType.Capsule, new Vector3(0f, 0.7f, 0.02f), new Vector3(0.25f, 0.52f, 0.2f), _matBelly, new Vector3(90f, 0f, 0f));
            _ribs = new GameObject("Ribs").transform;
            _ribs.SetParent(_body, false);
            for (int i = 0; i < 6; i++)
                Blob(_ribs, PrimitiveType.Cylinder, new Vector3(0f, 0.8f, -0.35f + i * 0.14f), new Vector3(0.34f, 0.01f, 0.29f), _matBelly, new Vector3(90f, 0f, 0f));
            _spine = new GameObject("Spine").transform;
            _spine.SetParent(_body, false);
            for (int i = 0; i < 9; i++)
                Blob(_spine, PrimitiveType.Sphere, new Vector3(0f, 1.07f - Mathf.Abs(i - 4) * 0.004f, -0.5f + i * 0.13f), new Vector3(0.05f, 0.075f, 0.06f), _matBone);
            Blob(_body, PrimitiveType.Sphere, new Vector3(0f, 0.85f, -0.62f), new Vector3(0.3f, 0.26f, 0.3f), m);          // haunches
            Blob(_body, PrimitiveType.Capsule, new Vector3(0f, 0.8f, -0.95f), new Vector3(0.05f, 0.3f, 0.05f), m, new Vector3(75f, 0f, 0f));   // a stubby tail

            // The head: a skull, an opening lower jaw with rows of small teeth, and sunken black eyes.
            _head = new GameObject("Head").transform;
            _head.SetParent(_body, false);
            _head.localPosition = new Vector3(0f, 0.86f, 0.78f);
            Blob(_head, PrimitiveType.Capsule, new Vector3(0f, 0f, -0.18f), new Vector3(0.12f, 0.2f, 0.12f), m, new Vector3(80f, 0f, 0f));   // neck
            Blob(_head, PrimitiveType.Sphere, new Vector3(0f, 0.04f, 0.05f), new Vector3(0.36f, 0.26f, 0.34f), m);                           // skull
            Blob(_head, PrimitiveType.Sphere, new Vector3(0f, -0.02f, 0.2f), new Vector3(0.24f, 0.16f, 0.22f), m);                           // muzzle
            Blob(_head, PrimitiveType.Sphere, new Vector3(-0.1f, 0.09f, 0.2f), Vector3.one * 0.085f, _matEye);
            Blob(_head, PrimitiveType.Sphere, new Vector3(0.1f, 0.09f, 0.2f), Vector3.one * 0.085f, _matEye);
            for (int i = 0; i < 6; i++)
                Blob(_head, PrimitiveType.Cube, new Vector3(-0.075f + i * 0.03f, -0.085f, 0.3f), new Vector3(0.014f, 0.035f, 0.014f), _matBone);   // upper teeth
            _jaw = new GameObject("Jaw").transform;
            _jaw.SetParent(_head, false);
            _jaw.localPosition = new Vector3(0f, -0.08f, 0.08f);
            Blob(_jaw, PrimitiveType.Sphere, new Vector3(0f, -0.025f, 0.12f), new Vector3(0.2f, 0.07f, 0.24f), m);
            for (int i = 0; i < 6; i++)
                Blob(_jaw, PrimitiveType.Cube, new Vector3(-0.075f + i * 0.03f, 0.005f, 0.22f), new Vector3(0.014f, 0.035f, 0.014f), _matBone);

            // Four long jointed limbs, elbows high like a spider's, ending in dark claws.
            float lx = 0.2f;
            _limbs[0] = MakeLimb(_body, new Vector3(-lx, 0.85f, -0.45f), 0.5f, 0.55f, 0.085f, 0.06f, m, _matBelly, 4, 0.14f, _matClaw);
            _limbs[1] = MakeLimb(_body, new Vector3(lx, 0.85f, -0.45f), 0.5f, 0.55f, 0.085f, 0.06f, m, _matBelly, 4, 0.14f, _matClaw);
            _limbs[2] = MakeLimb(_body, new Vector3(-lx, 0.88f, 0.4f), 0.5f, 0.55f, 0.075f, 0.055f, m, _matBelly, 4, 0.14f, _matClaw);
            _limbs[3] = MakeLimb(_body, new Vector3(lx, 0.88f, 0.4f), 0.5f, 0.55f, 0.075f, 0.055f, m, _matBelly, 4, 0.14f, _matClaw);
            _limbs[0].baseZ = 28f; _limbs[1].baseZ = -28f; _limbs[2].baseZ = 28f; _limbs[3].baseZ = -28f;
        }

        private void Animate(bool chasing, float speed)
        {
            float t = Time.time;
            float breathe = 1f + 0.015f * Mathf.Sin(t * 2.2f);
            if (_ribs != null) _ribs.localScale = new Vector3(breathe, 1f, breathe);
            bool tall = kind == Kind.Bacteria;
            float amp = tall ? 32f : 38f;
            for (int i = 0; i < 4; i++)
            {
                // legs and arms swing in opposite pairs; the knee or elbow bends as the limb lifts
                float ph = (i == 0 || i == 3) ? 0f : Mathf.PI;
                float sw = Mathf.Sin(_walk + ph);
                var l = _limbs[i];
                float side = (i % 2 == 0) ? 1f : -1f;
                float bend = Mathf.Max(0f, sw) * (tall ? 38f : 50f) + (tall ? 8f : 25f);
                if (i >= 2 && tall) { l.upper.localRotation = Quaternion.Euler(-sw * amp * 0.8f, 0f, l.baseZ); l.lower.localRotation = Quaternion.Euler(-14f - Mathf.Abs(sw) * 10f, 0f, 0f); }
                else if (tall) { l.upper.localRotation = Quaternion.Euler(sw * amp, 0f, 0f); l.lower.localRotation = Quaternion.Euler(-bend * 0.6f, 0f, 0f); }
                else { l.upper.localRotation = Quaternion.Euler(sw * amp, 0f, l.baseZ); l.lower.localRotation = Quaternion.Euler(-bend - 20f, 0f, -l.baseZ * 0.5f); }
            }
            if (tall && _head != null) _head.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 6f + 8f, Mathf.Sin(t * 0.4f) * 14f, Mathf.Sin(t * 0.9f) * 7f);
            if (!tall)
            {
                if (_jaw != null) _jaw.localRotation = Quaternion.Euler(Mathf.Lerp(8f, 38f + Mathf.Sin(t * 16f) * 10f, chasing ? 1f : 0f), 0f, 0f);
                if (_head != null) _head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4f, Mathf.Sin(t * 0.8f) * 10f, 0f);
                if (_spine != null) _spine.localRotation = Quaternion.Euler(0f, Mathf.Sin(_walk) * 4f, 0f);
                _body.localRotation = Quaternion.Euler(0f, Mathf.Sin(_walk) * 5f, Mathf.Sin(_walk * 0.5f) * 2f);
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

            Animate(_chasing, speed);

            if (!safe && d < 1.0f && pp.y < me.y + 3.2f)
            {
                player.Damage(kind == Kind.Bacteria ? 200f : 45f, kind == Kind.Bacteria ? "The Bacteria got you" : "A Crawler got you");
                _stun = 0.8f;
            }
        }
    }
}
