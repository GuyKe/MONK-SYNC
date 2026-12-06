using System.Collections.Generic;
using UnityEngine;

namespace Monk.Core
{
    /// <summary>
    /// Text made of real geometry: a 5x7 dot-matrix font built from little quads. Unlike a normal TextMesh it is drawn with
    /// depth, so it is hidden by walls and never shows through them, and it has a clean, blocky, diegetic look.
    /// Reads left to right for someone looking along +Z (just like a TextMesh would).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ShapeText : MonoBehaviour
    {
        public enum Anchor { Center, Left }

        [SerializeField, TextArea] private string _text = "";
        public float size = 0.1f;               // height of a line of capitals, in metres
        public Color color = Color.white;
        public Anchor anchor = Anchor.Center;
        public bool bold;

        private Mesh _mesh;
        private string _built;
        private Color _builtColor;

        public string Text
        {
            get => _text;
            set { if (value != _text) { _text = value ?? ""; Rebuild(); } }
        }

        private void Awake() { if (_mesh == null) Rebuild(); }

        public static ShapeText Create(Transform parent, string text, Vector3 worldPos, float size, Color color, Quaternion? rot = null, Anchor anchor = Anchor.Center)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(worldPos, rot ?? Quaternion.identity);
            var t = go.AddComponent<ShapeText>();
            t.size = size; t.color = color; t.anchor = anchor; t._text = text;
            t.Rebuild();
            return t;
        }

