using System.Collections.Generic;
using Monk.Core;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// A crushed hand: the normal hand is hidden and replaced by a flattened bloody mass with broken bones sticking out.
    /// It drips blood for a while, then heals.
    /// </summary>
    public class CrushedArm : MonoBehaviour
    {
        public float duration = 60f;
        private readonly List<Renderer> _hidden = new List<Renderer>();
        private readonly List<GameObject> _made = new List<GameObject>();
        private float _t;

        public static void Attach(Transform hand, float duration)
        {
            var c = hand.GetComponent<CrushedArm>();
            if (c != null) { c._t = 0f; return; }
            hand.gameObject.AddComponent<CrushedArm>().duration = duration;
        }

        private void Start()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.enabled) { _hidden.Add(r); r.enabled = false; }
            var sph = Shapes.Sphere(8, 6); var cyl = Shapes.Cylinder(6);
            void Add(GameObject g) => _made.Add(g);
            // the flattened, split-open hand
            Add(Shapes.Part(transform, sph, Gore.Blood, new Vector3(0f, -0.01f, 0.02f), new Vector3(0.26f, 0.045f, 0.24f), null, 0, "Crushed Hand"));
            Add(Shapes.Part(transform, sph, Gore.Meat, new Vector3(0.02f, 0.012f, 0.03f), new Vector3(0.2f, 0.04f, 0.17f), new Vector3(0f, 25f, 0f), 0, "Torn Flesh"));
            Add(Shapes.Part(transform, sph, Gore.Meat, new Vector3(-0.06f, 0.02f, -0.05f), new Vector3(0.1f, 0.035f, 0.08f), null, 0, "Torn Flesh"));
            // shattered finger bones fanning out of it, and a long white bone through the wrist
            for (int i = 0; i < 5; i++)
            {
                float a = -60f + i * 30f;
                var b = Shapes.Part(transform, cyl, Gore.Bone, new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.1f, 0.03f, 0.1f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.06f),
                    new Vector3(0.022f, 0.09f + 0.02f * (i % 2), 0.022f), new Vector3(90f + Random.Range(-15f, 15f), a, 0f), 0, "Finger Bone");
                Add(b);
                Add(Shapes.Part(b.transform, sph, Gore.Bone, new Vector3(0f, 1f, 0f), new Vector3(1.5f, 0.3f, 1.5f), null, 0, "Knuckle"));
            }
            Add(Shapes.Part(transform, cyl, Gore.Bone, new Vector3(0.03f, 0.05f, -0.1f), new Vector3(0.04f, 0.14f, 0.04f), new Vector3(70f, 12f, 10f), 0, "Broken Radius"));
            Add(Shapes.Part(transform, sph, Gore.Meat, new Vector3(0.03f, 0.04f, -0.07f), new Vector3(0.09f, 0.05f, 0.07f), null, 0, "Wrist Wound"));

            // blood dripping from it
            var drip = new GameObject("Blood Drip"); drip.transform.SetParent(transform, false); drip.transform.localPosition = new Vector3(0f, -0.02f, 0.03f);
            var ps = drip.AddComponent<ParticleSystem>();
            var main = ps.main; main.loop = true; main.startLifetime = 1.4f; main.startSpeed = 0.15f; main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
            main.gravityModifier = 1.5f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 100;
            main.startColor = new Color(0.6f, 0.03f, 0.04f);
            var emi = ps.emission; emi.rateOverTime = 14f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.06f;
            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.lifetimeLoss = 1f;
            drip.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.Particle(new Color(0.6f, 0.03f, 0.04f, 1f));
            Add(drip);
        }

        private void Update()
        {
            _t += Time.deltaTime;
            if (_t > duration) Destroy(this);
        }

        private void OnDestroy()
        {
            foreach (var g in _made) if (g != null) Destroy(g);
            foreach (var r in _hidden) if (r != null) r.enabled = true;
        }
    }
}
