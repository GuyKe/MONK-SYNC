using UnityEditor;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class ArtKit
    {
        /// <summary>A lit, double-sided material from a texture that ships in the project (the forest and cave maps' own images).</summary>
        public static Material WildMat(string name, string texturePath, Color tint, float smooth, Vector2 tiling)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null) Debug.LogWarning("Texture not found (the material will be a flat colour): " + texturePath);
            var m = MatShader(name, Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"), tint, tex, smooth, 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);                   // both sides: the meshes' faces may point either way
            m.mainTextureScale = tiling;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
