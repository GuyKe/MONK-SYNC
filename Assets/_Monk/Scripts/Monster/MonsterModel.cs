using Monk.Core;
using UnityEngine;

namespace Monk.Monsters
{
    public sealed class MonsterRig
    {
        public Transform root, body, head, jaw, spine;
        public Transform[] armUpper = new Transform[2], armLower = new Transform[2], hand = new Transform[2];
        public Transform[] legUpper = new Transform[2], legLower = new Transform[2];
        public Transform[][] claws = new Transform[2][];
        public Transform eyeL, eyeR;
    }

    /// <summary>
    /// The subterranean stalker: tall and emaciated, a hunched spine of exposed dark muscle, pale scarred skin, very long
    /// jointed arms ending in razor claws, a gaunt skull face with a wide unhinged jaw and glowing white pinhole eyes.
    /// About 6,500 triangles (budget: 15,000).
    /// </summary>
    public static class MonsterModel
    {
        public static MonsterRig Build(Transform parent)
        {
            var sph = Shapes.Sphere(10, 7); var cone = Shapes.Cone(6); var cyl = Shapes.Cylinder(6);
            Material skin = Mats.Lit(new Color(0.74f, 0.71f, 0.66f), 0.45f, 0f, null, "mon_skin");          // pale, wet-looking
            Material scar = Mats.Lit(new Color(0.5f, 0.38f, 0.36f), 0.5f, 0f, null, "mon_scar");
            Material muscle = Mats.Lit(new Color(0.2f, 0.05f, 0.06f), 0.85f, 0f, null, "mon_muscle");      // dark, glossy
            Material bone = Mats.Lit(new Color(0.85f, 0.83f, 0.74f), 0.35f, 0f, null, "mon_bone");
            Material claw = Mats.Lit(new Color(0.12f, 0.1f, 0.1f), 0.8f, 0.3f, null, "mon_claw");
            Material hollow = Mats.Lit(new Color(0.02f, 0.01f, 0.01f), 0.2f, 0f, null, "mon_hollow");
            Material eye = Mats.Emissive(new Color(1f, 1f, 1f), 6f);

            var r = new MonsterRig();
            r.root = new GameObject("Monster").transform;
            r.root.SetParent(parent, false);
            r.body = new GameObject("Body").transform;
            r.body.SetParent(r.root, false);
            var b = r.body;

            // Hunched spine: pelvis, a curve of vertebra spheres with exposed dark muscle ridges.
            Shapes.Part(b, sph, skin, new Vector3(0f, 1.5f, 0f), new Vector3(0.36f, 0.3f, 0.26f), null, 0, "Pelvis");
            r.spine = new GameObject("Spine").transform;
            r.spine.SetParent(b, false);
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                Vector3 p = new Vector3(0f, 1.62f + t * 0.8f, 0.02f + t * t * 0.42f);
                Shapes.Part(r.spine, sph, skin, p, new Vector3(0.28f - t * 0.06f, 0.2f, 0.2f), null, 0, "Torso");
                Shapes.Part(r.spine, sph, muscle, p + new Vector3(0f, 0.02f, -0.1f), new Vector3(0.18f, 0.16f, 0.1f), null, 0, "Back Muscle");
                Shapes.Part(r.spine, cone, bone, p + new Vector3(0f, 0.08f, -0.13f), new Vector3(0.05f, 0.12f, 0.05f), new Vector3(-30f, 0f, 0f), 0, "Vertebra");
            }
            Shapes.Part(b, sph, scar, new Vector3(0.1f, 1.95f, 0.18f), new Vector3(0.1f, 0.2f, 0.04f), new Vector3(0f, 0f, 25f), 0, "Scar");
            Shapes.Part(b, sph, scar, new Vector3(-0.08f, 2.1f, 0.2f), new Vector3(0.08f, 0.16f, 0.04f), new Vector3(0f, 0f, -35f), 0, "Scar");

            // Long neck and a gaunt skull with a wide, unhinged jaw.
            Vector3 neckBase = new Vector3(0f, 2.46f, 0.46f);
            Shapes.Part(b, cyl, skin, neckBase + new Vector3(0f, 0.12f, 0.12f), new Vector3(0.1f, 0.4f, 0.1f), new Vector3(35f, 0f, 0f), 0, "Neck");
            r.head = new GameObject("Head").transform;
            r.head.SetParent(b, false);
            r.head.localPosition = neckBase + new Vector3(0f, 0.34f, 0.34f);
            var h = r.head;
            Shapes.Part(h, sph, skin, new Vector3(0f, 0.04f, 0f), new Vector3(0.24f, 0.32f, 0.28f), null, 0, "Skull");
            Shapes.Part(h, sph, hollow, new Vector3(-0.09f, -0.02f, 0.12f), new Vector3(0.1f, 0.12f, 0.08f), null, 0, "Hollow Cheek");
            Shapes.Part(h, sph, hollow, new Vector3(0.09f, -0.02f, 0.12f), new Vector3(0.1f, 0.12f, 0.08f), null, 0, "Hollow Cheek");
            Shapes.Part(h, sph, hollow, new Vector3(-0.065f, 0.08f, 0.115f), new Vector3(0.075f, 0.075f, 0.06f), null, 0, "Eye Socket");
            Shapes.Part(h, sph, hollow, new Vector3(0.065f, 0.08f, 0.115f), new Vector3(0.075f, 0.075f, 0.06f), null, 0, "Eye Socket");
            r.eyeL = Shapes.Part(h, sph, eye, new Vector3(-0.065f, 0.08f, 0.15f), Vector3.one * 0.025f, null, 0, "Pinhole Eye").transform;     // glowing white pinholes
            r.eyeR = Shapes.Part(h, sph, eye, new Vector3(0.065f, 0.08f, 0.15f), Vector3.one * 0.025f, null, 0, "Pinhole Eye").transform;
            for (int i = 0; i < 7; i++)
                Shapes.Part(h, cone, bone, new Vector3(-0.09f + i * 0.03f, -0.1f, 0.13f), new Vector3(0.018f, 0.06f, 0.018f), new Vector3(180f, 0f, 0f), 0, "Tooth");
            r.jaw = new GameObject("Jaw").transform;
            r.jaw.SetParent(h, false);
            r.jaw.localPosition = new Vector3(0f, -0.1f, 0.0f);
            Shapes.Part(r.jaw, sph, skin, new Vector3(0f, -0.07f, 0.08f), new Vector3(0.2f, 0.07f, 0.24f), null, 0, "Lower Jaw");
            for (int i = 0; i < 7; i++)
                Shapes.Part(r.jaw, cone, bone, new Vector3(-0.09f + i * 0.03f, -0.025f, 0.14f), new Vector3(0.018f, 0.06f, 0.018f), null, 0, "Tooth");

