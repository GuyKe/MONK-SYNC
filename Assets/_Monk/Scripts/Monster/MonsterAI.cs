using Monk.Core;
using Monk.World;
using Monk.Game;
using UnityEngine;

namespace Monk.Monsters
{
    /// <summary>
    /// The stalker's brain: patrol the corridors, investigate noises, chase what it sees or hears. It listens for loud noises
    /// (your microphone, smashed glass, splashes, hard landings): a loud one makes it snap its head toward the sound and
    /// sprint there, faster than you can arm-walk. Heavy footsteps and guttural clicking give it away.
    /// </summary>
    public class MonsterAI : MonoBehaviour
    {
        public enum State { Patrol, Investigate, Chase, Search }

        public NavGrid nav;
        [Tooltip("Patrol route (AI patrol waypoints). Empty = wander.")]
        public Vector3[] waypoints;
        private int _wp = -1;
        public float patrolSpeed = 1.6f, investigateSpeed = 3.4f, chaseSpeed = 8f;
        public float sightRange = 16f, catchRange = 1.5f;
        [Tooltip("When true the player is the monster and this AI is switched off.")]
        public bool disabledAI;

        public static readonly System.Collections.Generic.List<MonsterAI> All = new System.Collections.Generic.List<MonsterAI>();
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public State Current { get; private set; }
        public MonsterRig Rig { get; private set; }

        private Vector3 _goal, _lastKnown;
        private float _timer, _walk, _lookTimer, _chaseUntil, _stepSide;
        private Vector3 _headLook;
        private AudioSource _steps, _voice;
        private bool _hasLook;
        private Vector3 _step;
        private float _repath;

        private void Start()
        {
            Rig = MonsterModel.Build(transform);
            _steps = NewSource(40f);
            _voice = NewSource(45f);
            _voice.clip = Sfx.Clicking();
            _voice.loop = true;
            _voice.volume = 0.5f;
            _voice.Play();
            _goal = transform.position;
            Noise.Heard += OnNoise;
        }

        private void OnDestroy() => Noise.Heard -= OnNoise;

        private AudioSource NewSource(float max)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.spatialBlend = 1f; s.minDistance = 3f; s.maxDistance = max;
            s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = 0f;
            return s;
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private void OnNoise(Vector3 pos, float loudness, NoiseKind kind)
        {
            if (!isActiveAndEnabled || disabledAI || Rig == null) return;
            if (Mathf.Abs(pos.y - transform.position.y) > 8f) return;                 // a different level
            if (Flat(transform.position, pos) > Noise.Range(loudness)) return;
            _lastKnown = pos;
            _headLook = pos;
            _hasLook = true;                                                         // the head snaps toward the sound
            if (loudness >= 0.45f)
            {
                if (Current != State.Chase) _voice.PlayOneShot(Sfx.Growl(), 0.8f);
                Current = State.Chase;
                _chaseUntil = Time.time + 6f;                                        // sprint to the sound
            }
            else if (Current != State.Chase) { Current = State.Investigate; _timer = 8f; }
        }

