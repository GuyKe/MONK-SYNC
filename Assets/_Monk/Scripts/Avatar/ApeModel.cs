using Monk.Core;
using UnityEngine;

namespace Monk.Avatar
{
    /// <summary>A two-segment arm (upper arm, big muscular forearm) that stretches between a shoulder and a hand.</summary>
    public sealed class ArmRig
    {
        public Transform upper, fore, elbow;
        public float upperLen = 0.34f, foreLen = 0.36f;
        public bool local;

        public void Pose(Vector3 shoulder, Vector3 hand, Vector3 bendHint)
        {
            Vector3 d = hand - shoulder;
            float len = d.magnitude;
            if (len < 0.001f) return;
            Vector3 dir = d / len;
            float reach = upperLen + foreLen;
            Vector3 e;
            if (len >= reach * 0.995f) e = shoulder + d * (upperLen / reach);
            else
            {
                float a = (upperLen * upperLen - foreLen * foreLen + len * len) / (2f * len);
                float h = Mathf.Sqrt(Mathf.Max(0f, upperLen * upperLen - a * a));
                Vector3 side = Vector3.ProjectOnPlane(bendHint, dir);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.ProjectOnPlane(Vector3.down, dir);
                e = shoulder + dir * a + side.normalized * h;
            }
            Seg(upper, shoulder, e, 0.15f);
            Seg(fore, e, hand, 0.2f);
            if (elbow != null) { if (local) elbow.localPosition = e; else elbow.position = e; }
        }

        /// <summary>Cuts the posed arm off at 'keep' (0..1 of its length from the shoulder): hides what is beyond it.</summary>
        public void Truncate(Vector3 shoulder, Vector3 hand, float keep, out Vector3 cut, out Vector3 dir, out float width)
        {
            Vector3 e = local ? elbow.localPosition : elbow.position;
            float l1 = (e - shoulder).magnitude, l2 = (hand - e).magnitude;
            float d = Mathf.Clamp01(keep) * (l1 + l2);
            if (d <= l1)
            {
                dir = l1 > 0.001f ? (e - shoulder) / l1 : Vector3.down; cut = shoulder + dir * d; width = 0.15f;
                if (d > 0.03f) Seg(upper, shoulder, cut, width); else upper.localScale = Vector3.zero;
                fore.localScale = Vector3.zero; elbow.localScale = Vector3.zero;
            }
            else
            {
                dir = l2 > 0.001f ? (hand - e) / l2 : Vector3.down; cut = e + dir * (d - l1); width = 0.2f;
                Seg(fore, e, cut, width);
            }
        }

        public void RestoreElbow() { if (elbow != null) elbow.localScale = Vector3.one * 0.16f; }

