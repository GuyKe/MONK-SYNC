using System;
using System.Collections.Generic;
using Monk.Core;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        // ------------------------------------------------------------------------------------------ 5. stairwell (black and white)

        private static void BuildStairwell(Transform g, Vector3 o)
        {
            Vector3 W(float x, float y, float z) => o + new Vector3(x, y, z);
            Material gray = Tint(A.PaintWhite, new Color(0.72f, 0.72f, 0.74f)), dgray = Tint(A.PaintWhite, new Color(0.16f, 0.16f, 0.17f)), step = Tint(A.PaintWhite, new Color(0.55f, 0.55f, 0.57f));
            // shell: x -3..3, z -6..8, y -6..3.6, west wall has the elevator hole on the top landing
            var shell = new List<(Vector3, Vector3, Quaternion)>();
            WallWithRects(shell, true, o.z + 8.5f, o.x - 4f, o.x + 4f, 4f, 1f, new List<WRect>());
            WallWithRects(shell, true, o.z - 6.5f, o.x - 4f, o.x + 4f, 4f, 1f, new List<WRect>());
            WallWithRects(shell, false, o.x + 3.5f, o.z - 6f, o.z + 8f, 4f, 1f, new List<WRect>());
            WallWithRects(shell, false, o.x - 3.5f, o.z - 6f, o.z + 8f, 4f, 1f, new List<WRect> { new WRect { a = o.z - 4f, b = o.z - 2f, y0 = 0f, y1 = 2.6f } });
            // the walls above are 4 tall from y = 0; add the deep part below the top landing
            var deep = new List<(Vector3, Vector3, Quaternion)>
            {
                (W(0f, -3.3f, 8.5f), new Vector3(8f, 6.6f, 1f), Quaternion.identity), (W(0f, -3.3f, -6.5f), new Vector3(8f, 6.6f, 1f), Quaternion.identity),
                (W(3.5f, -3.3f, 1f), new Vector3(1f, 6.6f, 15f), Quaternion.identity), (W(-3.5f, -3.3f, 1f), new Vector3(1f, 6.6f, 15f), Quaternion.identity),
            };
            Merged(g, "Stair Shell", shell, gray, 3f, true, SurfaceKind.Concrete, 0.05f);
            Merged(g, "Stair Shell Deep", deep, gray, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Stair Ceiling", W(0f, 3.85f, 1f), new Vector3(8f, 0.5f, 16f), gray, 3f, true, SurfaceKind.Concrete, 0.05f);
            // floors: top landing, middle landing, bottom landing
            Box(g, "Top Landing", W(0f, -0.25f, -3f), new Vector3(6f, 0.5f, 6f), A.StripeCarpet, 1.5f, true, SurfaceKind.Carpet, 0.01f);
            Box(g, "Middle Landing", W(0f, -3.05f, 6.4f), new Vector3(6f, 0.5f, 3.2f), A.StripeCarpet, 1.5f, true, SurfaceKind.Carpet, 0.01f);
            Box(g, "Bottom Landing", W(0f, -5.85f, -3f), new Vector3(6f, 0.5f, 6f), A.StripeCarpet, 1.5f, true, SurfaceKind.Carpet, 0.01f);
            // two flights (16 steps each, 0.175 rise, 0.3 run): A descends +z on the west half, B returns -z on the east half
            var steps = new List<(Vector3, Vector3, Quaternion)>();
            for (int i = 0; i < 16; i++)
            {
                float topA = -(i + 1) * 0.175f, zA = (i + 0.5f) * 0.3f;
                steps.Add((W(-1.575f, (topA - 6f) * 0.5f, zA), new Vector3(2.85f, topA + 6f, 0.3f), Quaternion.identity));
                float topB = -2.8f - (i + 1) * 0.175f, zB = 4.8f - (i + 0.5f) * 0.3f;
                steps.Add((W(1.575f, (topB - 6f) * 0.5f, zB), new Vector3(2.85f, topB + 6f, 0.3f), Quaternion.identity));
            }
            Merged(g, "Stairs", steps, step, 1f, true, SurfaceKind.Concrete, 0.05f);
            // handrails along the well and a guard rail on the top landing
            float ang = Mathf.Atan2(0.175f, 0.3f) * Mathf.Rad2Deg, len = Mathf.Sqrt(4.8f * 4.8f + 2.8f * 2.8f);
            var rails = new List<(Vector3, Vector3, Quaternion)>
            {
                (W(-0.1f, -1.4f + 0.95f, 2.4f), new Vector3(0.06f, 0.06f, len), Quaternion.Euler(ang, 0f, 0f)),
                (W(0.1f, -4.2f + 0.95f, 2.4f), new Vector3(0.06f, 0.06f, len), Quaternion.Euler(-ang, 0f, 0f)),
                (W(3f - 0.05f, -4.2f + 0.95f, 2.4f), new Vector3(0.06f, 0.06f, len), Quaternion.Euler(-ang, 0f, 0f)),
                (W(-3f + 0.05f, -1.4f + 0.95f, 2.4f), new Vector3(0.06f, 0.06f, len), Quaternion.Euler(ang, 0f, 0f)),
            };
            Merged(g, "Handrails", rails, dgray, 1f, false);
            Box(g, "Guard Rail", W(1.6f, 0.5f, 0.05f), new Vector3(2.8f, 1f, 0.12f), gray, 1f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Guard Post", W(0.1f, 0.55f, 0.05f), new Vector3(0.2f, 1.1f, 0.2f), gray, 1f, true, SurfaceKind.Wood, 0.03f);
            // windows (white glow), exit sign, a recessed lamp
            Box(g, "Window Glow", W(0f, -3f, 7.97f), new Vector3(1.6f, 2.8f, 0.04f), Mats.Emissive(new Color(0.95f, 0.97f, 1f), 2.2f), 1f, false);
            Box(g, "Window Frame", W(0f, -3f, 7.95f), new Vector3(1.8f, 3.0f, 0.04f), dgray, 1f, false);
            foreach (float x in new[] { -0.3f, 0.3f }) Box(g, "Window Bar", W(x, -3f, 7.94f), new Vector3(0.05f, 2.8f, 0.06f), dgray, 1f, false);
            Box(g, "Exit Sign", W(0f, 3.25f, -1f), new Vector3(0.7f, 0.25f, 0.1f), dgray, 1f, false);
            Text(g, "EXIT", W(0f, 3.25f, -1.06f), 0.1f, new Color(0.95f, 0.95f, 0.95f), Quaternion.LookRotation(Vector3.forward));
            Shape(g, "Recessed Lamp", Shapes.Cylinder(12), Mats.Emissive(Color.white, 2.5f), W(-1.5f, 3.58f, -3f), new Vector3(0.5f, 0.05f, 0.5f));
            Spot(g, "Stair Light", W(-1.5f, 3.1f, -3f), new Color(1f, 1f, 1f), 1.3f, 12f);
            Spot(g, "Stair Light Low", W(0f, -2f, 6f), new Color(0.9f, 0.95f, 1f), 1.0f, 9f);
            RegisterMap(5, g, W(-3f, 0f, -3f), Vector3.left, false, new Bounds(W(0f, -1f, 1f), new Vector3(20f, 14f, 24f)),
                new Color(0.2f, 0.2f, 0.22f), 0.02f, new Color(0.34f, 0.34f, 0.36f), 0f, null, W(1.5f, 3f, -5.5f), W(0f, -3f, 8f));
        }

        // ------------------------------------------------------------------------------------------ 6. foggy city (endless street)

        private static void BuildFoggyCity(Transform g, Vector3 o)
        {
            Vector3 W(float x, float y, float z) => o + new Vector3(x, y, z);
            const float Len = 540f, Period = 90f;
            Box(g, "City Road", W(0f, -0.5f, 0f), new Vector3(16f, 1f, Len), A.Asphalt, 8f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "City Ground", W(0f, -0.6f, 0f), new Vector3(120f, 1f, Len), Tint(A.ConcreteDark, new Color(0.7f, 0.72f, 0.75f)), 6f, true, SurfaceKind.Concrete, 0.04f);
            foreach (float sx in new[] { -10f, 10f }) Box(g, "Sidewalk", W(sx, 0.08f, 0f), new Vector3(4f, 0.16f, Len), A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            var yellow = new List<(Vector3, Vector3, Quaternion)>(); var white = new List<(Vector3, Vector3, Quaternion)>(); var towers = new List<(Vector3, Vector3, Quaternion)>(); var street = new List<(Vector3, Vector3, Quaternion)>();
            var poles = new List<(Vector3, Vector3, Quaternion)>(); var green = new List<(Vector3, Vector3, Quaternion)>();
            foreach (float sx in new[] { -0.15f, 0.15f }) yellow.Add((W(sx, 0.012f, 0f), new Vector3(0.1f, 0.02f, Len), Quaternion.identity));
            for (float z = -Len / 2 + 3f; z < Len / 2; z += 6f) foreach (float sx in new[] { -4f, 4f }) white.Add((W(sx, 0.012f, z), new Vector3(0.12f, 0.02f, 3f), Quaternion.identity));
            for (int k = 0; k < 6; k++)
            {
                float z0 = -Len / 2 + 10f + k * Period;        // block start; block length 70, gap 20 (cross street)
                float hgt = k % 2 == 0 ? 80f : 105f;
                foreach (float side in new[] { -1f, 1f })
                {
                    towers.Add((W(side * 32f, hgt * 0.5f, z0 + 35f), new Vector3(40f, hgt, 70f), Quaternion.identity));
                    towers.Add((W(side * 34f, hgt + 18f, z0 + 35f), new Vector3(30f, 36f, 50f), Quaternion.identity));
                }
                float zg = z0 + 80f;                           // centre of the cross street after this block
                street.Add((W(0f, -0.5f, zg), new Vector3(104f, 1f, 20f), Quaternion.identity));
                foreach (float side in new[] { -1f, 1f }) towers.Add((W(side * 53f, 50f, zg), new Vector3(2f, 100f, 20f), Quaternion.identity));
                for (int j = -7; j <= 7; j++) white.Add((W(j * 1.1f, 0.013f, zg - 8f), new Vector3(0.6f, 0.02f, 3f), Quaternion.identity));
                // a traffic-light mast on the near corner, arm over the road, two heads
                poles.Add((W(9.5f, 3f, zg - 9f), new Vector3(0.22f, 6f, 0.22f), Quaternion.identity));
                poles.Add((W(5.5f, 6f, zg - 9f), new Vector3(9f, 0.16f, 0.16f), Quaternion.identity));
                foreach (float hx in new[] { 2.5f, 5.5f }) { poles.Add((W(hx, 5.5f, zg - 9f), new Vector3(0.4f, 1.1f, 0.32f), Quaternion.identity)); green.Add((W(hx, 5.5f, zg - 9.2f), new Vector3(0.22f, 0.22f, 0.04f), Quaternion.identity)); }
            }
            Merged(g, "Street Cross", street, A.Asphalt, 8f, true, SurfaceKind.Concrete, 0.04f);
            Merged(g, "Towers", towers, A.Tower, 8f, true, SurfaceKind.Concrete, 0.05f);
            Merged(g, "Yellow Lines", yellow, A.PaintYellow, 1f, false);
            Merged(g, "White Markings", white, A.PaintWhite, 1f, false);
            Merged(g, "Traffic Poles", poles, A.Steel, 1f, false);
            Merged(g, "Traffic Greens", green, A.ExitGreen, 1f, false);
            RegisterMap(6, g, W(-3f, 0f, 0f), Vector3.left, true, new Bounds(W(0f, 60f, 0f), new Vector3(130f, 260f, Len + 20f)),
                new Color(0.66f, 0.7f, 0.74f), 0.012f, new Color(0.56f, 0.6f, 0.65f), 0f, null, W(0f, 9f, -50f), W(0f, 30f, 200f));
            AddWrap(g, o, Vector3.forward, 135f, 180f, 70f);
        }

        // ------------------------------------------------------------------------------------------ 7. bluebell corridor (endless)

        private static void BuildBluebellCorridor(Transform g, Vector3 o)
        {
            Vector3 W(float x, float y, float z) => o + new Vector3(x, y, z);
            const float L = 144f;
            Box(g, "Flower Floor", W(0f, -0.5f, 0f), new Vector3(7f, 1f, L + 2f), A.Bluebell, 6f, true, SurfaceKind.Grass, 0.03f);
            Box(g, "Corridor Ceiling", W(0f, 3.95f, 0f), new Vector3(8f, 0.5f, L + 2f), Tint(A.Concrete, new Color(0.9f, 0.9f, 0.88f)), 4f, true, SurfaceKind.Concrete, 0.05f);
            // the window wall (west): a low wall, a glass band with mullions, a high wall; the elevator hole at z = 0
            var low = new List<(Vector3, Vector3, Quaternion)>();
            WallWithRects(low, false, o.x - 4f, o.z - L / 2, o.z + L / 2, 0.9f, 1f, new List<WRect> { new WRect { a = o.z - 1f, b = o.z + 1f, y0 = 0f, y1 = 2.6f } });
            WallWithRects(low, false, o.x - 4f, o.z - L / 2, o.z + L / 2, 0.9f, 1f, new List<WRect>());
            low.Clear();
            WallWithRects(low, false, o.x - 4f, o.z - L / 2, o.z + L / 2, 0.9f, 1f, new List<WRect> { new WRect { a = o.z - 1f, b = o.z + 1f, y0 = 0f, y1 = 2.6f } });
            low.Add((W(-4f, 3.3f, 0f), new Vector3(1f, 1.2f, L), Quaternion.identity));        // above the glass band y 2.7..3.9
            low.Add((W(-4f, 2.65f, 0f), new Vector3(1f, 0.1f, 2f), Quaternion.identity));       // lintel over the elevator hole
            Merged(g, "Window Wall", low, Tint(A.PaintWhite, new Color(0.35f, 0.4f, 0.5f)), 3f, true, SurfaceKind.Concrete, 0.05f);
            var mull = new List<(Vector3, Vector3, Quaternion)>(); var doors = new List<(Vector3, Vector3, Quaternion)>(); var glass = new List<(Vector3, Vector3, Quaternion)>();
            glass.Add((W(-3.9f, 1.8f, -37f), new Vector3(0.04f, 1.8f, L / 2 - 2f), Quaternion.identity));
            glass.Add((W(-3.9f, 1.8f, 37f + 0f), new Vector3(0.04f, 1.8f, L / 2 - 2f), Quaternion.identity));
            for (float z = -L / 2 + 1f; z < L / 2; z += 2f) if (Mathf.Abs(z) > 1.5f) mull.Add((W(-3.85f, 1.8f, z), new Vector3(0.12f, 1.9f, 0.12f), Quaternion.identity));
            for (int k = -6; k <= 5; k++) { float z = 6f + 12f * k; doors.Add((W(-3.55f, 1.1f, z), new Vector3(0.1f, 2.2f, 0.9f), Quaternion.identity)); Text(g, "3", W(-3.47f, 1.75f, z + 0.55f), 0.1f, new Color(0.9f, 0.9f, 0.9f), Quaternion.LookRotation(Vector3.left)); }
            Merged(g, "Window Glass", glass, A.Glass, 1f, false);
            Merged(g, "Mullions", mull, A.DoorWood, 1f, false);
            Merged(g, "Doors", doors, A.DoorWood, 1f, false);
            // the open side (east): a sill wall, white pillars every 4 m, sky and sea beyond
            var sill = new List<(Vector3, Vector3, Quaternion)> { (W(3.75f, 0.45f, 0f), new Vector3(0.5f, 0.9f, L), Quaternion.identity) };
            var pillars = new List<(Vector3, Vector3, Quaternion)>(); var lamps = new List<(Vector3, Vector3, Quaternion)>();
            for (float z = -L / 2 + 2f; z < L / 2; z += 4f) pillars.Add((W(3.75f, 2.4f, z), new Vector3(0.5f, 3.0f, 0.5f), Quaternion.identity));
            Merged(g, "Sill Wall", sill, Tint(A.PaintWhite, new Color(0.85f, 0.88f, 0.92f)), 2f, true, SurfaceKind.Concrete, 0.05f);
            Merged(g, "Pillars", pillars, Tint(A.PaintWhite, new Color(0.9f, 0.9f, 0.92f)), 2f, true, SurfaceKind.Concrete, 0.05f);
            for (float z = -L / 2 + 4f; z < L / 2; z += 8f)
            {
                Shape(g, "Ceiling Lamp", Shapes.Cylinder(10), A.Steel, W(0f, 3.55f, z), new Vector3(0.3f, 1.2f, 0.3f), new Vector3(90f, 0f, 0f));
                Shape(g, "Lamp Tube", Shapes.Cylinder(8), A.Fluoro, W(0f, 3.4f, z), new Vector3(0.14f, 1.1f, 0.14f), new Vector3(90f, 0f, 0f));
            }
            Box(g, "The Sea", W(0f, -60f, 0f), new Vector3(1600f, 1f, 1600f), A.Sea, 1f, false);
            // bluebells: a 24 m pattern repeated, so the flowers loop with the corridor
            var flowers = new List<(Mesh, Matrix4x4)>(); var rng = new System.Random(33);
            for (int i = 0; i < 520; i++)
            {
                Vector3 p = new Vector3(-3.3f + (float)rng.NextDouble() * 6.6f, 0f, (float)rng.NextDouble() * 24f); float h = 0.25f + (float)rng.NextDouble() * 0.25f;
                for (int rep = -3; rep < 3; rep++)
                    flowers.Add((Shapes.Cone(5), Matrix4x4.TRS(W(p.x, h * 0.5f, p.z + rep * 24f), Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f), new Vector3(0.1f, h, 0.1f))));
            }
            MergeMeshes(g, "Bluebells", flowers, Tint(A.PaintWhite, new Color(0.35f, 0.35f, 0.9f)));
            RegisterMap(7, g, W(-3.5f, 0f, 0f), Vector3.left, false, new Bounds(W(0f, 10f, 0f), new Vector3(30f, 90f, L + 20f)),
                new Color(0.7f, 0.8f, 0.92f), 0.0022f, new Color(0.62f, 0.68f, 0.78f), 1f, A.SkyDay, W(2f, 3f, -68f), W(0f, 1.2f, 40f));
            AddWrap(g, o, Vector3.forward, 36f, 48f, 15f);
        }

        // ------------------------------------------------------------------------------------------ 8. the monolith

        private static void BuildMonolith(Transform g, Vector3 o)
        {
            Vector3 W(float x, float y, float z) => o + new Vector3(x, y, z);
            Box(g, "Endless Grass", W(0f, -0.5f, 0f), new Vector3(2000f, 1f, 2000f), A.FieldGrass, 6f, true, SurfaceKind.Grass, 0.03f);
            var mono = Box(g, "Monolith", W(0f, 1.7f, 90f), new Vector3(2.4f, 3.4f, 0.4f), Tint(A.Screen, new Color(0.02f, 0.02f, 0.025f)), 1f, true, SurfaceKind.Metal, 0.05f);
            var pad = mono.AddComponent<Pad>();
            var pb = mono.AddComponent<PlayButton>(); pb.pad = pad; pb.destination = _outpostSpawn; pb.message = "BACK IN THE BREAKROOM";
            Text(g, "TOUCH", W(0f, 3.8f, 89.7f), 0.3f, new Color(0.7f, 0.9f, 0.85f), Quaternion.LookRotation(Vector3.forward));
            CloudPuffs(g, W(0f, 0f, 150f), 420f, 14, 2, 90f, 170f);
            RegisterMap(8, g, W(0f, 0f, -4f), Vector3.back, true, new Bounds(W(0f, 60f, 0f), new Vector3(1800f, 300f, 1800f)),
                new Color(0.66f, 0.8f, 0.78f), 0.0009f, new Color(0.6f, 0.68f, 0.62f), 1f, A.SkyTeal, W(6f, 1.7f, -12f), W(0f, 1.7f, 90f));
        }

        // ------------------------------------------------------------------------------------------ 9. tube world (endless)

        private static void BuildTubeWorld(Transform g, Vector3 o)
        {
            Vector3 W(float x, float y, float z) => o + new Vector3(x, y, z);
            const float R = 28f, L = 144f; const int Seg = 64;
            int rings = (int)(L / 6f);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= rings; i++)
            {
                float z = -L / 2 + i * 6f;
                for (int j = 0; j <= Seg; j++)
                {
                    float th = j / (float)Seg * Mathf.PI * 2f;
                    v.Add(new Vector3(Mathf.Sin(th) * R, R - Mathf.Cos(th) * R, z)); n.Add(new Vector3(-Mathf.Sin(th), Mathf.Cos(th), 0f)); uv.Add(new Vector2(th * R / 10f, z / 10f));
                }
            }
            for (int i = 0; i < rings; i++) for (int j = 0; j < Seg; j++)
                {
                    int a = i * (Seg + 1) + j, b = a + 1, c = a + (Seg + 1), d = c + 1;
                    t.Add(a); t.Add(b); t.Add(d); t.Add(a); t.Add(d); t.Add(c);
                }
            // keep the winding that faces the inside of the tube
            Vector3 e1 = v[t[1]] - v[t[0]], e2 = v[t[2]] - v[t[0]];
            if (Vector3.Dot(Vector3.Cross(e1, e2), n[t[0]]) < 0f) for (int i = 0; i < t.Count; i += 3) { int tmp = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = tmp; }
            var mesh = new Mesh { name = "Tube", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            var tube = new GameObject("Grass Tube"); tube.transform.SetParent(g, false); tube.transform.position = o;
            tube.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = tube.AddComponent<MeshRenderer>(); mr.sharedMaterial = Tint(A.FieldGrass, new Color(0.85f, 0.95f, 0.5f)); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            tube.AddComponent<MeshCollider>().sharedMesh = mesh; Surface(tube, SurfaceKind.Grass, 0.03f);
            // houses all round the inside, in rings every 12 m (so the tube can loop)
            var walls = new List<(Vector3, Vector3, Quaternion)>(); var roofs = new List<(Vector3, Vector3, Quaternion)>(); var doors = new List<(Vector3, Vector3, Quaternion)>();
            for (int ring = -6; ring <= 6; ring++)
            {
                float z = ring * 12f;
                for (int j = 0; j < 20; j++)
                {
                    float th = (j + (ring % 2 == 0 ? 0f : 0.5f)) / 20f * Mathf.PI * 2f;
                    if (Mathf.Abs(z) < 14f && Mathf.Min(th, Mathf.PI * 2f - th) < 0.7f) continue;      // keep the arrival floor clear
                    Vector3 p = W(Mathf.Sin(th) * R, R - Mathf.Cos(th) * R, z);
                    Vector3 up = new Vector3(-Mathf.Sin(th), Mathf.Cos(th), 0f);
                    var q = Quaternion.LookRotation(Vector3.forward, up);
                    walls.Add((p + up * 1.5f, new Vector3(5f, 3f, 7f), q));
                    float s = 5.6f / 1.4142f;
                    roofs.Add((p + up * 3f, new Vector3(s, s, 7.4f), q * Quaternion.Euler(0f, 0f, 45f)));
                    doors.Add((p + up * 1.0f + q * new Vector3(0f, 0f, -3.52f), new Vector3(0.9f, 2f, 0.06f), q));
                }
            }
            Merged(g, "Tube Houses", walls, Tint(A.WhiteHouse, new Color(0.85f, 0.9f, 1f)), 1f, false);
            Merged(g, "Tube Roofs", roofs, A.RoofDark, 1f, false);
            Merged(g, "Tube Doors", doors, A.Screen, 1f, false);
            RegisterMap(9, g, W(0f, 0f, -8f), Vector3.back, true, new Bounds(W(0f, R, 0f), new Vector3(70f, 70f, L + 40f)),
                new Color(0.12f, 0.16f, 0.2f), 0.007f, new Color(0.55f, 0.6f, 0.45f), 1f, A.SkyDay, W(0f, 4f, -60f), W(0f, 14f, 60f));
            AddWrap(g, o, Vector3.forward, 36f, 48f, 40f);
        }
    }
}