        public void Rebuild()
        {
            var mf = GetComponent<MeshFilter>();
            var mr = GetComponent<MeshRenderer>();
            if (_mesh == null) { _mesh = new Mesh { name = "ShapeText" }; mf.sharedMesh = _mesh; }
            _mesh.Clear();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = Mats.Unlit(color);

            string[] lines = (_text ?? "").Split('\n');
            float px = size / 7f;
            var v = new List<Vector3>(); var t = new List<int>();
            float lineH = px * 10f;
            float y0 = (lines.Length - 1) * lineH * 0.5f;
            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li].ToUpperInvariant();
                float width = line.Length * px * 6f - px;
                float x0 = anchor == Anchor.Center ? -width * 0.5f : 0f;
                float yTop = y0 - li * lineH + px * 3.5f;
                for (int ci = 0; ci < line.Length; ci++)
                {
                    var rows = Glyph(line[ci]);
                    if (rows == null) continue;
                    float gx = x0 + ci * px * 6f;
                    for (int r = 0; r < 7; r++)
                    {
                        int bits = rows[r];
                        int c = 0;
                        while (c < 5)
                        {
                            if ((bits & (1 << (4 - c))) == 0) { c++; continue; }
                            int start = c;
                            while (c < 5 && (bits & (1 << (4 - c))) != 0) c++;
                            float xa = gx + start * px, xb = gx + c * px + (bold ? px * 0.25f : 0f);
                            float ya = yTop - (r + 1) * px, yb = yTop - r * px;
                            int i0 = v.Count;
                            v.Add(new Vector3(xa, ya, 0f)); v.Add(new Vector3(xa, yb, 0f)); v.Add(new Vector3(xb, yb, 0f)); v.Add(new Vector3(xb, ya, 0f));
                            t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
                        }
                    }
                }
            }
            _mesh.SetVertices(v);
            _mesh.SetTriangles(t, 0);
            _mesh.RecalculateBounds();
            _built = _text; _builtColor = color;
        }

        // ----------------------------------------------------------------- the font

        private static Dictionary<char, int[]> _font;

        private static int[] Glyph(char c)
        {
            if (_font == null) Init();
            return _font.TryGetValue(c, out var g) ? g : (c == ' ' ? null : _font['?']);
        }

        private static void G(char c, string rows)
        {
            var parts = rows.Split(' ');
            var g = new int[7];
            for (int i = 0; i < 7; i++)
            {
                int bits = 0;
                for (int b = 0; b < 5; b++) if (parts[i][b] == '1') bits |= 1 << (4 - b);
                g[i] = bits;
            }
            _font[c] = g;
        }

        private static void Init()
        {
            _font = new Dictionary<char, int[]>();
            G('A', "01110 10001 10001 11111 10001 10001 10001"); G('B', "11110 10001 10001 11110 10001 10001 11110");
            G('C', "01110 10001 10000 10000 10000 10001 01110"); G('D', "11110 10001 10001 10001 10001 10001 11110");
            G('E', "11111 10000 10000 11110 10000 10000 11111"); G('F', "11111 10000 10000 11110 10000 10000 10000");
            G('G', "01110 10001 10000 10111 10001 10001 01111"); G('H', "10001 10001 10001 11111 10001 10001 10001");
            G('I', "01110 00100 00100 00100 00100 00100 01110"); G('J', "00111 00010 00010 00010 00010 10010 01100");
            G('K', "10001 10010 10100 11000 10100 10010 10001"); G('L', "10000 10000 10000 10000 10000 10000 11111");
            G('M', "10001 11011 10101 10101 10001 10001 10001"); G('N', "10001 11001 10101 10011 10001 10001 10001");
            G('O', "01110 10001 10001 10001 10001 10001 01110"); G('P', "11110 10001 10001 11110 10000 10000 10000");
            G('Q', "01110 10001 10001 10001 10101 10010 01101"); G('R', "11110 10001 10001 11110 10100 10010 10001");
            G('S', "01111 10000 10000 01110 00001 00001 11110"); G('T', "11111 00100 00100 00100 00100 00100 00100");
            G('U', "10001 10001 10001 10001 10001 10001 01110"); G('V', "10001 10001 10001 10001 10001 01010 00100");
            G('W', "10001 10001 10001 10101 10101 11011 10001"); G('X', "10001 10001 01010 00100 01010 10001 10001");
            G('Y', "10001 10001 01010 00100 00100 00100 00100"); G('Z', "11111 00001 00010 00100 01000 10000 11111");
            G('0', "01110 10001 10011 10101 11001 10001 01110"); G('1', "00100 01100 00100 00100 00100 00100 01110");
            G('2', "01110 10001 00001 00010 00100 01000 11111"); G('3', "11110 00001 00001 01110 00001 00001 11110");
            G('4', "00010 00110 01010 10010 11111 00010 00010"); G('5', "11111 10000 11110 00001 00001 10001 01110");
            G('6', "00110 01000 10000 11110 10001 10001 01110"); G('7', "11111 00001 00010 00100 01000 01000 01000");
            G('8', "01110 10001 10001 01110 10001 10001 01110"); G('9', "01110 10001 10001 01111 00001 00010 01100");
            G('.', "00000 00000 00000 00000 00000 01100 01100"); G(',', "00000 00000 00000 00000 01100 00100 01000");
            G(':', "00000 01100 01100 00000 01100 01100 00000"); G(';', "00000 01100 01100 00000 01100 00100 01000");
            G('-', "00000 00000 00000 11111 00000 00000 00000"); G('+', "00000 00100 00100 11111 00100 00100 00000");
            G('=', "00000 00000 11111 00000 11111 00000 00000"); G('_', "00000 00000 00000 00000 00000 00000 11111");
            G('/', "00001 00001 00010 00100 01000 10000 10000"); G('\\', "10000 10000 01000 00100 00010 00001 00001");
            G('<', "00010 00100 01000 10000 01000 00100 00010"); G('>', "01000 00100 00010 00001 00010 00100 01000");
            G('(', "00010 00100 01000 01000 01000 00100 00010"); G(')', "01000 00100 00010 00010 00010 00100 01000");
            G('!', "00100 00100 00100 00100 00100 00000 00100"); G('?', "01110 10001 00001 00010 00100 00000 00100");
            G('%', "11001 11010 00010 00100 01000 01011 10011"); G('$', "00100 01111 10100 01110 00101 11110 00100");
            G('#', "01010 01010 11111 01010 11111 01010 01010"); G('*', "00000 10101 01110 11111 01110 10101 00000");
            G('\'', "00100 00100 01000 00000 00000 00000 00000"); G('"', "01010 01010 00000 00000 00000 00000 00000");
            G('^', "00100 01110 10101 00100 00100 00100 00100");   // an up arrow
            G('~', "00100 00100 00100 00100 10101 01110 00100");   // a down arrow
            G('|', "00100 00100 00100 00100 00100 00100 00100"); G('[', "01110 01000 01000 01000 01000 01000 01110"); G(']', "01110 00010 00010 00010 00010 00010 01110");
            G('@', "01110 10001 10111 10101 10111 10000 01110"); G('&', "01100 10010 10100 01000 10101 10010 01101");
        }
    }
}