            // Arms: unnaturally long, with three joints and four razor claws each.
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                var up = new GameObject("Arm Upper").transform;
                up.SetParent(b, false);
                up.localPosition = new Vector3(0.3f * s, 2.28f, 0.34f);
                Shapes.Part(up, sph, skin, new Vector3(0f, -0.5f, 0f), new Vector3(0.1f, 1.05f, 0.1f), null, 0, "Upper Arm");
                Shapes.Part(up, sph, muscle, new Vector3(0f, -0.2f, 0f), new Vector3(0.11f, 0.3f, 0.11f), null, 0, "Muscle");
                var low = new GameObject("Arm Lower").transform;
                low.SetParent(up, false);
                low.localPosition = new Vector3(0f, -1.0f, 0f);
                Shapes.Part(low, sph, bone, Vector3.zero, Vector3.one * 0.12f, null, 0, "Elbow");
                Shapes.Part(low, sph, skin, new Vector3(0f, -0.6f, 0f), new Vector3(0.08f, 1.25f, 0.08f), null, 0, "Forearm");
                var hand = new GameObject("Hand").transform;
                hand.SetParent(low, false);
                hand.localPosition = new Vector3(0f, -1.22f, 0f);
                Shapes.Part(hand, sph, skin, Vector3.zero, new Vector3(0.12f, 0.1f, 0.06f), null, 0, "Palm");
                r.claws[side] = new Transform[4];
                for (int c = 0; c < 4; c++)
                {
                    float f = c / 3f - 0.5f;
                    var cl = Shapes.Part(hand, cone, claw, new Vector3(f * 0.1f, -0.2f, 0.01f), new Vector3(0.022f, 0.34f, 0.022f), new Vector3(180f, 0f, f * 25f), 0, "Claw");
                    r.claws[side][c] = cl.transform;
                }
                r.armUpper[side] = up; r.armLower[side] = low; r.hand[side] = hand;
            }

            // Thin, long legs.
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                var up = new GameObject("Leg Upper").transform;
                up.SetParent(b, false);
                up.localPosition = new Vector3(0.14f * s, 1.45f, 0f);
                Shapes.Part(up, sph, skin, new Vector3(0f, -0.35f, 0f), new Vector3(0.14f, 0.8f, 0.14f), null, 0, "Thigh");
                var low = new GameObject("Leg Lower").transform;
                low.SetParent(up, false);
                low.localPosition = new Vector3(0f, -0.7f, 0f);
                Shapes.Part(low, sph, bone, Vector3.zero, Vector3.one * 0.1f, null, 0, "Knee");
                Shapes.Part(low, sph, skin, new Vector3(0f, -0.38f, 0f), new Vector3(0.09f, 0.78f, 0.09f), null, 0, "Shin");
                Shapes.Part(low, sph, skin, new Vector3(0f, -0.78f, 0.08f), new Vector3(0.12f, 0.06f, 0.26f), null, 0, "Foot");
                r.legUpper[side] = up; r.legLower[side] = low;
            }
            return r;
        }

        /// <summary>Swings the limbs for a walk cycle and twitches the claws. 'phase' advances with distance, 'jaw' is 0..1 open.</summary>
        public static void Animate(MonsterRig r, float phase, float stride, float jaw, float time, float twitch)
        {
            float sw = Mathf.Sin(phase);
            for (int s = 0; s < 2; s++)
            {
                float k = s == 0 ? 1f : -1f;
                r.legUpper[s].localRotation = Quaternion.Euler(sw * k * 30f * stride, 0f, 0f);
                r.legLower[s].localRotation = Quaternion.Euler(Mathf.Max(0f, -sw * k) * 55f * stride, 0f, 0f);
                // the long arms swing and drag, with the claws twitching
                r.armUpper[s].localRotation = Quaternion.Euler(-sw * k * 20f * stride - 8f, 0f, k * 7f);
                r.armLower[s].localRotation = Quaternion.Euler(-18f - Mathf.Abs(sw) * 14f * stride, 0f, 0f);
                for (int c = 0; c < 4; c++)
                    r.claws[s][c].localRotation = Quaternion.Euler(180f + Mathf.Sin(time * (14f + c * 3f) + c) * 16f * twitch, 0f, (c / 3f - 0.5f) * 25f);
            }
            r.jaw.localRotation = Quaternion.Euler(Mathf.Lerp(6f, 52f, jaw), 0f, 0f);
            r.body.localRotation = Quaternion.Euler(Mathf.Abs(sw) * 3f * stride, Mathf.Sin(phase * 0.5f) * 4f * stride, 0f);
        }
    }
}
