using System.Collections.Generic;
using UnityEngine;

namespace Monk.Core
{
    /// <summary>Materials for the liminal PS1 look: flat, worn, desaturated, with jittering vertices (see Resources/Shaders/PS1Flat).</summary>
    public static class Ps1
    {
        private static Shader _shader;
        private static readonly Dictionary<int, Texture2D> Tex = new Dictionary<int, Texture2D>();
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Shader Shader => _shader != null ? _shader : _shader = Shader.Find("Monk/PS1Flat");

        /// <summary>A small point-filtered texture of grime blotches and scuffs, so flat colours still look worn.</summary>
        public static Texture2D Worn(int seed, float grime = 0.28f)
        {
            int key = seed * 100 + Mathf.RoundToInt(grime * 50f);
            if (Tex.TryGetValue(key, out var t) && t != null) return t;
            const int N = 64;
            t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "worn" + seed };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float blot = Mathf.PerlinNoise(x * 0.11f + seed * 7.3f, y * 0.11f + seed * 3.1f);
                    float fine = Mathf.PerlinNoise(x * 0.5f + seed, y * 0.5f - seed);
                    float k = 1f - grime * blot - 0.12f * fine;
                    if (Mathf.PerlinNoise(x * 0.9f + 40f, y * 0.06f + seed) > 0.78f) k *= 0.8f;     // vertical streaks
                    if (Random.value < 0.01f) k *= 0.6f;                                             // specks
                    px[y * N + x] = new Color(k, k, k, 1f);
                }
            t.SetPixels(px); t.Apply();
            return Tex[key] = t;
        }

        /// <summary>A flat PS1 material. 'instance' makes a fresh copy (for fur, which gets recoloured).</summary>
        public static Material Make(Color c, int seed = 1, float grime = 0.28f, string key = null, bool instance = false)
        {
            if (Shader == null) return instance ? Mats.LitInstance(c, 0.1f) : Mats.Lit(c, 0.1f, 0f, null, key);
            key = key ?? "ps1" + c + seed + grime;
            if (!instance && Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader) { color = c, name = key };
            m.mainTexture = Worn(seed, grime);
            if (!instance) Cache[key] = m;
            return m;
        }

        public static Material Glow(Color c, float k = 1f)
        {
            string key = "ps1glow" + c + k;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = Make(Color.black, 0, 0f, key, true);
            m.SetColor("_EmissionColor", c * k);
            return Cache[key] = m;
        }
    }
}
