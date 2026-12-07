using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class ArtKit
    {
        /// <summary>The Backrooms palette: plaster, pavers, grass, carpet, wood panelling, cardboard... each with a normal map and a roughness (smoothness) map.</summary>
        private static void BackroomsArt(Set s)
        {
            var plaster = Tex("Plaster", 256, (u, v) =>
            {
                float k = 0.78f + 0.12f * Fbm(u * 6f, v * 6f, 31) + 0.05f * Fbm(u * 40f, v * 40f, 32);
                float stain = Mathf.SmoothStep(0.6f, 0.9f, Fbm(u * 2f, v * 4f, 33));
                return Color.Lerp(new Color(k, k * 0.96f, k * 0.85f), new Color(0.55f, 0.5f, 0.38f), stain * 0.5f);
            });
            var paving = Tex("Paving", 256, (u, v) =>
            {
                float k = 0.55f + 0.2f * Fbm(u * 10f, v * 10f, 34);
                bool seam = (u * 4f) % 1f < 0.025f || (v * 4f) % 1f < 0.025f;
                if (seam) k *= 0.55f;
                return new Color(k * 0.96f, k * 0.95f, k * 0.9f);
            });
            var grass = Tex("GrassCourt", 256, (u, v) =>
            {
                float k = Fbm(u * 24f, v * 24f, 35) * 0.7f + Fbm(u * 80f, v * 80f, 36) * 0.3f;
                return new Color(0.16f + 0.12f * k, 0.3f + 0.25f * k, 0.12f + 0.06f * k);
            });
            var carpet = Tex("Carpet", 256, (u, v) =>
            {
                float k = 0.75f + 0.18f * Fbm(u * 60f, v * 60f, 37) + 0.07f * Fbm(u * 5f, v * 5f, 38);
                return new Color(0.5f * k, 0.38f * k, 0.22f * k);        // old mustard-brown office carpet
            });
            var wood = Tex("WoodPanel", 256, (u, v) =>
            {
                float grain = 0.7f + 0.2f * Fbm(u * 2f, v * 30f, 39);
                float seam = (u * 4f) % 1f < 0.02f ? 0.5f : 1f;
                return new Color(0.46f * grain * seam, 0.3f * grain * seam, 0.17f * grain * seam);
            });
            var card = Tex("Cardboard", 128, (u, v) =>
            {
                float k = 0.78f + 0.12f * Fbm(u * 30f, v * 4f, 40);
                if (v % 0.5f < 0.015f) k *= 0.7f;
                return new Color(0.62f * k, 0.46f * k, 0.28f * k);
            });
            var panel = Tex("MetalPanel", 256, (u, v) =>
            {
                float k = 0.5f + 0.18f * Fbm(u * 12f, v * 12f, 41);
                bool seam = (u * 2f) % 1f < 0.02f || (v * 2f) % 1f < 0.02f;
                bool rivet = ((u * 8f) % 1f - 0.5f) * ((u * 8f) % 1f - 0.5f) + ((v * 8f) % 1f - 0.5f) * ((v * 8f) % 1f - 0.5f) < 0.004f;
                if (seam) k *= 0.55f; if (rivet) k *= 1.3f;
                return new Color(k * 0.78f, k * 0.82f, k * 0.85f);
            });
            Texture2D N(string n, int size, Func<float, float, float> h, float strength) => NormalMap(n, size, h, strength);
            Texture2D R(string n, int size, Func<float, float, float> r) => SmoothMap(n, size, r);

            s.Plaster = Mat("Plaster", Color.white, plaster, 0.1f); Detail(s.Plaster, N("Plaster_N", 256, (u, v) => Fbm(u * 30f, v * 30f, 42), 1.2f), R("Plaster_R", 128, (u, v) => 0.08f + 0.1f * Fbm(u * 20f, v * 20f, 43)));
            s.Paving = Mat("Paving", Color.white, paving, 0.15f); Detail(s.Paving, N("Paving_N", 256, (u, v) => ((u * 4f) % 1f < 0.025f || (v * 4f) % 1f < 0.025f) ? 0f : 0.7f + 0.3f * Fbm(u * 20f, v * 20f, 44), 2f), R("Paving_R", 128, (u, v) => 0.15f + 0.25f * Fbm(u * 8f, v * 8f, 45)));
            s.GrassCourt = Mat("GrassCourt", Color.white, grass, 0.05f); Detail(s.GrassCourt, N("Grass_N", 256, (u, v) => Fbm(u * 90f, v * 90f, 46), 1.5f), R("Grass_R", 64, (u, v) => 0.05f));
            s.Carpet = Mat("Carpet", Color.white, carpet, 0.02f); Detail(s.Carpet, N("Carpet_N", 256, (u, v) => Fbm(u * 120f, v * 120f, 47), 1.5f), R("Carpet_R", 64, (u, v) => 0.02f));
            s.WoodPanel = Mat("WoodPanel", Color.white, wood, 0.25f); Detail(s.WoodPanel, N("Wood_N", 256, (u, v) => Fbm(u * 2f, v * 40f, 48) * ((u * 4f) % 1f < 0.02f ? 0f : 1f), 1.5f), R("Wood_R", 128, (u, v) => 0.2f + 0.2f * Fbm(u * 2f, v * 30f, 49)));
            s.Cardboard = Mat("Cardboard", Color.white, card, 0.03f); Detail(s.Cardboard, N("Card_N", 128, (u, v) => Fbm(u * 40f, v * 6f, 50), 1f), R("Card_R", 64, (u, v) => 0.03f));
            s.MetalPanel = Mat("MetalPanel", Color.white, panel, 0.55f, 0.6f); Detail(s.MetalPanel, N("Panel_N", 256, (u, v) => ((u * 2f) % 1f < 0.02f || (v * 2f) % 1f < 0.02f) ? 0f : 1f, 3f), R("Panel_R", 128, (u, v) => 0.35f + 0.3f * Fbm(u * 10f, v * 10f, 51)));
            s.CarpetMetal = s.MetalPanel;
            s.VendingBody = Mat("VendingBody", new Color(0.7f, 0.12f, 0.1f), null, 0.5f, 0.2f);
            s.VendingGlow = Emit("VendingGlow", new Color(1f, 0.55f, 0.18f), 2.6f);
            s.WindowDark = Mat("WindowDark", new Color(0.05f, 0.06f, 0.08f), null, 0.9f);
            s.WindowWarm = Emit("WindowWarm", new Color(1f, 0.7f, 0.35f), 1.8f);
            s.WindowBlue = Emit("WindowBlue", new Color(0.4f, 0.65f, 1f), 1.8f);
            s.Fluoro = Emit("Fluoro", new Color(0.82f, 0.95f, 1f), 2.4f);
            s.TungstenBulb = Emit("TungstenBulb", new Color(1f, 0.62f, 0.25f), 2.2f);
            s.Ceiling = Mat("CeilingGrey", new Color(0.72f, 0.74f, 0.74f), null, 0.05f);
            s.ChalkWhite = Mat("Chalk", new Color(0.96f, 0.96f, 0.92f), null, 0f);
        }

        private static void Detail(Material m, Texture2D normal, Texture2D smooth)
        {
            if (normal != null && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            if (smooth != null && m.HasProperty("_MetallicGlossMap"))
            {
                m.SetTexture("_MetallicGlossMap", smooth); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                if (m.HasProperty("_SmoothnessTextureChannel")) m.SetFloat("_SmoothnessTextureChannel", 0f);
                m.SetFloat("_Smoothness", 1f);
            }
            EditorUtility.SetDirty(m);
        }

        /// <summary>A tangent-space normal map generated from a height function.</summary>
        private static Texture2D NormalMap(string name, int size, Func<float, float, float> height, float strength)
        {
            string path = $"{Dir}/{name}.png";
            if (!File.Exists(path))
            {
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var px = new Color[size * size];
                float e = 1f / size;
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    float dx = height(u + e, v) - height(u - e, v), dy = height(u, v + e) - height(u, v - e);
                    var n = new Vector3(-dx * strength * size * 0.1f, -dy * strength * size * 0.1f, 1f).normalized;
                    px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
                t.SetPixels(px);
                File.WriteAllBytes(path, t.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.NormalMap; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A roughness map, stored as the alpha of a metallic-gloss texture (smoothness = 1 - roughness).</summary>
        private static Texture2D SmoothMap(string name, int size, Func<float, float, float> roughness)
        {
            string path = $"{Dir}/{name}.png";
            if (!File.Exists(path))
            {
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var px = new Color[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                { float sm = Mathf.Clamp01(1f - roughness((x + 0.5f) / size, (y + 0.5f) / size)); px[y * size + x] = new Color(0f, 0f, 0f, sm); }
                t.SetPixels(px);
                File.WriteAllBytes(path, t.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.sRGBTexture = false; imp.wrapMode = TextureWrapMode.Repeat; imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
