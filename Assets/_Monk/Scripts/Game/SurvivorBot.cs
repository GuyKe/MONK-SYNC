using Monk.Avatar;
using Monk.Core;
using Monk.Monsters;
using UnityEngine;

namespace Monk.Game
{
    /// <summary>
    /// A stand-in for another player while the game is single-player: an ape that wanders the zone, runs from threats and,
    /// in Infection, turns into a glowing Mutant Ape that hunts survivors. They glow through walls when you sonar-ping.
    /// </summary>
    public class SurvivorBot : MonoBehaviour
    {
        public NavGrid nav;
        public bool Mutant { get; private set; }
        public bool Alive { get; private set; } = true;

        private ApeMaterials _mats;
        private ApeRig _rig;
        private GameObject _ghost;
        private float _ghostUntil, _repath;
        private Vector3 _goal, _step;
        private float _wobble;
        private Material _sonar;

        public static SurvivorBot Create(NavGrid nav, Vector3 pos, Color fur, bool mutant, Material sonar)
        {
            var go = new GameObject(mutant ? "Mutant Ape" : "Survivor");
            go.transform.position = pos;
            var bot = go.AddComponent<SurvivorBot>();
            bot.nav = nav;
            bot._sonar = sonar;
            bot._mats = ApeMaterials.Create(fur);
            bot._rig = ApeModel.BuildStatic(go.transform, bot._mats, 1.0f);
            bot._rig.bodyRoot.parent.localPosition = new Vector3(0f, 1.05f, 0f);
            bot.MakeGhost();
            if (mutant) bot.Infect();
            bot._goal = pos; bot._step = pos;
            return bot;
        }

        private void MakeGhost()
        {
            _ghost = new GameObject("Sonar Ghost");
            _ghost.transform.SetParent(transform, false);
            var sph = Shapes.Sphere(8, 6);
            Shapes.Part(_ghost.transform, sph, _sonar, new Vector3(0f, 1.05f, 0f), new Vector3(0.9f, 0.95f, 0.7f));
            Shapes.Part(_ghost.transform, sph, _sonar, new Vector3(0f, 1.55f, 0.05f), new Vector3(0.45f, 0.45f, 0.45f));
            _ghost.SetActive(false);
        }

        public void Highlight(float seconds) { _ghostUntil = Time.time + seconds; _ghost.SetActive(true); }

        public void Infect()
        {
            if (Mutant) return;
            Mutant = true;
            _mats.fur.color = new Color(0.3f, 1f, 0.35f);
            _mats.fur.EnableKeyword("_EMISSION");
            if (_mats.fur.HasProperty("_EmissionColor")) _mats.fur.SetColor("_EmissionColor", new Color(0.2f, 1f, 0.3f) * 1.4f);
            AudioSource.PlayClipAtPoint(Sfx.Growl(), transform.position, 0.7f);
        }

        public void Tag()
        {
            Alive = false;
            AudioSource.PlayClipAtPoint(Sfx.Pickup(), transform.position, 0.8f);
            gameObject.SetActive(false);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (!Alive || gm == null || nav == null) return;
            if (_ghost.activeSelf && Time.time > _ghostUntil) _ghost.SetActive(false);
            float dt = Time.deltaTime;
            Vector3 me = transform.position, pp = gm.Head.position;
            _repath -= dt;

            Vector3 target = _goal;
            float speed = 3.6f;
            if (Mutant)
            {
                // chase the nearest survivor (or you)
                speed = 4.6f;
                float best = Vector3.Distance(me, new Vector3(pp.x, me.y, pp.z));
                target = new Vector3(pp.x, me.y, pp.z);
                foreach (var b in gm.Bots)
                    if (b != null && b.Alive && !b.Mutant && Vector3.Distance(me, b.transform.position) < best) { best = Vector3.Distance(me, b.transform.position); target = b.transform.position; }
            }
            else
            {
                // run from the monster (you, in monster mode) and from mutants
                Vector3 threat = Vector3.zero; float tdist = 24f; bool scared = false;
                if (gm.CurrentMode == Mode.BeTheMonster && Vector3.Distance(me, pp) < tdist) { threat = pp; tdist = Vector3.Distance(me, pp); scared = true; }
                foreach (var b in gm.Bots)
                    if (b != null && b.Alive && b.Mutant && Vector3.Distance(me, b.transform.position) < tdist) { threat = b.transform.position; tdist = Vector3.Distance(me, b.transform.position); scared = true; }
                if (scared)
                {
                    speed = 4.4f;
                    if (_repath <= 0f) { nav.RandomFar(threat, 40f, out _goal); }
                }
                else if (Vector3.Distance(me, _goal) < 2f) nav.RandomNear(me, 30f, out _goal);
                target = _goal;
            }

            if (_repath <= 0f)
            {
                _repath = 0.35f;
                if (!nav.NextStep(me, target, 6000, out _step)) _step = me;
            }
            Vector3 d = _step - me; d.y = 0f;
            if (d.sqrMagnitude > 0.0004f)
            {
                d.Normalize();
                transform.position = me + d * speed * dt;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * 8f);
                _wobble += dt * speed * 3f;
                _rig.bodyRoot.localRotation = Quaternion.Euler(Mathf.Sin(_wobble) * 4f, 0f, Mathf.Sin(_wobble * 0.5f) * 3f);
            }
        }
    }
}
