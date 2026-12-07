using Monk.Core;
using UnityEngine;

namespace Monk.Avatar
{
    /// <summary>A two-segment arm (upper arm, big muscular forearm) that stretches between a shoulder and a hand.</summary>
    public sealed class ArmRig
    {
        public Transform upper, fore, elbow;
        public float upperLen = 0.46f, foreLen = 0.5f;
        public float upperW = 0.22f, foreW = 0.26f, elbowSize = 0.23f;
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
            Seg(upper, shoulder, e, upperW);
            Seg(fore, e, hand, foreW);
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
                dir = l1 > 0.001f ? (e - shoulder) / l1 : Vector3.down; cut = shoulder + dir * d; width = upperW;
                if (d > 0.03f) Seg(upper, shoulder, cut, width); else upper.localScale = Vector3.zero;
                fore.localScale = Vector3.zero; elbow.localScale = Vector3.zero;
            }
            else
            {
                dir = l2 > 0.001f ? (hand - e) / l2 : Vector3.down; cut = e + dir * (d - l1); width = foreW;
                Seg(fore, e, cut, width);
            }
        }

        public void RestoreElbow() { if (elbow != null) elbow.localScale = Vector3.one * elbowSize; }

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
        public Material fur, skin, white, pupil, dark, pad, eye;

        /// <summary>Muted, worn PS1-flat materials: the fur colour is the main body (concrete grey, dusty rubber, pale vinyl...), the skin a paler worn version.</summary>
        public static ApeMaterials Create(Color fur)
        {
            var m = new ApeMaterials
            {
                fur = Ps1.Make(fur, 3, 0.3f, null, true),
                skin = Ps1.Make(SkinOf(fur), 5, 0.22f, null, true),
                white = Ps1.Make(new Color(0.78f, 0.78f, 0.72f), 2, 0.2f, "ape_white"),
                pupil = Ps1.Make(new Color(0.005f, 0.005f, 0.008f), 0, 0f, "ape_pupil"),
                dark = Ps1.Make(new Color(0.06f, 0.06f, 0.065f), 0, 0.1f, "ape_dark"),
                pad = Ps1.Make(new Color(0.5f, 0.5f, 0.54f), 4, 0.3f, "ape_pad"),
                eye = Ps1.Make(new Color(0.82f, 0.82f, 0.84f), 0, 0.05f, null, true),
            };
            return m;
        }

        private static Color SkinOf(Color fur) => Color.Lerp(fur, new Color(0.74f, 0.74f, 0.78f), 0.7f);   // the pale grey of the face, chest patch and ears

        public void SetFur(Color c)
        {
            fur.color = c;
            skin.color = SkinOf(c);
        }
    }

    /// <summary>The ape's parts, with the transforms the avatar drives and the sockets cosmetics attach to.</summary>
    public sealed class ApeRig
    {
        public Transform bodyRoot, headRoot, handL, handR;
        public ArmRig armL, armR;
        public Transform socketHead, socketFace, socketChest, socketTorso, socketWristL, socketWristR, socketFingerL, socketFingerR;
        public Transform jaw;                                  // pivots open and closed when you speak
        public Renderer[] eyeLenses;                           // the big retro eyes (they catch flashlight glare)
        public Vector3 shoulderL = new Vector3(-0.42f, 0.16f, 0f), shoulderR = new Vector3(0.42f, 0.16f, 0f);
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
            var sph = Shapes.Sphere(8, 6);          // deliberately low-poly: PS1-era
            var box = Shapes.Box();
            var cyl = Shapes.Cylinder(8);
            var rig = new ApeRig();

            // Body (after the reference picture): a broad, barrel-shaped dark-furred torso with a big pale grey rounded-rectangle chest patch,
            // heavy shoulders, and a rounded belly that simply ends (no legs). Changes from the picture: a hunch, shaggy fur tufts.
            rig.bodyRoot = new GameObject("Ape Body") { layer = BodyLayer }.transform;
            rig.bodyRoot.SetParent(parent, false);
            var b = rig.bodyRoot;
            Shapes.Part(b, sph, m.fur, new Vector3(0f, 0.06f, 0.0f), new Vector3(0.78f, 0.6f, 0.46f), null, BodyLayer, "Chest");
            Shapes.Part(b, sph, m.fur, new Vector3(0f, 0.22f, -0.12f), new Vector3(0.7f, 0.36f, 0.4f), null, BodyLayer, "Hunched Back");
            Shapes.Part(b, sph, m.fur, new Vector3(0f, -0.26f, 0.0f), new Vector3(0.62f, 0.46f, 0.4f), null, BodyLayer, "Belly");           // rounded end, no waist cut
            // the pale chest patch: a flattened oval overlapped by a block so it reads as a rounded rectangle
            Shapes.Part(b, sph, m.skin, new Vector3(0f, -0.02f, 0.17f), new Vector3(0.4f, 0.48f, 0.12f), null, BodyLayer, "Chest Patch");
            Shapes.Part(b, box, m.skin, new Vector3(0f, -0.02f, 0.175f), new Vector3(0.3f, 0.4f, 0.1f), null, BodyLayer, "Chest Patch Block");
            foreach (float sx in new[] { -1f, 1f })
            {
                Shapes.Part(b, sph, m.fur, new Vector3(0.42f * sx, 0.16f, 0f), new Vector3(0.34f, 0.34f, 0.34f), null, BodyLayer, "Shoulder");
                for (int k = 0; k < 3; k++)    // shaggy tufts
                    Shapes.Part(b, Shapes.Cone(4), m.fur, new Vector3((0.33f + 0.05f * k) * sx, 0.3f - 0.03f * k, -0.12f), new Vector3(0.07f, 0.16f, 0.07f), new Vector3(0f, 0f, -35f * sx), BodyLayer, "Fur Tuft");
            }
            rig.socketChest = Socket(b, "Socket Chest", new Vector3(0f, 0.02f, 0.25f), BodyLayer);
            rig.socketTorso = Socket(b, "Socket Torso", new Vector3(0f, -0.05f, 0f), BodyLayer);

            // Head (its own root: the avatar parents it to your head, on a layer your camera does not draw).
            // Dark hairy cap and skull, a big pale grey face mask, huge round eyes with a thin pale ring, pale round ears.
            rig.headRoot = new GameObject("Ape Head") { layer = HiddenLayer }.transform;
            rig.headRoot.SetParent(parent, false);
            var h = rig.headRoot;
            int L = HiddenLayer;
            Shapes.Part(h, sph, m.fur, new Vector3(0f, 0.02f, -0.02f), new Vector3(0.36f, 0.34f, 0.35f), null, L, "Skull");
            for (int k = 0; k < 4; k++)
                Shapes.Part(h, Shapes.Cone(4), m.fur, new Vector3(-0.09f + k * 0.06f, 0.17f, 0.0f), new Vector3(0.06f, 0.1f + 0.03f * (k % 2), 0.06f), new Vector3(-15f, 0f, (k - 1.5f) * 12f), L, "Hair Tuft");
            Shapes.Part(h, sph, m.skin, new Vector3(0f, -0.03f, 0.1f), new Vector3(0.29f, 0.27f, 0.16f), null, L, "Face Mask");
            Shapes.Part(h, sph, m.skin, new Vector3(0f, 0.08f, 0.12f), new Vector3(0.28f, 0.07f, 0.12f), null, L, "Brow Ridge");
            Shapes.Part(h, sph, m.skin, new Vector3(0f, -0.08f, 0.19f), new Vector3(0.17f, 0.12f, 0.1f), null, L, "Snout");
            Shapes.Part(h, sph, m.dark, new Vector3(0f, -0.055f, 0.245f), new Vector3(0.09f, 0.03f, 0.02f), null, L, "Nostrils");
            Shapes.Part(h, box, m.dark, new Vector3(0f, -0.125f, 0.17f), new Vector3(0.14f, 0.012f, 0.12f), null, L, "Mouth");
            var jawPivot = new GameObject("Jaw Pivot") { layer = L }.transform;
            jawPivot.SetParent(h, false); jawPivot.localPosition = new Vector3(0f, -0.115f, 0.06f);
            Shapes.Part(jawPivot, sph, m.skin, new Vector3(0f, -0.03f, 0.1f), new Vector3(0.16f, 0.06f, 0.15f), null, L, "Jaw");
            rig.jaw = jawPivot;
            var lenses = new System.Collections.Generic.List<Renderer>();
            foreach (float s in new[] { -1f, 1f })
            {
                Shapes.Part(h, sph, m.dark, new Vector3(0.082f * s, 0.035f, 0.165f), new Vector3(0.14f, 0.14f, 0.05f), null, L, "Eye Socket");
                var lens = Shapes.Part(h, sph, m.eye, new Vector3(0.082f * s, 0.035f, 0.19f), new Vector3(0.125f, 0.125f, 0.03f), null, L, "Eye");                 // the thin pale ring
                lenses.Add(lens.GetComponent<Renderer>());
                Shapes.Part(h, sph, m.pupil, new Vector3(0.082f * s, 0.035f, 0.205f), new Vector3(0.1f, 0.105f, 0.025f), null, L, "Big Pupil");
                Shapes.Part(h, sph, m.white, new Vector3(0.062f * s, 0.058f, 0.222f), new Vector3(0.025f, 0.025f, 0.01f), null, L, "Eye Highlight");
                Shapes.Part(h, sph, m.skin, new Vector3(0.2f * s, 0.01f, -0.04f), new Vector3(0.14f, 0.15f, 0.05f), null, L, "Ear");
                Shapes.Part(h, sph, m.dark, new Vector3(0.2f * s, 0.01f, -0.015f), new Vector3(0.08f, 0.09f, 0.03f), null, L, "Inner Ear");
            }
            rig.eyeLenses = lenses.ToArray();
            rig.socketHead = Socket(h, "Socket Head", new Vector3(0f, 0.15f, -0.02f), L);
            rig.socketFace = Socket(h, "Socket Face", new Vector3(0f, 0.03f, 0.2f), L);

            // Arms: disproportionately long and thick.
            rig.armL = Arm(parent, m); rig.armR = Arm(parent, m);
            rig.handL = Hand(parent, m, true, out rig.socketWristL);
            rig.handR = Hand(parent, m, false, out rig.socketWristR);
            rig.socketFingerL = Socket(rig.handL, "Socket Fingertip L", new Vector3(0.025f, 0f, 0.28f), BodyLayer);
            rig.socketFingerR = Socket(rig.handR, "Socket Fingertip R", new Vector3(-0.025f, 0f, 0.28f), BodyLayer);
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
            var sph = Shapes.Sphere(8, 6);
            var a = new ArmRig();
            a.upper = Shapes.Part(parent, sph, m.fur, Vector3.zero, new Vector3(a.upperW, 0.46f, a.upperW), null, BodyLayer, "Upper Arm").transform;
            a.fore = Shapes.Part(parent, sph, m.fur, Vector3.zero, new Vector3(a.foreW, 0.5f, a.foreW), null, BodyLayer, "Forearm").transform;
            a.elbow = Shapes.Part(parent, sph, m.fur, Vector3.zero, Vector3.one * a.elbowSize, null, BodyLayer, "Elbow").transform;
            return a;
        }

        /// <summary>A big dark-furred hand with a small pale palm pad and four long, slightly splayed fingers and a thumb. +Z along the fingers, palm facing down (-Y).</summary>
        private static Transform Hand(Transform parent, ApeMaterials m, bool left, out Transform wrist)
        {
            var box = Shapes.Box();
            var root = new GameObject(left ? "Hand L" : "Hand R") { layer = BodyLayer }.transform;
            root.SetParent(parent, false);
            Shapes.Part(root, box, m.fur, Vector3.zero, new Vector3(0.2f, 0.09f, 0.18f), null, BodyLayer, "Palm");
            Shapes.Part(root, box, m.pad, new Vector3(0f, -0.048f, 0.0f), new Vector3(0.15f, 0.012f, 0.13f), null, BodyLayer, "Contact Pad");
            for (int i = 0; i < 4; i++)
            {
                float a = (i - 1.5f) * 9f;     // splayed a little
                Shapes.Part(root, box, m.fur, new Vector3(-0.075f + i * 0.05f, -0.005f, 0.17f), new Vector3(0.042f, 0.05f, 0.2f), new Vector3(0f, a, 0f), BodyLayer, "Finger");
            }
            float t = left ? 1f : -1f;
            Shapes.Part(root, box, m.fur, new Vector3(0.12f * t, -0.005f, 0.05f), new Vector3(0.04f, 0.045f, 0.14f), new Vector3(0f, -35f * t, 0f), BodyLayer, "Thumb");
            wrist = new GameObject(left ? "Socket Wrist L" : "Socket Wrist R") { layer = BodyLayer }.transform;
            wrist.SetParent(root, false);
            wrist.localPosition = new Vector3(0f, 0.06f, -0.11f);
            return root;
        }

        /// <summary>A standing, static ape (for the mirror, NPC survivors and the menu): arms hang down at the sides.</summary>
        public static ApeRig BuildStatic(Transform parent, ApeMaterials m, float scale = 1f)
        {
            var c = new GameObject("Ape").transform;
            c.SetParent(parent, false);
            var rig = Build(c, m);
            rig.headRoot.SetParent(rig.bodyRoot, false);
            rig.headRoot.localPosition = new Vector3(0f, 0.5f, 0.04f);
            rig.armL.local = rig.armR.local = true;
            Vector3 hl = new Vector3(-0.5f, -0.62f, 0.14f), hr = new Vector3(0.5f, -0.62f, 0.14f);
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
