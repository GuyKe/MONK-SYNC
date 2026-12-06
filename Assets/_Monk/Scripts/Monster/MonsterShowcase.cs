using Monk.Avatar;
using Monk.Core;
using Monk.World;
using UnityEngine;

namespace Monk.Monsters
{
    /// <summary>
    /// A live exhibit in the Monster Room: the monster's real model, animated. The button beside it steps through what it does
    /// (idle, patrol, chase...), and the sign tells you its perks and weaknesses.
    /// </summary>
    public class MonsterShowcase : MonoBehaviour
    {
        public enum Kind { Stalker, Predator, Mutant }

        public Kind kind;
        public Pad nextPad;
        public ShapeText mode;
        public float scale = 0.55f;

        private MonsterRig _rig;
        private Transform[] _seg;
        private ApeRig _ape;
        private int _state;
        private float _walk;

        private static readonly string[][] Names =
        {
            new[] { "IDLE: LISTENING", "PATROL", "INVESTIGATE A NOISE", "CHASE" },
            new[] { "CRUISING", "HUNTING A SPLASH" },
            new[] { "LURKING", "HUNTING" },
        };

        private void Start()
        {
            if (kind == Kind.Stalker)
            {
                _rig = MonsterModel.Build(transform);
                _rig.root.localScale = Vector3.one * scale;
            }
            else if (kind == Kind.Predator)
            {
                var sph = Shapes.Sphere(8, 6);
                var skin = Mats.Lit(new Color(0.08f, 0.1f, 0.12f), 0.7f, 0f, null, "pred_skin");
                var eye = Mats.Emissive(new Color(0.9f, 1f, 0.9f), 4f);
                _seg = new Transform[9];
                for (int i = 0; i < _seg.Length; i++)
                {
                    float k = 1f - i / 9f;
                    _seg[i] = Shapes.Part(transform, sph, skin, Vector3.zero, new Vector3(1.3f * k + 0.3f, 1.1f * k + 0.3f, 2f) * 0.5f, null, 0, "Segment").transform;
                }
                Shapes.Part(_seg[0], sph, eye, new Vector3(-0.2f, 0.15f, 0.45f), Vector3.one * 0.12f, null, 0, "Eye");
                Shapes.Part(_seg[0], sph, eye, new Vector3(0.2f, 0.15f, 0.45f), Vector3.one * 0.12f, null, 0, "Eye");
            }
            else
            {
                var mats = ApeMaterials.Create(new Color(0.3f, 1f, 0.35f));
                mats.fur.EnableKeyword("_EMISSION");
                mats.fur.SetColor("_EmissionColor", new Color(0.2f, 1f, 0.3f) * 1.4f);
                _ape = ApeModel.BuildStatic(transform, mats, 1f);
                _ape.bodyRoot.parent.localPosition = new Vector3(0f, 1.05f, 0f);
            }
            if (nextPad != null) nextPad.onPress = () => { _state = (_state + 1) % Names[(int)kind].Length; Refresh(); };
            Refresh();
        }

        private void Refresh() { if (mode != null) mode.Text = "NOW: " + Names[(int)kind][_state]; }

        private void Update()
        {
            float t = Time.time;
            if (kind == Kind.Stalker && _rig != null)
            {
                float speed = _state == 0 ? 0f : _state == 1 ? 1.6f : _state == 2 ? 3.4f : 8f;
                _walk += speed * Time.deltaTime * 1.5f;
                float stride = Mathf.Clamp01(speed / 8f + 0.12f);
                float jaw = _state == 3 ? 0.5f + 0.5f * Mathf.Sin(t * 12f) : _state == 2 ? 0.25f : 0.1f;
                MonsterModel.Animate(_rig, _walk, speed > 0f ? stride : 0.1f, jaw, t, _state == 3 ? 1.5f : 0.6f);
                // head: it snaps toward a "sound" when investigating
                float yaw = _state == 2 ? Mathf.Sign(Mathf.Sin(t * 0.6f)) * 55f : Mathf.Sin(t * 0.5f) * 15f;
                _rig.head.localRotation = Quaternion.Euler(0f, yaw, 0f);
                // it paces back and forth on its pedestal
                float walkSpan = speed > 0f ? Mathf.Sin(t * 0.6f) * 1.2f : 0f;
                _rig.root.localPosition = new Vector3(0f, 0f, walkSpan);
                _rig.root.localRotation = Quaternion.Euler(0f, speed > 0f ? (Mathf.Cos(t * 0.6f) > 0 ? 0f : 180f) : 0f, 0f);
            }
            else if (kind == Kind.Predator && _seg != null)
            {
                float speed = _state == 0 ? 1.6f : 6f;
                float ph = t * speed;
                for (int i = 0; i < _seg.Length; i++)
                {
                    float k = i * 0.7f;
                    _seg[i].localPosition = new Vector3(Mathf.Sin(ph - k) * (_state == 0 ? 0.5f : 0.9f), Mathf.Sin(ph * 0.5f - k) * 0.12f, -i * 0.62f);
                    _seg[i].localRotation = Quaternion.Euler(0f, Mathf.Cos(ph - k) * 18f, 0f);
                }
            }
            else if (_ape != null)
            {
                float speed = _state == 0 ? 0.5f : 4f;
                _walk += speed * Time.deltaTime * 3f;
                _ape.bodyRoot.localRotation = Quaternion.Euler(Mathf.Sin(_walk) * (_state == 0 ? 2f : 14f), 0f, Mathf.Sin(_walk * 0.5f) * 4f);
                _ape.bodyRoot.parent.localPosition = new Vector3(0f, 1.05f + (_state == 0 ? 0f : Mathf.Abs(Mathf.Sin(_walk)) * 0.15f), 0f);
                float a = Mathf.Sin(_walk) * (_state == 0 ? 0.05f : 0.35f);
                _ape.armL.Pose(_ape.shoulderL, new Vector3(-0.4f, -0.45f, 0.12f + a), new Vector3(-0.3f, -0.2f, -0.6f));
                _ape.armR.Pose(_ape.shoulderR, new Vector3(0.4f, -0.45f, 0.12f - a), new Vector3(0.3f, -0.2f, -0.6f));
                _ape.handL.localPosition = new Vector3(-0.4f, -0.47f, 0.12f + a);
                _ape.handR.localPosition = new Vector3(0.4f, -0.47f, 0.12f - a);
            }
        }
    }
}
