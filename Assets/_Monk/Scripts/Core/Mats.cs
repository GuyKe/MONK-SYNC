using System.Collections.Generic;
using UnityEngine;

namespace Monk.Core
{
    /// <summary>Small cache of runtime-made materials (URP Lit / Unlit) for the avatar, the monsters and cosmetics.</summary>
    public static class Mats
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        private static Shader LitShader => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        private static Shader UnlitShader => Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");

        public static Material Lit(Color c, float smooth = 0.25f, float metal = 0f, Texture tex = null, string key = null)
        {
            key = key ?? $"lit{c}{smooth}{metal}{(tex != null ? tex.name : "")}";
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(LitShader) { color = c, name = key };
            if (tex != null) m.mainTexture = tex;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            return Cache[key] = m;
        }

        /// <summary>A fresh (uncached) copy: for things that get recoloured, like fur.</summary>
        public static Material LitInstance(Color c, float smooth = 0.2f, Texture tex = null)
        {
            var m = new Material(LitShader) { color = c };
            if (tex != null) m.mainTexture = tex;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        public static Material Emissive(Color c, float intensity = 3f)
        {
            string key = $"emi{c}{intensity}";
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(LitShader) { color = Color.black, name = key };
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            return Cache[key] = m;
        }

        /// <summary>A soft transparent particle material (steam, dust).</summary>
        public static Material Particle(Color c)
        {
            string key = "part" + c;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            m = new Material(sh) { color = c, name = key };
            if (m.HasProperty("_Surface")) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; }
            return Cache[key] = m;
        }

        public static Material Unlit(Color c)
        {
            string key = "unlit" + c;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(UnlitShader) { color = c, name = key };
            return Cache[key] = m;
        }
    }
}
