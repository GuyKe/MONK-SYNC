using System.Collections.Generic;
using UnityEngine;

namespace Monk.Cosmetics
{
    /// <summary>
    /// The player character, built from a handful of simple shapes: a legless bean torso with a smooth rounded bottom,
    /// a bulky hood with a boxy respirator and a reflective visor, very long arms and chunky three-fingered rubber
    /// gloves. A faded, scuffed mustard-yellow hazmat suit with black seam tape and straps and a grey filter canister
    /// on the chest. The same code builds the first-person body, the A-pose figure in the menu and the loading screen.
    /// </summary>
    public static class HazmatModel
    {
        public static readonly string[] VisorNames = { "CYAN", "DARK", "RED", "GOLD", "GREEN" };
        public static readonly Color[] VisorColors =
        {
            new Color(0.25f, 0.9f, 0.98f), new Color(0.05f, 0.08f, 0.1f), new Color(0.95f, 0.18f, 0.15f),
            new Color(0.98f, 0.78f, 0.25f), new Color(0.3f, 0.95f, 0.45f),
        };

        public const float UpperArm = 0.55f;
        public const float ForeArm = 0.55f;

        /// <summary>The materials of one character. All parts share them, so changing a colour recolours the whole model.</summary>
        public sealed class Mats
        {
            public Material suit, glove, visor, tape, canister, respirator;
        }

        /// <summary>Two stretchy capsules and an elbow ball that follow a shoulder and a hand.</summary>
        public sealed class ArmRig
        {
            public Transform upper, fore, elbow, cuff;
            public float upperLen = UpperArm, foreLen = ForeArm, widthMul = 1f;
            public bool local;   // positions are in the parent's space (parent must have unit scale)

            public void Pose(Vector3 shoulder, Vector3 hand, Vector3 bendHint)
            {
                if (upper == null) return;
                Vector3 d = hand - shoulder;
                float len = d.magnitude;
                if (len < 0.001f) return;
                Vector3 dir = d / len;

                Vector3 elbowPos;
                float reach = upperLen + foreLen;
                if (len >= reach * 0.995f) elbowPos = shoulder + d * (upperLen / reach);
                else
                {
                    float a = (upperLen * upperLen - foreLen * foreLen + len * len) / (2f * len);
                    float h = Mathf.Sqrt(Mathf.Max(0f, upperLen * upperLen - a * a));
                    Vector3 side = Vector3.ProjectOnPlane(bendHint, dir);
                    if (side.sqrMagnitude < 1e-4f) side = Vector3.ProjectOnPlane(Vector3.down, dir);
                    elbowPos = shoulder + dir * a + side.normalized * h;
                }
                Segment(upper, shoulder, elbowPos, 0.12f * widthMul);
                Segment(fore, elbowPos, hand, 0.105f * widthMul);
                if (elbow != null) Place(elbow, elbowPos, Quaternion.identity);
                if (cuff != null)
                {
                    Vector3 fdir = (hand - elbowPos).normalized;
                    Place(cuff, hand - fdir * 0.07f, Quaternion.FromToRotation(Vector3.up, fdir));
                }
            }

            private void Place(Transform t, Vector3 p, Quaternion r)
            {
                if (local) t.SetLocalPositionAndRotation(p, r); else t.SetPositionAndRotation(p, r);
            }

            private void Segment(Transform t, Vector3 a, Vector3 b, float width)
            {
                Vector3 d = b - a;
                float len = d.magnitude;
                if (len < 0.001f) return;
                Place(t, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d / len));
                t.localScale = new Vector3(width, len * 0.5f, width);
            }
        }

        // ---------------------------------------------------------------- materials

        private static Texture2D _suitTex, _rubberTex;

        public static Mats CreateMats(Material template)
        {
            var m = new Mats
            {
                suit = Make(template, CosmeticModels.SuitColors[0], 0.18f, 0f, SuitTexture()),
                glove = Make(template, new Color(0.2f, 0.2f, 0.21f), 0.08f, 0f, RubberTexture()),
                visor = Make(template, VisorColors[0], 0.95f, 0.6f, null),
                tape = Make(template, new Color(0.04f, 0.04f, 0.045f), 0.1f, 0f, null),
                canister = Make(template, new Color(0.45f, 0.47f, 0.48f), 0.3f, 0.35f, RubberTexture()),
                respirator = Make(template, new Color(0.22f, 0.24f, 0.24f), 0.15f, 0.05f, RubberTexture()),
            };
            return m;
        }

