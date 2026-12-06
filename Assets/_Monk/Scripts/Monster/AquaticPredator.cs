using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.Monsters
{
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
}
