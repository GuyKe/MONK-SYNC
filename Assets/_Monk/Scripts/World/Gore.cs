using Monk.Core;
using UnityEngine;

namespace Monk.World
{
    /// <summary>Blood, bone and meat, made from low-poly shapes: sprays, splats on surfaces, pools, and a body cut in half.</summary>
    public static class Gore
    {
        private static Material _blood, _bone, _meat;
        public static Material Blood => _blood != null ? _blood : _blood = Mats.Lit(new Color(0.5f, 0.02f, 0.03f), 0.85f, 0f, null, "gore_blood");
        public static Material Bone => _bone != null ? _bone : _bone = Mats.Lit(new Color(0.93f, 0.89f, 0.78f), 0.4f, 0f, null, "gore_bone");
        public static Material Meat => _meat != null ? _meat : _meat = Mats.Lit(new Color(0.72f, 0.1f, 0.12f), 0.6f, 0f, null, "gore_meat");

        /// <summary>A spray of blood droplets from a point, aimed along dir.</summary>
        public static void Burst(Vector3 pos, Vector3 dir, int count, float speed = 6f)
        {
            var go = new GameObject("Blood Spray");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.001f ? dir : Vector3.up);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.duration = 0.5f; main.startLifetime = 1.6f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed); main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.1f);
            main.gravityModifier = 1.3f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 400;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.02f, 0.03f), new Color(0.8f, 0.05f, 0.05f));
            var emi = ps.emission; emi.rateOverTime = 0f; emi.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 38f; shape.radius = 0.1f;
            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.lifetimeLoss = 1f; col.bounce = 0f; col.sendCollisionMessages = true; col.collidesWith = ~(1 << 2);
            go.AddComponent<BloodDrips>().chance = 0.06f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.Particle(new Color(0.6f, 0.03f, 0.04f, 1f));
            ps.Play();
            Object.Destroy(go, 4f);
        }

        /// <summary>A blood splat stuck to a surface (child of 'parent', so it moves with a door), with a few droplets around it.</summary>
        public static void Splat(Transform parent, Vector3 pos, Vector3 normal, float size)
        {
            var sph = Shapes.Sphere(6, 4);
            for (int i = 0; i < 5; i++)
            {
                float s = i == 0 ? size : size * Random.Range(0.1f, 0.35f);
                Vector3 off = i == 0 ? Vector3.zero : Random.insideUnitSphere * size * 1.1f;
                off -= Vector3.Project(off, normal);
                var go = Shapes.Part(parent, sph, Blood, Vector3.zero, new Vector3(s, s * Random.Range(0.6f, 1.2f), 0.012f), null, 0, "Blood Splat");
                go.transform.SetPositionAndRotation(pos + off + normal * (0.008f + i * 0.001f), Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.value * 360f));
                Object.Destroy(go, 120f);
            }
        }

        /// <summary>A pool of blood on the floor that spreads out.</summary>
        public static void Pool(Vector3 floorPos, float radius)
        {
            var go = Shapes.Part(null, Shapes.Cylinder(12), Blood, floorPos + Vector3.up * 0.012f, new Vector3(0.1f, 0.01f, 0.1f), null, 0, "Blood Pool");
            go.transform.position = floorPos + Vector3.up * 0.012f;
            var bp = go.AddComponent<BloodPool>(); bp.radius = radius;
        }

        /// <summary>The bleeding end of a crushed-off arm (built 0.2 m wide, pointing along +Z): torn flesh, a bone tip, and dripping blood.</summary>
        public static Transform MakeStump(Transform parent)
        {
            var root = new GameObject("Arm Stump") { layer = 2 }.transform;
            root.SetParent(parent, false);
            var sph = Shapes.Sphere(8, 6); var cyl = Shapes.Cylinder(6);
            Shapes.Part(root, sph, Blood, new Vector3(0f, 0f, -0.005f), new Vector3(0.25f, 0.25f, 0.08f), null, 2, "Blood Ring");
            Shapes.Part(root, sph, Meat, new Vector3(0f, 0f, 0.012f), new Vector3(0.19f, 0.19f, 0.06f), null, 2, "Torn Flesh");
            Shapes.Part(root, sph, Meat, new Vector3(0.05f, -0.03f, 0.03f), new Vector3(0.07f, 0.05f, 0.05f), null, 2, "Flesh Shred");
            Shapes.Part(root, cyl, Bone, new Vector3(0.01f, 0.01f, 0.05f), new Vector3(0.05f, 0.06f, 0.05f), new Vector3(90f, 0f, 0f), 2, "Bone");
            Shapes.Part(root, cyl, Bone, new Vector3(-0.045f, -0.02f, 0.035f), new Vector3(0.028f, 0.04f, 0.028f), new Vector3(90f, 0f, 12f), 2, "Bone Splinter");
            MakeDrip(root, 22f, 1f);
            return root;
        }

        private static readonly System.Collections.Generic.Queue<GameObject> _spots = new System.Collections.Generic.Queue<GameObject>();
        private static Mesh _spotMesh;

        /// <summary>A small spot of blood left where a drop landed. Only the newest ~120 are kept.</summary>
        public static void FloorSpot(Vector3 pos, Vector3 normal)
        {
            if (_spotMesh == null) _spotMesh = Shapes.Sphere(6, 4);
            float s = Random.Range(0.04f, 0.13f);
            var go = Shapes.Part(null, _spotMesh, Blood, pos, new Vector3(s, s * Random.Range(0.6f, 1.3f), 0.01f), null, 0, "Blood Spot");
            go.transform.SetPositionAndRotation(pos + normal * 0.006f, Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.value * 360f));
            _spots.Enqueue(go);
            while (_spots.Count > 120) { var old = _spots.Dequeue(); if (old != null) Object.Destroy(old); }
        }

        /// <summary>Blood dripping from a point (a stump, a severed limb); every drop that lands leaves a spot on the floor.</summary>
        public static GameObject MakeDrip(Transform parent, float rate, float spotChance)
        {
            var drip = new GameObject("Blood Drip"); drip.transform.SetParent(parent, false);
            var ps = drip.AddComponent<ParticleSystem>();
            var main = ps.main; main.loop = true; main.startLifetime = 1.6f; main.startSpeed = 0.2f; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.gravityModifier = 1.5f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 150;
            main.startColor = new Color(0.6f, 0.03f, 0.04f);
            var emi = ps.emission; emi.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.06f;
            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.lifetimeLoss = 1f; col.sendCollisionMessages = true; col.collidesWith = ~(1 << 2);
            drip.AddComponent<BloodDrips>().chance = spotChance;
            drip.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.Particle(new Color(0.6f, 0.03f, 0.04f, 1f));
            return drip;
        }
    }
}
