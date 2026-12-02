using System.Collections.Generic;
using Monk.Cosmetics;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    /// <summary>Deliberate visual bugs scattered around the world. None of them have colliders; none of them matter.</summary>
    public static partial class MapBuilder
    {
        private static bool FarFromHouses(Pt p, float d)
        {
            foreach (var h in SuburbLayout.Houses) if (Pt.Distance(h.pos, p) < d) return false;
            foreach (var t in SuburbLayout.Towers) if (Pt.Distance(t.pos, p) < d) return false;
            return true;
        }

        private static Pt RandomOpenPoint(System.Random rng, float minFromBuildings, float maxR)
        {
            for (int i = 0; i < 200; i++)
            {
                double a = rng.NextDouble() * System.Math.PI * 2.0;
                float r = 25f + (float)rng.NextDouble() * (maxR - 25f);
                var p = new Pt((float)System.Math.Cos(a) * r, (float)System.Math.Sin(a) * r);
                if (FarFromHouses(p, minFromBuildings)) return p;
            }
            return new Pt(0f, 0f);
        }

        private static Texture2D MissingTexture()
        {
            var t = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "MissingTexture" };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    t.SetPixel(x, y, ((x / 4 + y / 4) & 1) == 0 ? new Color(1f, 0f, 1f) : new Color(0.05f, 0.05f, 0.05f));
            t.Apply();
            return t;
        }

        private static void BuildGlitches()
        {
            var rng = new System.Random(SuburbLayout.Seed ^ 0x5eed);
            var g = new GameObject("Glitches").transform;
            g.SetParent(_root, false);

            var missing = new Material(M.TowerWhite) { color = Color.white, mainTexture = MissingTexture() };
            if (missing.HasProperty("_BaseMap")) missing.SetTexture("_BaseMap", missing.mainTexture);

            // Missing-texture cubes that shiver in place.
            for (int i = 0; i < 12; i++)
            {
                var p = RandomOpenPoint(rng, 14f, SuburbLayout.Half - 60f);
                float s = 1f + (float)rng.NextDouble() * 2.5f;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Missing Texture";
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(g, false);
                go.transform.position = new Vector3(p.x, GroundY(p.x, p.z) + s * 0.4f, p.z);
                go.transform.localScale = new Vector3(s, s * (0.6f + (float)rng.NextDouble()), s);
                go.GetComponent<MeshRenderer>().sharedMaterial = missing;
                NoShadows(go);
                var gl = go.AddComponent<GlitchObject>();
                gl.kind = GlitchObject.Kind.Jitter | (rng.NextDouble() < 0.4 ? GlitchObject.Kind.Blink : 0);
                gl.jitterAmount = 0.25f;
            }

            // Z-fighting slabs: two coplanar sheets that flicker through each other.
            var dirt = new Material(M.Dirt);
            for (int i = 0; i < 8; i++)
            {
                var p = RandomOpenPoint(rng, 20f, SuburbLayout.Half - 70f);
                float y = GroundY(p.x, p.z) + 0.6f;
                float size = 5f + (float)rng.NextDouble() * 9f;
                foreach (var mat in new[] { M.Grass, dirt })
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = "Z-Fight Sheet";
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    q.transform.SetParent(g, false);
                    q.transform.SetPositionAndRotation(new Vector3(p.x, y, p.z), Quaternion.Euler(90f, 0f, 0f));
                    q.transform.localScale = new Vector3(size, size, 1f);
                    q.GetComponent<MeshRenderer>().sharedMaterial = mat;
                    NoShadows(q);
                }
            }

            // Chunks of the world that came loose and drift in the sky.
            for (int i = 0; i < 10; i++)
            {
                var p = RandomOpenPoint(rng, 10f, SuburbLayout.Half - 40f);
                float s = 3f + (float)rng.NextDouble() * 7f;
                var go = new GameObject("Loose Chunk");
                go.transform.SetParent(g, false);
                go.transform.position = new Vector3(p.x, GroundY(p.x, p.z) + 14f + (float)rng.NextDouble() * 30f, p.z);
                go.transform.rotation = Quaternion.Euler((float)rng.NextDouble() * 30f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 30f);
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(slab.GetComponent<Collider>());
                slab.transform.SetParent(go.transform, false);
                slab.transform.localScale = new Vector3(s, s * 0.25f, s);
                slab.GetComponent<MeshRenderer>().sharedMaterial = M.Grass;
                NoShadows(slab);
                var fence = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(fence.GetComponent<Collider>());
                fence.transform.SetParent(go.transform, false);
                fence.transform.localPosition = new Vector3(0f, s * 0.2f, s * 0.4f);
                fence.transform.localScale = new Vector3(s * 0.9f, s * 0.15f, 0.08f);
                fence.GetComponent<MeshRenderer>().sharedMaterial = M.Trim;
                NoShadows(fence);
                var gl = go.AddComponent<GlitchObject>();
                gl.kind = GlitchObject.Kind.Spin | GlitchObject.Kind.Bob;
                gl.spinSpeed = 8f + (float)rng.NextDouble() * 20f;
                gl.bobHeight = 1f + (float)rng.NextDouble() * 2f;
            }

            // Stretched-vertex spikes shooting out of the hills.
            for (int i = 0; i < 7; i++)
            {
                var p = RandomOpenPoint(rng, 12f, SuburbLayout.Half - 50f);
                float h = 35f + (float)rng.NextDouble() * 45f;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Stretched Vertex";
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(g, false);
                go.transform.position = new Vector3(p.x, GroundY(p.x, p.z) + h * 0.5f - 2f, p.z);
                go.transform.rotation = Quaternion.Euler((float)rng.NextDouble() * 14f - 7f, 0f, (float)rng.NextDouble() * 14f - 7f);
                go.transform.localScale = new Vector3(0.5f + (float)rng.NextDouble(), h * 0.5f, 0.5f + (float)rng.NextDouble());
                go.GetComponent<MeshRenderer>().sharedMaterial = rng.NextDouble() < 0.5 ? M.Grass : M.TowerWhite;
                NoShadows(go);
                go.AddComponent<GlitchObject>().kind = GlitchObject.Kind.Stretch;
            }

            // The player model, loaded wrong: giants stuck waist-deep in the ground, twitching.
            var mats = HazmatModel.CreateMats(M.Suit);
            for (int i = 0; i < 4; i++)
            {
                var p = RandomOpenPoint(rng, 25f, SuburbLayout.Half - 60f);
                var fig = HazmatModel.BuildFigure(g, mats, 0);
                fig.root.name = "Glitched Survivor";
                float sc = 5f + (float)rng.NextDouble() * 5f;
                fig.root.localScale = Vector3.one * sc;
                fig.root.position = new Vector3(p.x, GroundY(p.x, p.z) + sc * 0.15f, p.z);
                fig.root.rotation = Quaternion.Euler((float)rng.NextDouble() * 30f - 15f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 30f - 15f);
                var gl = fig.root.gameObject.AddComponent<GlitchObject>();
                gl.kind = GlitchObject.Kind.Jitter | GlitchObject.Kind.Blink;
                gl.jitterAmount = 0.5f;
                gl.snapInterval = 0.9f;
            }
        }
    }
}
