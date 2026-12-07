using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Monk.EditorTools
{
    /// <summary>Generates the world's textures and materials (saved as assets under Assets/_Monk/Art/Generated).</summary>
    public static partial class ArtKit
    {
        public const string Dir = "Assets/_Monk/Art/Generated";

        public sealed class Set
        {
            public Material Bark, Planks, Leaves, Concrete, ConcreteDark, Rust, Metal, Rock, Beam, Glass, Water, PanelOn, PanelOff, Screen, Plastic, Hazard, Rope, Gold, Diamond, Relic,
                CrystalCyan, CrystalMagenta, CrystalAmber, Keycard, Sign, Cloud, Mirror, Fabric, Sonar, Fade, Green,
                Moss, Root, Slime, Grate, PaintWhite, PaintYellow, ExitGreen, ExitRed, Dust, LightBeam, Steel, Spark,
                Meadow, GrassBlades, Snow, Brick, ExitBlue, ExitGold, ExitPink, Pine, Plaid, WarmBeam,
                Plaster, Paving, GrassCourt, Carpet, WoodPanel, Cardboard, MetalPanel, VendingBody, VendingGlow, WindowDark, WindowWarm, WindowBlue, Fluoro, Ceiling, TungstenBulb, CarpetMetal, ChalkWhite,
                HallPaper, HallCarpet, DoorWood, Asphalt, Tower, Bluebell, StripeCarpet, FieldGrass, CreamPaint, SkyDay, SkyNight, SkyTeal, CloudPuff, RoofRed, RoofBrown, RoofDark, WhiteHouse, Sea, FrameOff, FrameOn;
        }

        [MenuItem("Monk/Delete Generated Art")]
        public static void DeleteGenerated()
        {
            if (AssetDatabase.IsValidFolder(Dir)) AssetDatabase.DeleteAsset(Dir);
            AssetDatabase.Refresh();
        }

        public static Set Build()
        {
            Directory.CreateDirectory(Dir);
            var s = new Set();
            var bark = Tex("Bark", 256, (u, v) =>
            {
                float k = 0.55f + 0.3f * Fbm(u * 14f, v * 2f, 1) + 0.15f * Fbm(u * 40f, v * 6f, 2);
                if (Fbm(u * 9f, v * 1.5f, 3) > 0.7f) k *= 0.6f;
                return new Color(0.42f * k, 0.26f * k, 0.16f * k);
            });
            var planks = Tex("Planks", 256, (u, v) =>
            {
                float row = Mathf.Floor(v * 8f); float k = 0.7f + 0.25f * Fbm(u * 3f + row, v * 20f, 4);
                if ((v * 8f) % 1f < 0.04f) k *= 0.5f;
                return new Color(0.5f * k, 0.36f * k, 0.22f * k);
            });
            var leaves = Tex("Leaves", 128, (u, v) => { float k = 0.5f + 0.5f * Fbm(u * 10f, v * 10f, 5); return new Color(0.1f + 0.1f * k, 0.35f + 0.3f * k, 0.12f + 0.08f * k); });
            var concrete = Tex("Concrete", 256, (u, v) =>
            {
                float k = 0.55f + 0.25f * Fbm(u * 8f, v * 8f, 6) + 0.1f * Fbm(u * 30f, v * 30f, 7);
                float stain = Mathf.SmoothStep(0.55f, 0.85f, Fbm(u * 3f, v * 5f, 8));
                if ((u * 4f) % 1f < 0.01f || (v * 4f) % 1f < 0.01f) k *= 0.7f;      // panel seams
                return Color.Lerp(new Color(k, k * 0.99f, k * 0.96f), new Color(0.2f, 0.25f, 0.2f), stain * 0.4f);
            });
            var rust = Tex("Rust", 256, (u, v) =>
            {
                float n = Fbm(u * 9f, v * 9f, 9); float r = Mathf.SmoothStep(0.4f, 0.8f, Fbm(u * 5f, v * 5f, 10));
                return Color.Lerp(new Color(0.35f, 0.37f, 0.4f) * (0.7f + 0.3f * n), new Color(0.5f, 0.24f, 0.1f), r);
            });
            var rock = Tex("Rock", 256, (u, v) => { float k = 0.25f + 0.35f * Fbm(u * 7f, v * 7f, 11) + 0.1f * Fbm(u * 28f, v * 28f, 12); return new Color(k * 0.9f, k * 0.85f, k); });
            var hazard = Tex("Hazard", 128, (u, v) => (Mathf.Floor((u + v) * 8f) % 2 == 0) ? new Color(0.95f, 0.75f, 0.1f) : new Color(0.08f, 0.08f, 0.08f));
            var check = Tex("Check", 128, (u, v) => (((int)(u * 8) + (int)(v * 8)) & 1) == 0 ? Color.white : new Color(0.7f, 0.7f, 0.7f));

            s.Bark = Mat("Bark", Color.white, bark, 0.05f);
            s.Planks = Mat("Planks", Color.white, planks, 0.1f);
            s.Leaves = Mat("Leaves", Color.white, leaves, 0.1f);
            s.Concrete = Mat("Concrete", Color.white, concrete, 0.08f);
            s.ConcreteDark = Mat("ConcreteDark", new Color(0.55f, 0.55f, 0.55f), concrete, 0.08f);
            s.Rust = Mat("Rust", Color.white, rust, 0.35f, 0.4f);
            s.Metal = Mat("Metal", new Color(0.55f, 0.58f, 0.62f), null, 0.55f, 0.7f);
            s.Rock = Mat("Rock", Color.white, rock, 0.12f);
            s.Beam = Mat("Beam", new Color(0.55f, 0.4f, 0.26f), planks, 0.1f);
            s.Rope = Mat("Rope", new Color(0.7f, 0.6f, 0.4f), null, 0.05f);
            s.Hazard = Mat("Hazard", Color.white, hazard, 0.2f);
            s.Plastic = Mat("Plastic", new Color(0.75f, 0.75f, 0.72f), null, 0.4f);
            s.Fabric = Mat("Fabric", new Color(0.3f, 0.4f, 0.3f), null, 0.05f);
            s.Screen = Mat("Screen", new Color(0.03f, 0.06f, 0.05f), null, 0.6f);
            s.Sign = Mat("Sign", new Color(0.9f, 0.85f, 0.7f), null, 0.1f);
            s.Gold = Mat("Gold", new Color(1f, 0.78f, 0.2f), null, 0.8f, 1f);
            s.Green = Mat("Green", new Color(0.1f, 0.5f, 0.2f), null, 0.3f);

            var grateTex = Tex("Grate", 128, (u, v) => (((u * 8f) % 1f) < 0.22f || ((v * 8f) % 1f) < 0.22f) ? new Color(0.5f, 0.52f, 0.55f) : new Color(0.04f, 0.04f, 0.05f));
            var slimeTex = Tex("Slime", 256, (u, v) => { float n = Fbm(u * 6f, v * 6f, 31); return new Color(0.1f + 0.15f * n, 0.3f + 0.3f * n, 0.12f + 0.1f * n); });
            var rootTex = Tex("Root", 128, (u, v) => { float k = 0.4f + 0.4f * Fbm(u * 4f, v * 12f, 32); return new Color(0.28f * k + 0.1f, 0.2f * k + 0.06f, 0.12f * k + 0.04f); });
            var meadowTex = Tex("Meadow", 256, (u, v) => { float n = Fbm(u * 9f, v * 9f, 41); float m = Fbm(u * 3f, v * 3f, 42); return new Color(0.15f + 0.12f * n + 0.05f * m, 0.38f + 0.22f * n, 0.1f + 0.08f * n); });
            var brickTex = Tex("Brick", 256, (u, v) => { float row = Mathf.Floor(v * 12f); float off = (row % 2) * 0.5f; bool mortar = ((u * 6f + off) % 1f) < 0.06f || (v * 12f) % 1f < 0.08f; float n = Fbm(u * 6f, v * 6f, 43); return mortar ? new Color(0.45f, 0.42f, 0.4f) : new Color(0.5f + 0.15f * n, 0.22f + 0.08f * n, 0.16f + 0.05f * n); });
            var plaidTex = Tex("Plaid", 128, (u, v) => { bool a = (u * 8f) % 1f < 0.2f, b = (v * 8f) % 1f < 0.2f; return a && b ? new Color(0.4f, 0.05f, 0.05f) : a || b ? new Color(0.65f, 0.08f, 0.08f) : new Color(0.12f, 0.35f, 0.15f); });
            s.Meadow = Mat("Meadow", Color.white, meadowTex, 0.05f);
            s.Brick = Mat("Brick", Color.white, brickTex, 0.1f);
            s.Plaid = Mat("Plaid", Color.white, plaidTex, 0.05f);
            s.Snow = Mat("Snow", new Color(0.95f, 0.97f, 1f), null, 0.35f);
            s.Pine = Mat("Pine", new Color(0.08f, 0.32f, 0.14f), null, 0.15f);
            s.ExitBlue = Emit("ExitBlue", new Color(0.3f, 0.5f, 1f), 3f);
            s.ExitGold = Emit("ExitGold", new Color(1f, 0.8f, 0.3f), 3f);
            s.ExitPink = Emit("ExitPink", new Color(1f, 0.35f, 0.7f), 3f);
            var swayShader = Shader.Find("Monk/GrassSway");
            s.GrassBlades = MatShader("GrassBlades", swayShader ?? Shader.Find("Unlit/Color"), new Color(0.3f, 0.6f, 0.2f), null);
            s.WarmBeam = Mat("WarmBeam", new Color(1f, 0.7f, 0.35f, 0.09f), null, 0f); Transparent(s.WarmBeam);
            s.Grate = Mat("Grate", Color.white, grateTex, 0.3f, 0.6f);
            s.Slime = Mat("Slime", Color.white, slimeTex, 0.9f);
            s.Root = Mat("Root", Color.white, rootTex, 0.1f);
            s.Steel = Mat("Steel", new Color(0.62f, 0.64f, 0.68f), null, 0.5f, 0.8f);
            s.PaintWhite = Mat("PaintWhite", new Color(0.9f, 0.9f, 0.85f), null, 0.1f);
            s.PaintYellow = Mat("PaintYellow", new Color(0.95f, 0.78f, 0.1f), null, 0.15f);
            s.Moss = Emit("Moss", new Color(0.35f, 1f, 0.45f), 1.4f);
            s.ExitGreen = Emit("ExitGreen", new Color(0.2f, 1f, 0.45f), 3f);
            s.ExitRed = Emit("ExitRed", new Color(1f, 0.15f, 0.1f), 3f);
            s.Spark = Emit("Spark", new Color(1f, 0.85f, 0.4f), 5f);
            s.LightBeam = Mat("LightBeam", new Color(1f, 0.9f, 0.6f, 0.07f), null, 0f); Transparent(s.LightBeam);
            s.Dust = Mat("Dust", new Color(1f, 0.95f, 0.8f, 0.5f), null, 0f); Transparent(s.Dust);
            s.Glass = Mat("Glass", new Color(0.7f, 0.9f, 0.95f, 0.18f), null, 0.95f); Transparent(s.Glass);
            s.Water = Mat("Water", new Color(0.04f, 0.1f, 0.1f, 0.78f), null, 0.9f); Transparent(s.Water);
            s.Cloud = Mat("Cloud", new Color(0.9f, 0.95f, 0.95f, 0.85f), null, 0f); Transparent(s.Cloud);

            s.PanelOn = Emit("PanelOn", new Color(0.9f, 0.95f, 1f), 2.2f);
            s.PanelOff = Mat("PanelOff", new Color(0.12f, 0.12f, 0.12f), null, 0.3f);
            s.Diamond = Emit("Diamond", new Color(0.7f, 0.95f, 1f), 2.5f);
            s.Relic = Emit("Relic", new Color(0.75f, 0.4f, 1f), 2.5f);
            s.CrystalCyan = Emit("CrystalCyan", new Color(0.2f, 0.9f, 1f), 2.2f);
            s.CrystalMagenta = Emit("CrystalMagenta", new Color(1f, 0.25f, 0.8f), 2.2f);
            s.CrystalAmber = Emit("CrystalAmber", new Color(1f, 0.6f, 0.15f), 2.2f);
            s.Keycard = Emit("Keycard", new Color(0.2f, 1f, 0.4f), 2.5f);
            s.Mirror = MatShader("Mirror", Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture"), Color.white, null);
            s.Fade = MatShader("Fade", Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"), new Color(0, 0, 0, 0), null); Transparent(s.Fade);
            var sonarShader = Shader.Find("Monk/SonarGhost");
            s.Sonar = MatShader("Sonar", sonarShader ?? Shader.Find("Unlit/Color"), new Color(0.3f, 1f, 0.85f, 0.55f), null);
            BackroomsArt(s);
            MapsArt(s);
            AssetDatabase.SaveAssets();
            return s;
        }

        // ------------------------------------------------------------------- helpers

        private static float Hash(int x, int y, int seed) { unchecked { uint h = (uint)(x * 73856093 ^ y * 19349663 ^ seed * 83492791); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; } }

        private static float VNoise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi; fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(xi, yi, seed), Hash(xi + 1, yi, seed), fx), Mathf.Lerp(Hash(xi, yi + 1, seed), Hash(xi + 1, yi + 1, seed), fx), fy);
        }

        private static float Fbm(float x, float y, int seed)
        {
            float sum = 0, amp = 0.5f, tot = 0;
            for (int o = 0; o < 4; o++) { sum += amp * VNoise(x * (1 << o), y * (1 << o), seed + o * 17); tot += amp; amp *= 0.5f; }
            return sum / tot;
        }

        private static Texture2D Tex(string name, int size, Func<float, float, Color> f)
        {
            string path = $"{Dir}/{name}.png";
            if (!File.Exists(path))
            {
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var px = new Color[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) { var c = f((x + 0.5f) / size, (y + 0.5f) / size); c.a = 1f; px[y * size + x] = c; }
                t.SetPixels(px);
                File.WriteAllBytes(path, t.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.anisoLevel = 4;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Mat(string name, Color c, Texture2D tex, float smooth, float metal = 0f) =>
            MatShader(name, Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"), c, tex, smooth, metal);

        private static Material MatShader(string name, Shader sh, Color c, Texture2D tex, float smooth = 0f, float metal = 0f)
        {
            string path = $"{Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh; m.color = c;
            if (tex != null) m.mainTexture = tex;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Emit(string name, Color c, float k)
        {
            var m = Mat(name, Color.black, null, 0.5f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * k);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void Transparent(Material m)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
            m.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(m);
        }
    }
}