        private void Seg(Transform t, Vector3 a, Vector3 b, float width)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.001f) return;
            Vector3 mid = (a + b) * 0.5f;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, d / len);
            if (local) t.SetLocalPositionAndRotation(mid, q); else t.SetPositionAndRotation(mid, q);
            t.localScale = new Vector3(width, len * 1.08f, width);
        }
    }

    public sealed class ApeMaterials
    {
        public Material fur, skin, white, pupil, dark, pad;
        public static ApeMaterials Create(Color fur)
        {
            var m = new ApeMaterials
            {
                fur = Mats.LitInstance(fur, 0.12f),
                skin = Mats.LitInstance(Color.Lerp(fur, new Color(0.35f, 0.27f, 0.22f), 0.55f) * 0.8f, 0.25f),
                white = Mats.Lit(new Color(0.95f, 0.95f, 0.92f), 0.6f, 0f, null, "ape_white"),
                pupil = Mats.Lit(new Color(0.02f, 0.02f, 0.03f), 0.9f, 0f, null, "ape_pupil"),
                dark = Mats.Lit(new Color(0.08f, 0.07f, 0.07f), 0.2f, 0f, null, "ape_dark"),
                pad = Mats.Lit(new Color(0.9f, 0.45f, 0.15f), 0.3f, 0f, null, "ape_pad"),
            };
            return m;
        }
        public void SetFur(Color c)
        {
            fur.color = c;
            skin.color = Color.Lerp(c, new Color(0.35f, 0.27f, 0.22f), 0.55f) * 0.8f;
        }
    }

    /// <summary>The ape's parts, with the transforms the avatar drives and the sockets cosmetics attach to.</summary>
    public sealed class ApeRig
    {
        public Transform bodyRoot, headRoot, handL, handR;
        public ArmRig armL, armR;
        public Transform socketHead, socketFace, socketChest, socketWristL, socketWristR;
        public Vector3 shoulderL = new Vector3(-0.29f, 0.1f, 0f), shoulderR = new Vector3(0.29f, 0.1f, 0f);
    }

    /// <summary>
    /// Builds the legless ape from low-poly shapes: a chunky chest, rounded lower abdomen, oversized muscular forearms,
    /// big flat palms with blunt fingers and a bright contact pad, and a head with huge eyes and a rounded snout.
    /// Roughly 3,500 triangles in total (budget: 8,000).
    /// </summary>
    public static class ApeModel
    {
        public const int HiddenLayer = 30;     // your own head, hidden from your own camera (still visible in the mirror)
        public const int BodyLayer = 2;        // Ignore Raycast: the ape's body never blocks its own hands

        public static ApeRig Build(Transform parent, ApeMaterials m)
        {
            var sph = Shapes.Sphere(10, 7);
            var box = Shapes.Box();
            var rig = new ApeRig();

            rig.bodyRoot = new GameObject("Ape Body") { layer = BodyLayer }.transform;
            rig.bodyRoot.SetParent(parent, false);
            var b = rig.bodyRoot;
            Shapes.Part(b, sph, m.fur, new Vector3(0f, 0.02f, 0f), new Vector3(0.58f, 0.46f, 0.4f), null, BodyLayer, "Chest");
            Shapes.Part(b, sph, m.fur, new Vector3(0f, 0.17f, -0.1f), new Vector3(0.46f, 0.24f, 0.28f), null, BodyLayer, "Back Hump");
            Shapes.Part(b, sph, m.skin, new Vector3(0f, -0.02f, 0.13f), new Vector3(0.36f, 0.3f, 0.2f), null, BodyLayer, "Chest Patch");
            Shapes.Part(b, sph, m.fur, new Vector3(0f, -0.3f, 0f), new Vector3(0.46f, 0.4f, 0.36f), null, BodyLayer, "Lower Abdomen");   // ends in a clean rounded belly
            Shapes.Part(b, sph, m.fur, new Vector3(-0.3f, 0.12f, 0f), new Vector3(0.24f, 0.24f, 0.24f), null, BodyLayer, "Shoulder L");
            Shapes.Part(b, sph, m.fur, new Vector3(0.3f, 0.12f, 0f), new Vector3(0.24f, 0.24f, 0.24f), null, BodyLayer, "Shoulder R");
            rig.socketChest = Socket(b, "Socket Chest", new Vector3(0f, 0.02f, 0.2f), BodyLayer);

            // Head (its own root: the avatar parents it to your head, on a layer your camera does not draw).
            rig.headRoot = new GameObject("Ape Head") { layer = HiddenLayer }.transform;
            rig.headRoot.SetParent(parent, false);
            var h = rig.headRoot;
            int L = HiddenLayer;
            Shapes.Part(h, sph, m.fur, new Vector3(0f, 0.01f, -0.02f), new Vector3(0.3f, 0.28f, 0.3f), null, L, "Skull");
            Shapes.Part(h, sph, m.dark, new Vector3(0f, 0.07f, 0.12f), new Vector3(0.3f, 0.07f, 0.11f), null, L, "Brow Ridge");
            Shapes.Part(h, sph, m.skin, new Vector3(0f, -0.06f, 0.15f), new Vector3(0.19f, 0.14f, 0.16f), null, L, "Snout");          // rounded snout
            Shapes.Part(h, sph, m.dark, new Vector3(0f, -0.03f, 0.235f), new Vector3(0.07f, 0.05f, 0.04f), null, L, "Nose");
            Shapes.Part(h, sph, m.skin, new Vector3(0f, -0.14f, 0.1f), new Vector3(0.16f, 0.06f, 0.13f), null, L, "Jaw");
            foreach (float s in new[] { -1f, 1f })
            {
                Shapes.Part(h, sph, m.white, new Vector3(0.075f * s, 0.035f, 0.115f), Vector3.one * 0.115f, null, L, "Eye");            // oversized eyes
                Shapes.Part(h, sph, m.pupil, new Vector3(0.075f * s, 0.035f, 0.17f), Vector3.one * 0.055f, null, L, "Pupil");
                Shapes.Part(h, sph, m.skin, new Vector3(0.16f * s, 0.0f, -0.03f), Vector3.one * 0.08f, null, L, "Ear");
            }
            rig.socketHead = Socket(h, "Socket Head", new Vector3(0f, 0.15f, -0.02f), L);
            rig.socketFace = Socket(h, "Socket Face", new Vector3(0f, 0.03f, 0.2f), L);

            // Arms: upper arm, a thick muscular forearm and an elbow.
            rig.armL = Arm(parent, m); rig.armR = Arm(parent, m);
            rig.handL = Hand(parent, m, true, out rig.socketWristL);
            rig.handR = Hand(parent, m, false, out rig.socketWristR);
            return rig;
        }

        private static Transform Socket(Transform parent, string name, Vector3 pos, int layer)
        {
            var t = new GameObject(name) { layer = layer }.transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        private static ArmRig Arm(Transform parent, ApeMaterials m)
        {
            var sph = Shapes.Sphere(10, 7);
            var a = new ArmRig();
            a.upper = Shapes.Part(parent, sph, m.fur, Vector3.zero, new Vector3(0.15f, 0.34f, 0.15f), null, BodyLayer, "Upper Arm").transform;
            a.fore = Shapes.Part(parent, sph, m.fur, Vector3.zero, new Vector3(0.2f, 0.36f, 0.2f), null, BodyLayer, "Forearm").transform;
            a.elbow = Shapes.Part(parent, sph, m.fur, Vector3.zero, Vector3.one * 0.16f, null, BodyLayer, "Elbow").transform;
            return a;
        }

        /// <summary>A big flat palm with a bright contact pad, four blunt fingers and a thumb. +Z along the fingers, palm facing down (-Y).</summary>
        private static Transform Hand(Transform parent, ApeMaterials m, bool left, out Transform wrist)
        {
            var box = Shapes.Box();
            var root = new GameObject(left ? "Hand L" : "Hand R") { layer = BodyLayer }.transform;
            root.SetParent(parent, false);
            Shapes.Part(root, box, m.skin, Vector3.zero, new Vector3(0.17f, 0.05f, 0.18f), null, BodyLayer, "Palm");
            Shapes.Part(root, Shapes.Cylinder(8), m.pad, new Vector3(0f, -0.027f, -0.01f), new Vector3(0.12f, 0.008f, 0.12f), null, BodyLayer, "Contact Pad");
            for (int i = 0; i < 4; i++)
                Shapes.Part(root, box, m.skin, new Vector3(-0.0625f + i * 0.0417f, 0f, 0.125f), new Vector3(0.04f, 0.042f, 0.075f), null, BodyLayer, "Finger");
            float t = left ? 1f : -1f;
            Shapes.Part(root, box, m.skin, new Vector3(0.1f * t, 0f, 0.03f), new Vector3(0.07f, 0.04f, 0.045f), new Vector3(0f, -25f * t, 0f), BodyLayer, "Thumb");
            wrist = new GameObject(left ? "Socket Wrist L" : "Socket Wrist R") { layer = BodyLayer }.transform;
            wrist.SetParent(root, false);
            wrist.localPosition = new Vector3(0f, 0.04f, -0.1f);
            return root;
        }

        /// <summary>A standing, static ape (for the mirror, NPC survivors and the menu): arms hang down at the sides.</summary>
        public static ApeRig BuildStatic(Transform parent, ApeMaterials m, float scale = 1f)
        {
            var c = new GameObject("Ape").transform;
            c.SetParent(parent, false);
            var rig = Build(c, m);
            rig.headRoot.SetParent(rig.bodyRoot, false);
            rig.headRoot.localPosition = new Vector3(0f, 0.46f, 0.02f);
            rig.armL.local = rig.armR.local = true;
            Vector3 hl = new Vector3(-0.4f, -0.5f, 0.12f), hr = new Vector3(0.4f, -0.5f, 0.12f);
            rig.armL.Pose(rig.shoulderL, hl, new Vector3(-0.3f, -0.2f, -0.6f));
            rig.armR.Pose(rig.shoulderR, hr, new Vector3(0.3f, -0.2f, -0.6f));
            rig.handL.localPosition = hl;
            rig.handR.localPosition = hr;
            foreach (var t in c.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            c.localScale = Vector3.one * scale;
            return rig;
        }
    }
}