        private static Material Make(Material template, Color c, float smooth, float metal, Texture2D tex)
        {
            Material mat;
            if (template != null) mat = new Material(template);
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                mat = new Material(sh);
            }
            mat.color = c;
            mat.mainTexture = tex;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smooth);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metal);
            if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", null);
            mat.DisableKeyword("_NORMALMAP");
            mat.DisableKeyword("_EMISSION");
            return mat;
        }

        private static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093 ^ y * 19349663 ^ s * 83492791);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        private static float Noise(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>Grey detail map (multiplied by the suit colour): dirt toward the bottom, fabric creases, scuffs.</summary>
        private static Texture2D SuitTexture()
        {
            if (_suitTex != null) return _suitTex;
            const int n = 128;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    float g = 0.92f;
                    g -= 0.12f * Noise(u * 6f, v * 6f, 1);                           // faded blotches
                    g -= 0.2f * (1f - Mathf.SmoothStep(0f, 0.55f, v)) * (0.4f + Noise(u * 10f, v * 5f, 2)); // dirt at the bottom
                    float crease = Mathf.Abs(Mathf.Sin((v * 9f + Noise(u * 4f, v * 4f, 3) * 2.5f) * Mathf.PI));
                    if (crease < 0.07f) g -= 0.16f;                                   // fabric creases
                    float sc = Noise(u * 40f, v * 40f, 4);
                    if (sc > 0.86f) g += 0.08f; else if (sc < 0.08f) g -= 0.18f;    // scuffs and wear
                    byte b = (byte)(Mathf.Clamp01(g) * 255f);
                    px[y * n + x] = new Color32(b, b, b, 255);
                }
            _suitTex = Bake(px, n);
            return _suitTex;
        }

        private static Texture2D RubberTexture()
        {
            if (_rubberTex != null) return _rubberTex;
            const int n = 64;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float g = 0.85f - 0.2f * Noise(x * 0.2f, y * 0.2f, 7);
                    if (Noise(x * 0.9f, y * 0.9f, 8) > 0.88f) g += 0.25f;
                    byte b = (byte)(Mathf.Clamp01(g) * 255f);
                    px[y * n + x] = new Color32(b, b, b, 255);
                }
            _rubberTex = Bake(px, n);
            return _rubberTex;
        }

        private static Texture2D Bake(Color32[] px, int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "HazmatDetail" };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        // ------------------------------------------------------------------ parts

        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) { if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col); }
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        private static readonly Vector3 Cap = new Vector3(0f, 0f, 0f);

        /// <summary>Bean-shaped torso, centred on the transform, facing +Z.</summary>
        public static void Torso(Transform root, Mats m, int layer)
        {
            // Rounded bean: a capsule, a touch wider in the belly.
            Prim(PrimitiveType.Capsule, root, Cap, new Vector3(0.38f, 0.36f, 0.31f), m.suit, layer);
            Prim(PrimitiveType.Sphere, root, new Vector3(0f, -0.06f, 0.005f), new Vector3(0.4f, 0.34f, 0.33f), m.suit, layer);

            // Black seam tape: waist and chest rings, and a front seam.
            Prim(PrimitiveType.Cylinder, root, new Vector3(0f, 0.1f, 0f), new Vector3(0.385f, 0.007f, 0.315f), m.tape, layer);
            Prim(PrimitiveType.Cylinder, root, new Vector3(0f, -0.12f, 0f), new Vector3(0.405f, 0.009f, 0.335f), m.tape, layer);
            Prim(PrimitiveType.Cube, root, new Vector3(0f, 0.02f, 0.158f), new Vector3(0.012f, 0.56f, 0.01f), m.tape, layer);

            // Straps over the shoulders, crossing on the chest.
            Prim(PrimitiveType.Cube, root, new Vector3(-0.07f, 0.05f, 0.158f), new Vector3(0.035f, 0.5f, 0.012f), m.tape, layer, new Vector3(0f, 0f, 22f));
            Prim(PrimitiveType.Cube, root, new Vector3(0.07f, 0.05f, 0.158f), new Vector3(0.035f, 0.5f, 0.012f), m.tape, layer, new Vector3(0f, 0f, -22f));

            // Grey air-filter canister on the chest.
            var can = Prim(PrimitiveType.Cylinder, root, new Vector3(0.07f, 0.08f, 0.185f), new Vector3(0.1f, 0.045f, 0.1f), m.canister, layer, new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Cylinder, can.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.2f, 0.8f), m.respirator, layer);
            Prim(PrimitiveType.Cylinder, can.transform, new Vector3(0f, -0.9f, 0f), new Vector3(1.1f, 0.15f, 1.1f), m.tape, layer);
        }

        /// <summary>Bulky hood with a boxy respirator and a big visor. Local space: x right, y up, z forward, centred on the eyes.</summary>
        public static void Hood(Transform head, Mats m, int layer)
        {
            Prim(PrimitiveType.Sphere, head, new Vector3(0f, -0.01f, -0.035f), new Vector3(0.33f, 0.35f, 0.34f), m.suit, layer);
            Prim(PrimitiveType.Cylinder, head, new Vector3(0f, -0.185f, -0.03f), new Vector3(0.23f, 0.04f, 0.23f), m.suit, layer);          // collar
            Prim(PrimitiveType.Cylinder, head, new Vector3(0f, -0.215f, -0.03f), new Vector3(0.235f, 0.008f, 0.235f), m.tape, layer);        // collar tape
            Prim(PrimitiveType.Sphere, head, new Vector3(0f, 0.015f, 0.105f), new Vector3(0.25f, 0.15f, 0.12f), m.visor, layer);            // visor
            Prim(PrimitiveType.Cube, head, new Vector3(0f, -0.1f, 0.135f), new Vector3(0.17f, 0.105f, 0.11f), m.respirator, layer);         // boxy respirator
            Prim(PrimitiveType.Cube, head, new Vector3(0f, -0.1f, 0.195f), new Vector3(0.13f, 0.012f, 0.012f), m.tape, layer);
            Prim(PrimitiveType.Cube, head, new Vector3(0f, -0.125f, 0.195f), new Vector3(0.13f, 0.012f, 0.012f), m.tape, layer);
            foreach (float sx in new[] { -1f, 1f })
                Prim(PrimitiveType.Cylinder, head, new Vector3(0.1f * sx, -0.105f, 0.115f), new Vector3(0.06f, 0.03f, 0.06f), m.canister, layer, new Vector3(0f, 0f, 90f));
            // Straps: one over the top of the hood, one around the brow.
            Prim(PrimitiveType.Cube, head, new Vector3(0f, 0.15f, -0.035f), new Vector3(0.03f, 0.012f, 0.3f), m.tape, layer, new Vector3(0f, 0f, 0f));
            Prim(PrimitiveType.Cylinder, head, new Vector3(0f, 0.095f, -0.035f), new Vector3(0.335f, 0.006f, 0.345f), m.tape, layer);
        }

        public static ArmRig Arm(Transform parent, Mats m, int layer)
        {
            var rig = new ArmRig();
            rig.upper = Prim(PrimitiveType.Capsule, parent, Vector3.zero, new Vector3(0.12f, 0.27f, 0.12f), m.suit, layer).transform;
            rig.fore = Prim(PrimitiveType.Capsule, parent, Vector3.zero, new Vector3(0.105f, 0.27f, 0.105f), m.suit, layer).transform;
            rig.elbow = Prim(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.125f, m.suit, layer).transform;
            rig.cuff = Prim(PrimitiveType.Cylinder, parent, Vector3.zero, new Vector3(0.125f, 0.012f, 0.125f), m.tape, layer).transform;
            return rig;
        }

        /// <summary>A chunky rubber glove with a thumb and two fingers. Local +Z points along the fingers.</summary>
        public static Transform Glove(Transform parent, Mats m, bool left, int layer)
        {
            var root = new GameObject(left ? "LeftGlove" : "RightGlove") { layer = layer }.transform;
            root.SetParent(parent, false);
            float t = left ? 1f : -1f;   // the thumb is on the inside
            Prim(PrimitiveType.Sphere, root, Vector3.zero, new Vector3(0.14f, 0.1f, 0.14f), m.glove, layer);
            Prim(PrimitiveType.Cylinder, root, new Vector3(0f, 0f, -0.07f), new Vector3(0.11f, 0.05f, 0.11f), m.glove, layer, new Vector3(90f, 0f, 0f)); // gauntlet
            foreach (float fx in new[] { -0.03f, 0.03f })
            {
                Prim(PrimitiveType.Capsule, root, new Vector3(fx, 0f, 0.09f), new Vector3(0.058f, 0.07f, 0.058f), m.glove, layer, new Vector3(90f, 0f, 0f));
                Prim(PrimitiveType.Sphere, root, new Vector3(fx, 0f, 0.155f), Vector3.one * 0.06f, m.glove, layer);
            }
            Prim(PrimitiveType.Capsule, root, new Vector3(0.075f * t, -0.005f, 0.045f), new Vector3(0.06f, 0.06f, 0.06f), m.glove, layer, new Vector3(90f, 0f, -25f * t));
            return root;
        }

        public sealed class Figure
        {
            public Transform root;
            public Transform head;
            public Transform hatRoot;
            public Transform badgeAnchor;
        }

        /// <summary>The front-facing symmetrical A-pose figure used by the menu and the loading screen. Origin is the torso centre.</summary>
        public enum Pose { A, Run, Gun }

        public static Figure BuildFigure(Transform parent, Mats m, int layer, Pose pose = Pose.A)
        {
            var root = new GameObject("Hazmat Figure") { layer = layer }.transform;
            root.SetParent(parent, false);
            var f = new Figure { root = root };

            var torso = new GameObject("Torso") { layer = layer }.transform;
            torso.SetParent(root, false);
            Torso(torso, m, layer);

            var head = new GameObject("Head") { layer = layer }.transform;
            head.SetParent(root, false);
            head.localPosition = new Vector3(0f, 0.45f, 0f);
            Hood(head, m, layer);
            f.head = head;
            f.hatRoot = new GameObject("HatRoot") { layer = layer }.transform;
            f.hatRoot.SetParent(head, false);
            f.hatRoot.localPosition = new Vector3(0f, 0.11f, -0.02f);
            f.badgeAnchor = new GameObject("BadgeAnchor") { layer = layer }.transform;
            f.badgeAnchor.SetParent(root, false);
            f.badgeAnchor.localPosition = new Vector3(0.09f, 0.12f, 0.1f);

            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 shoulder = new Vector3(0.19f * side, 0.23f, 0f);
                Vector3 dir = new Vector3(0.55f * side, -0.83f, 0.04f).normalized;
                float reach = 1.04f;
                if (pose == Pose.Run) { dir = side > 0f ? new Vector3(0.1f, -0.35f, 0.9f).normalized : new Vector3(-0.1f, -0.6f, -0.8f).normalized; reach = 0.95f; }
                else if (pose == Pose.Gun) { dir = side > 0f ? new Vector3(0.02f, -0.05f, 1f).normalized : new Vector3(0.25f, -0.2f, 0.95f).normalized; reach = side > 0f ? 0.98f : 0.8f; }
                Vector3 hand = shoulder + dir * reach;
                var arm = Arm(root, m, layer);
                arm.local = true;
                arm.Pose(shoulder, hand, new Vector3(0.3f * side, -0.2f, -0.6f));
                var glove = Glove(root, m, side < 0f, layer);
                glove.localPosition = hand;
                glove.localRotation = Quaternion.LookRotation(dir, Vector3.forward);
                if (pose == Pose.Gun && side > 0f)
                {
                    var gun = new GameObject("Gun") { layer = layer }.transform;
                    gun.SetParent(glove, false);
                    Prim(PrimitiveType.Cube, gun, new Vector3(0f, 0.01f, 0.2f), new Vector3(0.05f, 0.08f, 0.24f), m.tape, layer);
                    Prim(PrimitiveType.Cylinder, gun, new Vector3(0f, 0.02f, 0.38f), new Vector3(0.025f, 0.1f, 0.025f), m.tape, layer, new Vector3(90f, 0f, 0f));
                    Prim(PrimitiveType.Cube, gun, new Vector3(0f, -0.07f, 0.12f), new Vector3(0.045f, 0.12f, 0.06f), m.tape, layer, new Vector3(-15f, 0f, 0f));
                }
            }
            return f;
        }

        public static void SetLayer(Transform t, int layer)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) c.gameObject.layer = layer;
        }
    }
}
