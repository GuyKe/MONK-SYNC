using Monk.Core;
using UnityEngine;

namespace Monk.Game
{
    /// <summary>The optional VHS look: faint scan lines over your view and a slow tracking bar. Switched on at the breaker box.</summary>
    public class VhsFilter : MonoBehaviour
    {
        public Transform head;
        private Renderer _lines, _bar;
        private Material _lm, _bm;

        private void Start()
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            var tex = new Texture2D(2, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < 64; y++) for (int x = 0; x < 2; x++) tex.SetPixel(x, y, new Color(0f, 0f, 0f, y % 2 == 0 ? 0.22f : 0f));
            tex.Apply();
            _lm = Transparent(sh, Color.white); _lm.mainTexture = tex; _lm.mainTextureScale = new Vector2(1f, 3f);
            _bm = Transparent(sh, new Color(1f, 1f, 1f, 0.06f));
            var q1 = Shapes.Part(head, Shapes.Box(), null, new Vector3(0f, 0f, 0.26f), new Vector3(1.6f, 1.6f, 0.002f), null, 0, "VHS Lines");
            var q2 = Shapes.Part(head, Shapes.Box(), null, new Vector3(0f, 0f, 0.255f), new Vector3(1.6f, 0.12f, 0.002f), null, 0, "VHS Tracking");
            _lines = q1.GetComponent<Renderer>(); _bar = q2.GetComponent<Renderer>();
            _lines.sharedMaterial = _lm; _bar.sharedMaterial = _bm;
            foreach (var r in new[] { _lines, _bar }) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var c = r.GetComponent<Collider>(); if (c != null) Destroy(c); }
        }

        private static Material Transparent(Shader sh, Color c)
        {
            var m = new Material(sh) { color = c };
            if (m.HasProperty("_Surface")) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3900; }
            return m;
        }

        private void Update()
        {
            bool on = GameSettings.VhsFilter;
            if (_lines != null) _lines.enabled = on;
            if (_bar != null)
            {
                _bar.enabled = on;
                float y = Mathf.Repeat(Time.time * 0.12f, 1.6f) - 0.8f;
                _bar.transform.localPosition = new Vector3(0f, y, 0.255f);
            }
        }
    }
}