        private bool CanSee(Transform head)
        {
            Vector3 eye = transform.position + Vector3.up * 2.4f;
            Vector3 to = head.position - eye;
            if (to.magnitude > sightRange) return false;
            if (Mathf.Abs(head.position.y - transform.position.y) > 4f) return false;
            return !Physics.Linecast(eye, head.position, ~(1 << 2), QueryTriggerInteraction.Ignore);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (disabledAI || Rig == null || gm == null || !gm.InGame || Time.deltaTime <= 0f) return;
            float dt = Time.deltaTime;
            Transform head = gm.Head;
            Vector3 me = transform.position;
            if ((me - head.position).sqrMagnitude > 160f * 160f) return;      // far away: asleep

            bool sees = CanSee(head);
            if (sees)
            {
                if (Current != State.Chase) { _voice.PlayOneShot(Sfx.Growl(), 0.9f); }
                Current = State.Chase;
                _chaseUntil = Time.time + 4f;
                _lastKnown = head.position;
            }

            float speed;
            Vector3 target;
            switch (Current)
            {
                case State.Chase:
                    speed = chaseSpeed * GameSettings.AiSpeed;
                    target = sees ? head.position : _lastKnown;
                    if (!sees && (Flat(me, _lastKnown) < 1.5f || Time.time > _chaseUntil)) { Current = State.Search; _timer = 4f; Profile.SetFlag("survivedChase"); }
                    break;
                case State.Investigate:
                    speed = investigateSpeed * GameSettings.AiSpeed;
                    target = _lastKnown;
                    if (Flat(me, _lastKnown) < 1.5f) { Current = State.Search; _timer = 3f; }
                    break;
                case State.Search:
                    speed = 0f; target = me;
                    _timer -= dt;
                    if (_timer <= 0f) { Current = State.Patrol; nav.RandomFree(out _goal); }
                    break;
                default:
                    speed = patrolSpeed * GameSettings.AiSpeed;
                    if (Flat(me, _goal) < 1.5f || _timer <= 0f)
                    {
                        if (waypoints != null && waypoints.Length > 0) { _wp = (_wp + 1 + Random.Range(0, 2)) % waypoints.Length; _goal = waypoints[_wp]; }
                        else nav.RandomFar(me, 25f, out _goal);
                        _timer = 30f;
                    }
                    _timer -= dt;
                    target = _goal;
                    break;
            }

            if (speed > 0f) Move(target, speed, sees, dt);

            // Claws reaching up through an open vent grate.
            if (VentSystem.ClawReach(me, head.position) && !gm.PlayerProtected) { _voice.PlayOneShot(Sfx.Roar(), 1f); Current = State.Search; _timer = 5f; gm.PlayerDowned("Clawed through a vent"); }

            // Catch.
            if (Flat(me, head.position) < catchRange && Mathf.Abs(head.position.y - me.y - 1.2f) < 2.6f && !gm.PlayerProtected)
            {
                _voice.PlayOneShot(Sfx.Roar(), 1f);
                Current = State.Search; _timer = 5f;
                gm.PlayerDowned("Caught by the stalker");
            }

            // Look where the sound came from, else where it is walking.
            Vector3 look = _hasLook ? _headLook : target;
            Vector3 dir = look - Rig.head.position;
            if (dir.sqrMagnitude > 0.01f)
                Rig.head.rotation = Quaternion.Slerp(Rig.head.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), dt * (_hasLook ? 14f : 4f));
            if (_hasLook) { _lookTimer += dt; if (_lookTimer > 1.5f) { _hasLook = false; _lookTimer = 0f; } }

            float stride = Mathf.Clamp01(speed / chaseSpeed + 0.15f);
            MonsterModel.Animate(Rig, _walk, speed > 0f ? stride : 0.1f, Current == State.Chase ? 0.5f + 0.5f * Mathf.Sin(Time.time * 12f) : 0.1f, Time.time, Current == State.Chase ? 1.5f : 0.6f);
            _voice.volume = Current == State.Chase ? 0.9f : 0.5f;
            _voice.pitch = Current == State.Chase ? 1.3f : 1f;
        }

        private void Move(Vector3 target, float speed, bool direct, float dt)
        {
            Vector3 me = transform.position;
            Vector3 step = target;
            _repath -= dt;
            if (!direct || Physics.Linecast(me + Vector3.up * 1f, new Vector3(target.x, me.y + 1f, target.z), ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                if (_repath <= 0f)
                {
                    _repath = 0.3f;
                    if (!nav.NextStep(me, target, 9000, out _step)) { if (Current == State.Patrol) _timer = 0f; _step = me; }
                }
                step = _step;
            }
            Vector3 d = step - me; d.y = 0f;
            if (d.sqrMagnitude < 0.0004f) return;
            d.Normalize();
            Vector3 np = me + d * speed * dt;
            np.y = nav.origin.y;
            transform.position = np;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * 7f);

            float before = _walk;
            _walk += speed * dt * 1.5f;
            if (Mathf.Floor(before / Mathf.PI) != Mathf.Floor(_walk / Mathf.PI))
                _steps.PlayOneShot(Sfx.Footstep(), Mathf.Lerp(0.5f, 1f, speed / chaseSpeed));     // heavy footsteps
        }
    }
}
