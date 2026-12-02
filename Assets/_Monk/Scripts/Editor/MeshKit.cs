using System.Collections.Generic;
using UnityEngine;

namespace Monk.EditorTools
{
    /// <summary>Procedural boxes whose UVs come from world position, so textures tile continuously across neighbouring pieces.</summary>
    public static class MeshKit
    {
        /// <param name="worldCenter">Where the box will sit in the world (used only to compute UVs).</param>
        /// <param name="size">Full size of the box.</param>
        /// <param name="metersPerTile">World size of one texture repeat.</param>
        public static Mesh Box(Vector3 worldCenter, Vector3 size, float metersPerTile)
        {
            Vector3 half = size * 0.5f;
            var verts = new Vector3[24];
            var norms = new Vector3[24];
            var uvs = new Vector2[24];
            var tris = new int[36];

            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = normals[f];
                // v axis is world up, except on the horizontal faces where it is +Z.
                Vector3 b = (Mathf.Abs(n.y) > 0.5f) ? Vector3.forward : Vector3.up;
                Vector3 t = Vector3.Cross(n, b);

                Vector3 c = Vector3.Scale(n, half);
                float hx = Mathf.Abs(t.x) * half.x + Mathf.Abs(t.y) * half.y + Mathf.Abs(t.z) * half.z;
                float hy = Mathf.Abs(b.x) * half.x + Mathf.Abs(b.y) * half.y + Mathf.Abs(b.z) * half.z;

                Vector3[] corner =
                {
                    c - t * hx - b * hy,
                    c - t * hx + b * hy,
                    c + t * hx + b * hy,
                    c + t * hx - b * hy,
                };

                for (int i = 0; i < 4; i++)
                {
                    int idx = f * 4 + i;
                    verts[idx] = corner[i];
                    norms[idx] = n;
                    Vector3 w = worldCenter + corner[i];
                    Vector2 uv;
                    if (Mathf.Abs(n.x) > 0.5f) uv = new Vector2(w.z, w.y);
                    else if (Mathf.Abs(n.y) > 0.5f) uv = new Vector2(w.x, w.z);
                    else uv = new Vector2(w.x, w.y);
                    uvs[idx] = uv / metersPerTile;
                }

                int ti = f * 6, vi = f * 4;
                tris[ti] = vi; tris[ti + 1] = vi + 1; tris[ti + 2] = vi + 2;
                tris[ti + 3] = vi; tris[ti + 4] = vi + 2; tris[ti + 5] = vi + 3;
            }

            var mesh = new Mesh { name = "Box" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A triangular prism (a gable end): base along X, apex up, extruded along Z. Centred on the base's middle.</summary>
        public static Mesh TrianglePrism(Vector3 worldCenter, float width, float height, float thickness, float metersPerTile)
        {
            float hw = width * 0.5f, ht = thickness * 0.5f;
            Vector3 a = new Vector3(-hw, 0f, 0f), b = new Vector3(hw, 0f, 0f), c = new Vector3(0f, height, 0f);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var mid = new Vector3(0f, height * 0.33f, 0f);

            void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
            {
                Vector3 centre = (p0 + p1 + p2 + p3) * 0.25f;
                Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
                if (Vector3.Dot(n, centre - mid) < 0f) { var t = p1; p1 = p3; p3 = t; }
                int i = verts.Count;
                foreach (var p in new[] { p0, p1, p2, p3 })
                {
                    verts.Add(p);
                    Vector3 w = worldCenter + p;
                    uvs.Add(new Vector2(Mathf.Abs(n.z) > Mathf.Abs(n.x) ? w.x : w.z, w.y) / metersPerTile);
                }
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            void Face(float z, bool front)
            {
                int i = verts.Count;
                foreach (var p in new[] { a, b, c })
                {
                    var q = new Vector3(p.x, p.y, z);
                    verts.Add(q);
                    Vector3 w = worldCenter + q;
                    uvs.Add(new Vector2(w.x, w.y) / metersPerTile);
                }
                if (front) { tris.Add(i); tris.Add(i + 2); tris.Add(i + 1); }
                else { tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); }
            }

            Face(ht, true);
            Face(-ht, false);
            Quad(new Vector3(a.x, 0f, -ht), new Vector3(b.x, 0f, -ht), new Vector3(b.x, 0f, ht), new Vector3(a.x, 0f, ht));
            Quad(new Vector3(a.x, 0f, -ht), new Vector3(c.x, c.y, -ht), new Vector3(c.x, c.y, ht), new Vector3(a.x, 0f, ht));
            Quad(new Vector3(b.x, 0f, -ht), new Vector3(c.x, c.y, -ht), new Vector3(c.x, c.y, ht), new Vector3(b.x, 0f, ht));

            var mesh = new Mesh { name = "GableEnd" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Merges boxes (already placed in world space) into one mesh, for fences and similar repeated pieces.</summary>
        public static Mesh Merge(List<(Vector3 centre, Vector3 size, Quaternion rotation)> boxes, float metersPerTile)
        {
            var combine = new CombineInstance[boxes.Count];
            for (int i = 0; i < boxes.Count; i++)
            {
                var b = boxes[i];
                combine[i].mesh = Box(b.centre, b.size, metersPerTile);
                combine[i].transform = Matrix4x4.TRS(b.centre, b.rotation, Vector3.one);
            }
            var merged = new Mesh { name = "Merged" };
            merged.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            merged.CombineMeshes(combine, true, true);
            merged.RecalculateBounds();
            foreach (var c in combine) Object.DestroyImmediate(c.mesh);
            return merged;
        }
    }
}
