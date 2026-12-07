using System.Collections.Generic;
using UnityEngine;

namespace Monk.Core
{
    /// <summary>
    /// Low-poly primitive meshes (far fewer triangles than Unity's built-in ones) so the avatar and the monsters stay well
    /// inside the standalone-VR triangle budgets. Meshes are cached, so many parts share a handful of meshes.
    /// </summary>
    public static class Shapes
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        /// <summary>A UV sphere of radius 0.5. Scale it non-uniformly for spheroids (muscles, skulls, limbs).</summary>
        public static Mesh Sphere(int seg = 10, int rings = 7)
        {
            string key = $"sphere{seg}x{rings}";
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float a = Mathf.PI * r / rings;
                for (int s = 0; s <= seg; s++)
                {
                    float b = 2f * Mathf.PI * s / seg;
                    var p = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    v.Add(p * 0.5f); n.Add(p); uv.Add(new Vector2((float)s / seg, 1f - (float)r / rings));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int a = r * (seg + 1) + s, b = a + seg + 1;
                    if (r != 0) { t.Add(a); t.Add(a + 1); t.Add(b); }
                    if (r != rings - 1) { t.Add(a + 1); t.Add(b + 1); t.Add(b); }
                }
            return Cache[key] = Build(key, v, n, uv, t);
        }

        /// <summary>A cylinder of radius 0.5 and height 1, capped.</summary>
        public static Mesh Cylinder(int seg = 8)
        {
            string key = "cyl" + seg;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int s = 0; s <= seg; s++)
            {
                float b = 2f * Mathf.PI * s / seg;
                var d = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                v.Add(d * 0.5f + Vector3.down * 0.5f); n.Add(d); uv.Add(new Vector2((float)s / seg, 0f));
                v.Add(d * 0.5f + Vector3.up * 0.5f); n.Add(d); uv.Add(new Vector2((float)s / seg, 1f));
            }
            for (int s = 0; s < seg; s++)
            {
                int a = s * 2;
                t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a + 1); t.Add(a + 3); t.Add(a + 2);
            }
            foreach (float y in new[] { -0.5f, 0.5f })
            {
                int c = v.Count;
                v.Add(new Vector3(0f, y, 0f)); n.Add(Vector3.up * Mathf.Sign(y)); uv.Add(new Vector2(0.5f, 0.5f));
                for (int s = 0; s <= seg; s++)
                {
                    float b = 2f * Mathf.PI * s / seg;
                    v.Add(new Vector3(Mathf.Cos(b) * 0.5f, y, Mathf.Sin(b) * 0.5f)); n.Add(Vector3.up * Mathf.Sign(y)); uv.Add(new Vector2(0.5f + Mathf.Cos(b) * 0.5f, 0.5f + Mathf.Sin(b) * 0.5f));
                }
                for (int s = 0; s < seg; s++)
                    if (y > 0) { t.Add(c); t.Add(c + s + 2); t.Add(c + s + 1); } else { t.Add(c); t.Add(c + s + 1); t.Add(c + s + 2); }
            }
            return Cache[key] = Build(key, v, n, uv, t);
        }

        /// <summary>A cone with its base (radius 0.5) at y = -0.5 and its tip at y = +0.5.</summary>
        public static Mesh Cone(int seg = 6)
        {
            string key = "cone" + seg;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int s = 0; s <= seg; s++)
            {
                float b = 2f * Mathf.PI * s / seg;
                var d = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                v.Add(d * 0.5f + Vector3.down * 0.5f); n.Add((d + Vector3.up * 0.5f).normalized); uv.Add(new Vector2((float)s / seg, 0f));
                v.Add(Vector3.up * 0.5f); n.Add((d + Vector3.up * 0.5f).normalized); uv.Add(new Vector2((float)s / seg, 1f));
            }
            for (int s = 0; s < seg; s++) { int a = s * 2; t.Add(a); t.Add(a + 1); t.Add(a + 2); }
            int c = v.Count;
            v.Add(Vector3.down * 0.5f); n.Add(Vector3.down); uv.Add(new Vector2(0.5f, 0.5f));
            for (int s = 0; s <= seg; s++) { float b = 2f * Mathf.PI * s / seg; v.Add(new Vector3(Mathf.Cos(b) * 0.5f, -0.5f, Mathf.Sin(b) * 0.5f)); n.Add(Vector3.down); uv.Add(new Vector2(0.5f, 0.5f)); }
            for (int s = 0; s < seg; s++) { t.Add(c); t.Add(c + s + 1); t.Add(c + s + 2); }
            return Cache[key] = Build(key, v, n, uv, t);
        }

        /// <summary>A unit cube centred on the origin.</summary>
        public static Mesh Box()
        {
            if (Cache.TryGetValue("box", out var m) && m != null) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            foreach (var a in axes)
                foreach (float sgn in new[] { 1f, -1f })
                {
                    Vector3 nrm = a * sgn;
                    Vector3 u = a == Vector3.up ? Vector3.right : Vector3.up;
                    Vector3 w = Vector3.Cross(nrm, u);
                    int c = v.Count;
                    v.Add(nrm * 0.5f - u * 0.5f - w * 0.5f); v.Add(nrm * 0.5f + u * 0.5f - w * 0.5f);
                    v.Add(nrm * 0.5f + u * 0.5f + w * 0.5f); v.Add(nrm * 0.5f - u * 0.5f + w * 0.5f);
                    for (int i = 0; i < 4; i++) n.Add(nrm);
                    uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                    t.Add(c); t.Add(c + 1); t.Add(c + 2); t.Add(c); t.Add(c + 2); t.Add(c + 3);
                }
            var mesh = Build("box", v, n, uv, t);
            // make every face wind outward
            var tris = mesh.triangles; var verts = mesh.vertices; var norms = mesh.normals;
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 f = Vector3.Cross(verts[tris[i + 1]] - verts[tris[i]], verts[tris[i + 2]] - verts[tris[i]]);
                if (Vector3.Dot(f, norms[tris[i]]) < 0f) { int tmp = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = tmp; }
            }
            mesh.triangles = tris;
            return Cache["box"] = mesh;
        }

        private static Mesh Build(string name, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public static int Triangles(GameObject root)
        {
            int total = 0;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null) total += f.sharedMesh.triangles.Length / 3;
            foreach (var f in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (f.sharedMesh != null) total += f.sharedMesh.triangles.Length / 3;
            return total;
        }

        /// <summary>Adds one mesh part (no collider) under a parent. 'euler' is local rotation, 'scale' the part's size in metres.</summary>
        public static GameObject Part(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3? euler = null, int layer = 0, string name = "Part")
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }
}
