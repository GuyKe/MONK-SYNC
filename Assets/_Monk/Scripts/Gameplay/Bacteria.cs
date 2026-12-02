using Monk.Audio;
using Monk.Cosmetics;
using Monk.World;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>
    /// The Bacteria of Level 0: tall, large, black stick-figure humanoids, all identical. They wander the rooms and
    /// hunt you when you come near. They are the only threat in the level.
    /// </summary>
    public class Bacteria : MonoBehaviour, IShootable
    {
        public Material template;
        public PlayerHealth player;
        public float roamSpeed = 1.8f, chaseSpeed = 4.6f, senseRange = 26f, loseRange = 55f;

        private Transform _legL, _legR, _armL, _armR, _body;
        private bool _chasing;
        private float _walk, _yaw, _repath;
        private Vector3 _goal, _step;
        private bool _hasStep;

        public float minSpawnDistance = 100f;
        [Tooltip("A frozen copy for a statue: it builds the model, strikes a running pose and does nothing else.")]
        public bool statue;
        public int hitPoints = 5;

        private int _hp;
        private bool _dead;
        private float _stun, _respawnAt;

        public bool Alive => !_dead && !statue && isActiveAndEnabled;
        public float HitRadius => 0.5f;
        public int HitPoints => 3;
        public Vector3 HitPoint(int i) => transform.position + Vector3.up * (0.9f + i * 0.85f);

        public void Hit(int damage)
        {
            if (_dead) return;
            _hp -= damage;
            _stun = 0.5f;
            if (_hp <= 0)
            {
                _dead = true;
                _body.gameObject.SetActive(false);
                _respawnAt = Time.time + 25f;
                PlayerWallet.Add(20);
            }
        }

        private void OnEnable() { if (!statue) Shootables.All.Add(this); }
        private void OnDisable() { Shootables.All.Remove(this); }

        private System.Collections.IEnumerator Start()
        {
            Build();
            _hp = hitPoints;
            _goal = transform.position;
            _step = transform.position;
            if (statue)
            {
                _legL.localRotation = Quaternion.Euler(38f, 0f, 0f);
                _legR.localRotation = Quaternion.Euler(-38f, 0f, 0f);
                _armL.localRotation = Quaternion.Euler(-50f, 0f, 6f);
                _armR.localRotation = Quaternion.Euler(50f, 0f, -6f);
                _body.localRotation = Quaternion.Euler(20f, 0f, 0f);
                yield break;
            }
            // Wait until you have been placed at your start, then appear well away from you.
            var spawn = player != null ? player.GetComponent<RandomSpawn>() : null;
            while (spawn != null && !spawn.Done) yield return null;
            var nav = Level0Nav.Instance;
            if (nav != null && player != null && nav.RandomFar(player.BodyPosition, minSpawnDistance, out var p))
            {
                transform.position = p;
                _goal = p;
                _step = p;
            }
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

        private void Build()
        {
            var m = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = new Color(0.01f, 0.01f, 0.012f);
            m.mainTexture = null;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);

            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _body.localRotation = Quaternion.Euler(9f, 0f, 0f);    // a slight stoop under the ceiling

            // A thin torso, a small smooth head, spindly limbs: a stick figure, 2.8 m tall.
            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(torso.GetComponent<Collider>());
            torso.transform.SetParent(_body, false);
            torso.transform.localPosition = new Vector3(0f, 1.95f, 0f);
            torso.transform.localScale = new Vector3(0.2f, 0.62f, 0.13f);
            torso.GetComponent<MeshRenderer>().sharedMaterial = m;
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(_body, false);
            head.transform.localPosition = new Vector3(0f, 2.68f, 0.03f);
            head.transform.localScale = new Vector3(0.2f, 0.26f, 0.22f);
            head.GetComponent<MeshRenderer>().sharedMaterial = m;
            var neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(neck.GetComponent<Collider>());
            neck.transform.SetParent(_body, false);
            neck.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            neck.transform.localScale = new Vector3(0.06f, 0.12f, 0.06f);
            neck.GetComponent<MeshRenderer>().sharedMaterial = m;

            _legL = Limb(_body, new Vector3(-0.1f, 1.4f, 0f), 1.4f, 0.09f, m);
            _legR = Limb(_body, new Vector3(0.1f, 1.4f, 0f), 1.4f, 0.09f, m);
            _armL = Limb(_body, new Vector3(-0.23f, 2.4f, 0f), 1.45f, 0.07f, m);
            _armR = Limb(_body, new Vector3(0.23f, 2.4f, 0f), 1.45f, 0.07f, m);
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private void Update()
        {
            var nav = Level0Nav.Instance;
            if (nav == null || player == null || Time.deltaTime <= 0f) return;
            float dt = Time.deltaTime;
            if (_dead)
            {
                if (Time.time < _respawnAt) return;
                _dead = false;
                _hp = hitPoints;
                _body.gameObject.SetActive(true);
                if (nav.RandomFar(player.BodyPosition, minSpawnDistance, out var rp)) { transform.position = rp; _goal = rp; _step = rp; }
            }
            Vector3 me = transform.position, pp = player.BodyPosition;
            float d = Flat(me, pp);

            if (d < senseRange) _chasing = true;
            else if (d > loseRange) _chasing = false;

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

            float speed = _chasing ? chaseSpeed : roamSpeed;
            if (_stun > 0f) { _stun -= dt; speed = 0f; }
            if (_hasStep && speed > 0f)
            {
                Vector3 dir = _step - me; dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    dir.Normalize();
                    transform.position = me + dir * speed * dt;
                    _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, dt * 6f);
                    _walk += speed * dt * 2.2f;
                }
            }
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            float sw = Mathf.Sin(_walk) * 32f;
            _legL.localRotation = Quaternion.Euler(sw, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(-sw, 0f, 0f);
            _armL.localRotation = Quaternion.Euler(-sw * 0.8f, 0f, 4f);
            _armR.localRotation = Quaternion.Euler(sw * 0.8f, 0f, -4f);

            if (d < 1.0f && pp.y < me.y + 3.2f)
            {
                player.Damage(200f, "The Bacteria got you");
                _chasing = false;
                _repath = 0f;
                nav.RandomNear(me, 40f, out _goal);
            }
        }
    }
}
