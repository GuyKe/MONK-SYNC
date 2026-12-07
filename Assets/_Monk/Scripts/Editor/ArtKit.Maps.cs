using UnityEditor;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class ArtKit
    {
        /// <summary>Textures and skies for the picture maps (hotel hall, hills, city, bluebell corridor, tube world...).</summary>
        private static void MapsArt(Set s)
        {
            var paper = Tex("HallPaper", 256, (u, v) =>
            {
                float cx = Mathf.Abs((u * 4f) % 1f - 0.5f), cy = Mathf.Abs((v * 4f) % 1f - 0.5f);
                float damask = Mathf.SmoothStep(0.28f, 0.1f, cx + cy) * 0.07f;
                float k = 0.9f + damask + 0.04f * Fbm(u * 30f, v * 30f, 61);
                return new Color(0.95f * k, 0.85f * k, 0.62f * k);
            });
            var carpet = Tex("HallCarpet", 256, (u, v) =>
            {
                float x = Mathf.Abs(u - 0.5f) * 2f, y = (v * 2f) % 1f;
                float orn = Mathf.Sin(x * 18f + Mathf.Sin(y * 12.56f) * 2.5f) * Mathf.Cos(y * 25f + x * 6f);
                float border = Mathf.SmoothStep(0.86f, 0.9f, x);
                Color red = new Color(0.62f, 0.07f, 0.08f), gold = new Color(0.78f, 0.66f, 0.42f);
                Color c = Color.Lerp(red, gold, Mathf.Clamp01(orn * 1.6f - 0.1f + border * 0.8f));
                return c * (0.88f + 0.12f * Fbm(u * 60f, v * 60f, 62));
            });
            var asphalt = Tex("Asphalt", 256, (u, v) => { float k = 0.22f + 0.1f * Fbm(u * 20f, v * 20f, 63); return new Color(k, k, k * 1.04f); });
            var tower = Tex("TowerFacade", 256, (u, v) =>
            {
                float wu = (u * 4f) % 1f, wv = (v * 8f) % 1f;
                bool win = wu > 0.2f && wu < 0.8f && wv > 0.22f && wv < 0.8f;
                float lit = Hash((int)(u * 4f), (int)(v * 8f), 64) > 0.93f ? 1f : 0f;
                Color wall = new Color(0.3f, 0.3f, 0.33f) * (0.9f + 0.1f * Fbm(u * 10f, v * 10f, 65));
                return win ? Color.Lerp(new Color(0.16f, 0.2f, 0.26f), new Color(0.75f, 0.85f, 0.95f), lit) : wall;
            });
            var blue = Tex("Bluebell", 256, (u, v) =>
            {
                float g = Fbm(u * 24f, v * 24f, 66);
                Color grass = new Color(0.2f + 0.12f * g, 0.36f + 0.22f * g, 0.12f);
                float f = Mathf.SmoothStep(0.55f, 0.72f, Fbm(u * 18f, v * 18f, 67));
                return Color.Lerp(grass, new Color(0.3f, 0.3f, 0.78f), f);
            });
            var stripe = Tex("StripeCarpet", 128, (u, v) =>
            {
                float b = (Mathf.Floor(u * 8f) % 2 == 0) ? 0.1f : 0.2f;
                if ((v * 4f) % 1f < 0.05f) b += 0.08f;
                return new Color(b, b, b * 1.05f) * (0.9f + 0.1f * Fbm(u * 50f, v * 50f, 68));
            });
            var field = Tex("FieldGrass", 256, (u, v) => { float k = Fbm(u * 40f, v * 40f, 69); return new Color(0.2f + 0.1f * k, 0.5f + 0.2f * k, 0.12f + 0.05f * k); });

            s.HallPaper = Mat("HallPaper", Color.white, paper, 0.1f);
            s.HallCarpet = Mat("HallCarpet", Color.white, carpet, 0.02f);
            s.DoorWood = Mat("DoorWood", new Color(0.3f, 0.14f, 0.09f), null, 0.5f);
            s.Asphalt = Mat("Asphalt", Color.white, asphalt, 0.05f);
            s.Tower = Mat("TowerFacade", Color.white, tower, 0.15f);
            s.Bluebell = Mat("Bluebell", Color.white, blue, 0.03f);
            s.StripeCarpet = Mat("StripeCarpet", Color.white, stripe, 0.02f);
            s.FieldGrass = Mat("FieldGrass", Color.white, field, 0.04f);
            s.CreamPaint = Mat("CreamPaint", new Color(0.96f, 0.88f, 0.72f), null, 0.12f);
            s.CloudPuff = Emit("CloudPuff", new Color(0.97f, 0.96f, 0.9f), 0.9f);
            s.RoofRed = Mat("RoofRed", new Color(0.78f, 0.1f, 0.08f), null, 0.2f);
            s.RoofBrown = Mat("RoofBrown", new Color(0.32f, 0.22f, 0.15f), null, 0.1f);
            s.RoofDark = Mat("RoofDark", new Color(0.22f, 0.25f, 0.3f), null, 0.1f);
            s.WhiteHouse = Mat("WhiteHouse", new Color(0.92f, 0.92f, 0.88f), null, 0.1f);
            s.Sea = Mat("Sea", new Color(0.25f, 0.45f, 0.7f), null, 0.6f);
            s.FrameOff = Mat("FrameOff", new Color(0.25f, 0.23f, 0.2f), null, 0.3f);
            s.FrameOn = Emit("FrameOn", new Color(0.4f, 1f, 0.5f), 2f);
            s.SkyDay = Sky("SkyDay", new Color(0.35f, 0.55f, 0.95f), new Color(0.6f, 0.75f, 0.4f), 0.9f);
            s.SkyNight = Sky("SkyNight", new Color(0.01f, 0.01f, 0.03f), new Color(0.02f, 0.03f, 0.02f), 0.2f);
            s.SkyTeal = Sky("SkyTeal", new Color(0.4f, 0.7f, 0.7f), new Color(0.2f, 0.5f, 0.15f), 0.8f);
        }

        private static Material Sky(string name, Color tint, Color ground, float thick)
        {
            string path = $"{Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Skybox/Procedural");
            if (m == null) { m = new Material(sh ?? Shader.Find("Unlit/Color")); AssetDatabase.CreateAsset(m, path); }
            if (sh != null) m.shader = sh;
            if (m.HasProperty("_SkyTint")) m.SetColor("_SkyTint", tint);
            if (m.HasProperty("_GroundColor")) m.SetColor("_GroundColor", ground);
            if (m.HasProperty("_AtmosphereThickness")) m.SetFloat("_AtmosphereThickness", thick);
            if (m.HasProperty("_SunSize")) m.SetFloat("_SunSize", 0.03f);
            if (m.HasProperty("_Exposure")) m.SetFloat("_Exposure", name == "SkyNight" ? 0.2f : 1.2f);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
