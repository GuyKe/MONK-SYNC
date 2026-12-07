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
            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.lifetimeLoss = 1f; col.bounce = 0f;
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

        /// <summary>The player's body in two bloody halves, thrown apart along 'sideAxis'. 'fur' is the ape's fur material.</summary>
        public static void Halves(Vector3 centre, Vector3 sideAxis, Material fur)
        {
            var sph = Shapes.Sphere(8, 6); var cyl = Shapes.Cylinder(6);
            for (int h = 0; h < 2; h++)
            {
                float sgn = h == 0 ? -1f : 1f;
                var root = new GameObject(h == 0 ? "Body Half A" : "Body Half B") { layer = 2 };
                root.transform.position = centre + sideAxis * sgn * 0.12f;
                root.transform.rotation = Quaternion.LookRotation(Vector3.Cross(sideAxis, Vector3.up).normalized, Vector3.up);
                var rb = root.AddComponent<Rigidbody>(); rb.mass = 18f; rb.angularDrag = 0.5f;
                root.AddComponent<SphereCollider>().radius = 0.22f;
                // the furry half-torso, with the cut face (meat, a bone and a ring of blood) turned toward the other half
                Shapes.Part(root.transform, sph, fur, new Vector3(sgn * -0.04f, 0f, 0f), new Vector3(0.34f, 0.55f, 0.4f), null, 2, "Half Torso");
                var cut = Shapes.Part(root.transform, cyl, Meat, new Vector3(sgn * 0.08f, 0f, 0f), new Vector3(0.5f, 0.02f, 0.44f), new Vector3(0f, 0f, 90f), 2, "Cut Face");
                Shapes.Part(root.transform, cyl, Blood, new Vector3(sgn * 0.085f, 0f, 0f), new Vector3(0.36f, 0.02f, 0.3f), new Vector3(0f, 0f, 90f), 2, "Cut Blood");
                Shapes.Part(root.transform, cyl, Bone, new Vector3(sgn * 0.1f, 0.02f, -0.05f), new Vector3(0.07f, 0.03f, 0.07f), new Vector3(0f, 0f, 90f), 2, "Spine");
                Shapes.Part(root.transform, cyl, Bone, new Vector3(sgn * 0.1f, 0.08f, 0.1f), new Vector3(0.04f, 0.03f, 0.04f), new Vector3(0f, 0f, 90f), 2, "Rib");
                Shapes.Part(root.transform, sph, Meat, new Vector3(sgn * 0.12f, -0.1f, 0.05f), new Vector3(0.14f, 0.1f, 0.12f), null, 2, "Gut");
                rb.velocity = sideAxis * sgn * 1.6f + Vector3.up * 1.4f;
                rb.angularVelocity = new Vector3(Random.Range(-2f, 2f), Random.Range(-2f, 2f), sgn * 2.5f);
                Object.Destroy(root, 90f);
            }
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
            var drip = new GameObject("Blood Drip"); drip.transform.SetParent(root, false);
            var ps = drip.AddComponent<ParticleSystem>();
            var main = ps.main; main.loop = true; main.startLifetime = 1.4f; main.startSpeed = 0.2f; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.gravityModifier = 1.5f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 150;
            main.startColor = new Color(0.6f, 0.03f, 0.04f);
            var emi = ps.emission; emi.rateOverTime = 22f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.06f;
            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.lifetimeLoss = 1f;
            drip.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.Particle(new Color(0.6f, 0.03f, 0.04f, 1f));
            return root;
        }
    }
}
