using System.Collections.Generic;
using Monk.Core;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        /// <summary>
        /// The exit balcony: a golden-hour sunset over a wide meadow far below. Grass blades sway in the breeze, trees rock,
        /// flags and wind chimes flutter, leaves and a little snow drift past. (Fall off and you wake up back in the lobby.)
        /// </summary>
        private static void BuildBalcony(Transform root)
        {
            var g = Group(root, "Exit Balcony");
            var rng = new System.Random(Seed + 21);
            float meadowY = OutY - 12.5f;

            // the sunset: a low orange sun over the horizon to the south-west, and a purple-orange sky
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(root, false);
            sunGo.transform.rotation = Quaternion.LookRotation(new Vector3(0.5f, -0.1f, 0.85f));
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional; _sun.intensity = 0.9f; _sun.color = new Color(1f, 0.55f, 0.26f); _sun.shadows = LightShadows.None;
            RenderSettings.sun = _sun;
            var sky = new Material(Shader.Find("Skybox/Procedural") ?? Shader.Find("Standard"));
            if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.78f, 0.42f, 0.5f));
            if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(0.35f, 0.25f, 0.3f));
            if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 1.9f);
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.1f);
            if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.08f);
            RenderSettings.skybox = sky;

            // the meadow, hills and far mountains
            Box(g, "Meadow", new Vector3(-125f, meadowY, -115f), new Vector3(170f, 1f, 130f), A.Meadow, 6f, true, SurfaceKind.Grass, 0.05f);
            Box(g, "Meadow", new Vector3(-190f, meadowY, -20f), new Vector3(60f, 1f, 90f), A.Meadow, 6f, true, SurfaceKind.Grass, 0.05f);
            var sph = Shapes.Sphere(12, 8);
            foreach (var (hx, hz, hr) in new[] { (-150f, -130f, 55f), (-100f, -170f, 70f), (-60f, -120f, 40f), (-190f, -90f, 45f), (-130f, -60f, 30f) })
                Shape(g, "Hill", sph, A.Meadow, new Vector3(hx, meadowY - hr * 0.1f, hz), new Vector3(hr * 2f, hr * 0.7f, hr * 2f));
            var mtn = Tint(A.ConcreteDark, new Color(0.35f, 0.25f, 0.4f));
            foreach (var (mx, mz, ms) in new[] { (-250f, -230f, 140f), (-170f, -260f, 190f), (-60f, -270f, 150f), (-300f, -150f, 120f) })
                Shape(g, "Mountain", Shapes.Cone(7), mtn, new Vector3(mx, meadowY + ms * 0.3f, mz), new Vector3(ms * 1.4f, ms, ms * 1.4f));

            // grass blades, merged into one mesh, swaying in the wind shader
            var cone = Shapes.Cone(3);
            var blades = new List<(Mesh, Matrix4x4)>();
            for (int i = 0; i < 2600; i++)
            {
                float x = -60f - (float)rng.NextDouble() * 120f, z = -48f - (float)rng.NextDouble() * 110f;
                float h = 0.5f + (float)rng.NextDouble() * 0.9f;
                blades.Add((cone, Matrix4x4.TRS(new Vector3(x, meadowY + 0.5f + h * 0.5f, z), Quaternion.Euler((float)rng.NextDouble() * 12f - 6f, (float)rng.NextDouble() * 360f, 0f), new Vector3(0.28f, h, 0.28f))));
            }
            MergeMeshes(g, "Swaying Grass", blades, A.GrassBlades);

            // pine trees that rock in the breeze
            for (int i = 0; i < 26; i++)
            {
                float x = -70f - (float)rng.NextDouble() * 110f, z = -55f - (float)rng.NextDouble() * 100f, s = 0.8f + (float)rng.NextDouble() * 1.2f;
                var tree = new GameObject("Pine"); tree.transform.SetParent(g, false); tree.transform.position = new Vector3(x, meadowY + 0.5f, z);
                Shape(tree.transform, "Trunk", Shapes.Cylinder(6), A.Beam, tree.transform.position + Vector3.up * 1.5f * s, new Vector3(0.6f, 3f, 0.6f) * s);
                for (int k = 0; k < 3; k++) Shape(tree.transform, "Boughs", Shapes.Cone(7), A.Pine, tree.transform.position + Vector3.up * (3f + k * 2.2f) * s, new Vector3(5f - k * 1.2f, 3.4f, 5f - k * 1.2f) * s);
                var sw = tree.AddComponent<Sway>(); sw.axis = Vector3.forward; sw.degrees = 2.2f; sw.speed = 0.7f + (float)rng.NextDouble() * 0.3f;
            }

            // flags and wind chimes on the balcony
            for (int i = 0; i < 4; i++)
            {
                float fx = -93f + i * 9.5f;
                Box(g, "Flag Pole", new Vector3(fx, OutY + 3f, -38.8f), new Vector3(0.12f, 6f, 0.12f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
                var pivot = new GameObject("Flag"); pivot.transform.SetParent(g, false); pivot.transform.position = new Vector3(fx, OutY + 5.2f, -38.8f);
                Box(pivot.transform, "Flag Cloth", pivot.transform.position + new Vector3(1.0f, 0f, 0f), new Vector3(2f, 1.2f, 0.04f), Tint(A.Fabric, i % 2 == 0 ? new Color(0.75f, 0.15f, 0.12f) : new Color(0.95f, 0.8f, 0.3f)), 1f, false);
                var sw = pivot.AddComponent<Sway>(); sw.axis = Vector3.up; sw.degrees = 14f; sw.speed = 2.2f; sw.gustiness = 0.8f;
            }
            for (int i = 0; i < 3; i++)
            {
                float cx = -88f + i * 12f;
                var chime = new GameObject("Wind Chime"); chime.transform.SetParent(g, false); chime.transform.position = new Vector3(cx, OutY + 4.4f, -22.2f);
                Box(chime.transform, "Chime Bar", new Vector3(cx, OutY + 4.4f, -22.2f), new Vector3(0.6f, 0.05f, 0.05f), A.Steel, 1f, false);
                for (int k = 0; k < 5; k++) Box(chime.transform, "Chime", new Vector3(cx - 0.24f + k * 0.12f, OutY + 3.9f - (k % 2) * 0.15f, -22.2f), new Vector3(0.03f, 0.7f - (k % 3) * 0.12f, 0.03f), A.Steel, 1f, false);
                var sw = chime.AddComponent<Sway>(); sw.axis = Vector3.right; sw.degrees = 7f; sw.speed = 1.6f; sw.gustiness = 0.7f;
            }

            // drifting leaves and a little snow on the wind
            var wind = new GameObject("Breeze"); wind.transform.SetParent(g, false); wind.transform.position = new Vector3(-80f, OutY + 3f, -34f);
            var ps = wind.AddComponent<ParticleSystem>();
            var main = ps.main; main.loop = true; main.startLifetime = 9f; main.startSpeed = 0.3f; main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f); main.maxParticles = 140;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.9f, 0.55f, 0.2f), new Color(0.75f, 0.25f, 0.15f)); main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 0.02f;
            var emi = ps.emission; emi.rateOverTime = 9f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(18f, 6f, 24f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(1.6f, 2.8f); vel.z = new ParticleSystem.MinMaxCurve(-1.2f, 0.4f); vel.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.3f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.Particle(new Color(1f, 1f, 1f, 0.9f));
            Snowfall(g, new Vector3(-80f, OutY + 12f, -34f), new Vector3(40f, 2f, 30f), 40f);
        }

        /// <summary>A gentle snowfall from a box. (Snow looks pretty in the golden light.)</summary>
        private static void Snowfall(Transform parent, Vector3 centre, Vector3 size, float rate, float life = 9f)
        {
            var go = new GameObject("Snowfall");
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.loop = true; main.startLifetime = life; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.maxParticles = 400; main.gravityModifier = 0.05f; main.startColor = Color.white; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emi = ps.emission; emi.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = size;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.8f); vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f); vel.y = new ParticleSystem.MinMaxCurve(-0.7f, -0.35f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.Particle(new Color(1f, 1f, 1f, 0.95f));
        }
    }
}
