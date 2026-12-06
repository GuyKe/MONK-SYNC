using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        /// <summary>Collects little decorative boxes per chunk and material, then merges each pile into one mesh (cheap to draw).</summary>
        private sealed class Batch
        {
            private readonly Dictionary<(Transform, Material), List<(Vector3, Vector3, Quaternion)>> _d = new Dictionary<(Transform, Material), List<(Vector3, Vector3, Quaternion)>>();
            public void Add(Transform chunk, Material mat, Vector3 c, Vector3 size, Quaternion? rot = null)
            {
                var key = (chunk, mat);
                if (!_d.TryGetValue(key, out var l)) _d[key] = l = new List<(Vector3, Vector3, Quaternion)>();
                l.Add((c, size, rot ?? Quaternion.identity));
            }
            public void Flush(string name, bool collider = false)
            {
                foreach (var kv in _d) Merged(kv.Key.Item1, name, kv.Value, kv.Key.Item2, 2f, collider, SurfaceKind.Metal, 0.06f);
                _d.Clear();
            }
        }

        private static readonly Vector3[] Dirs = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };

        /// <summary>Pipes, cable trays, stains, wall lamps, fuse boxes, status lights and debris on the walls and floors of a grid zone.</summary>
        private static void DetailGridZone(GridZone z, int seed, float wallHeight, bool lamps, bool bones = false)
        {
            var rng = new System.Random(seed);
            var map = z.map;
            var pipes = new Batch(); var stains = new Batch(); var leds = new Batch(); var paint = new Batch(); var gear = new Batch();
            Material stainMat = Tint(A.ConcreteDark, new Color(0.18f, 0.2f, 0.18f)), streak = Tint(A.ConcreteDark, new Color(0.22f, 0.12f, 0.08f));
            int[] dxs = { 1, -1, 0, 0 }, dzs = { 0, 0, 1, -1 };
            float cell = z.cell;
            for (int gz = 0; gz < map.H; gz++)
                for (int gx = 0; gx < map.W; gx++)
                {
                    if (!map.IsOpen(gx, gz)) continue;
                    var chunk = z.ChunkAt(gx, gz);
                    Vector3 c = z.Centre(gx, gz);
                    // floor: stains, debris, the odd bone or puddle
                    if (rng.NextDouble() < 0.07) stains.Add(chunk, stainMat, c + new Vector3((float)rng.NextDouble() - 0.5f, 0.012f, (float)rng.NextDouble() - 0.5f) * cell * 0.6f, new Vector3(0.8f + (float)rng.NextDouble() * 1.4f, 0.01f, 0.8f + (float)rng.NextDouble() * 1.4f), Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f));
                    if (rng.NextDouble() < 0.06)
                        for (int i = 0; i < 4; i++) gear.Add(chunk, bones ? A.PaintWhite : A.Rust, c + new Vector3((float)rng.NextDouble() - 0.5f, 0.05f, (float)rng.NextDouble() - 0.5f) * cell * 0.7f, new Vector3(0.12f + (float)rng.NextDouble() * 0.3f, 0.06f, 0.1f + (float)rng.NextDouble() * 0.15f), Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f));
                    for (int d = 0; d < 4; d++)
                    {
                        if (map.IsGeometryOpen(gx + dxs[d], gz + dzs[d])) continue;
                        Vector3 n = -Dirs[d];                                     // points away from the wall, into the room
                        Vector3 w = c + Dirs[d] * (cell * 0.5f - 0.18f);          // on the wall face
                        Vector3 along = Vector3.Cross(Vector3.up, n);             // runs along the wall
                        bool alongX = Mathf.Abs(along.x) > 0.5f;
                        double r = rng.NextDouble();
                        if (r < 0.34)           // horizontal pipes
                        {
                            float y = wallHeight - 0.7f - (float)rng.NextDouble() * 0.4f;
                            pipes.Add(chunk, rng.NextDouble() < 0.5 ? A.Rust : A.Steel, w + n * 0.12f + Vector3.up * y, alongX ? new Vector3(cell, 0.22f, 0.22f) : new Vector3(0.22f, 0.22f, cell));
                            if (rng.NextDouble() < 0.5) pipes.Add(chunk, A.Rust, w + n * 0.1f + Vector3.up * (y - 0.32f), alongX ? new Vector3(cell, 0.12f, 0.12f) : new Vector3(0.12f, 0.12f, cell));
                        }
                        else if (r < 0.46)      // a cable tray under the ceiling
                            pipes.Add(chunk, A.ConcreteDark, w + n * 0.2f + Vector3.up * (wallHeight - 0.25f), alongX ? new Vector3(cell, 0.06f, 0.4f) : new Vector3(0.4f, 0.06f, cell));
                        else if (r < 0.53)      // a rusty streak down the wall
                            paint.Add(chunk, streak, w + n * 0.03f + Vector3.up * (wallHeight * 0.5f), alongX ? new Vector3(0.25f + (float)rng.NextDouble() * 0.4f, wallHeight * 0.9f, 0.02f) : new Vector3(0.02f, wallHeight * 0.9f, 0.25f + (float)rng.NextDouble() * 0.4f));
                        else if (r < 0.60)      // hazard stripes at the foot of the wall
                            paint.Add(chunk, A.Hazard, w + n * 0.03f + Vector3.up * 0.25f, alongX ? new Vector3(cell * 0.7f, 0.3f, 0.02f) : new Vector3(0.02f, 0.3f, cell * 0.7f));
                        else if (r < 0.67)      // fuse box with a status light
                        {
                            gear.Add(chunk, A.Steel, w + n * 0.12f + Vector3.up * 1.4f, alongX ? new Vector3(0.6f, 0.8f, 0.22f) : new Vector3(0.22f, 0.8f, 0.6f));
                            leds.Add(chunk, rng.NextDouble() < 0.6 ? A.ExitGreen : A.ExitRed, w + n * 0.25f + Vector3.up * 1.7f, new Vector3(0.07f, 0.07f, 0.07f));
                        }
                        else if (r < 0.71 && lamps)    // a caged wall lamp that sometimes flickers
                        {
                            var lampGo = Box(chunk, "Wall Lamp", w + n * 0.16f + Vector3.up * 2.6f, new Vector3(0.28f, 0.2f, 0.28f), A.PanelOn, 1f, false);
                            if (rng.NextDouble() < 0.5) { var f = lampGo.AddComponent<FlickerLight>(); f.panel = lampGo.GetComponent<Renderer>(); f.on = A.PanelOn; f.off = A.PanelOff; f.chance = 0.35f; }
                        }
                        else if (r < 0.735)     // a fire extinguisher
                            Shape(chunk, "Extinguisher", Shapes.Cylinder(8), Tint(A.Plastic, new Color(0.8f, 0.1f, 0.08f)), w + n * 0.15f + Vector3.up * 1.0f, new Vector3(0.18f, 0.5f, 0.18f));
                    }
                }
            pipes.Flush("Pipes", true); stains.Flush("Stains"); leds.Flush("Status Lights"); paint.Flush("Paint"); gear.Flush("Gear", true);
        }

        /// <summary>Sandbags, ammo-box stacks, barrels, pallets and crate stacks: cover and clutter, with colliders.</summary>
        private static void ScatterClutter(Transform parent, Vector3 centre, float halfX, float halfZ, int count, System.Random rng, float y = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 p = centre + new Vector3((float)(rng.NextDouble() * 2 - 1) * halfX, y, (float)(rng.NextDouble() * 2 - 1) * halfZ);
                switch (rng.Next(4))
                {
                    case 0:
                        Shape(parent, "Barrel", Shapes.Cylinder(8), rng.NextDouble() < 0.5 ? A.Rust : Tint(A.Plastic, new Color(0.2f, 0.4f, 0.55f)), p + Vector3.up * 0.45f, new Vector3(0.6f, 0.9f, 0.6f), null, true, SurfaceKind.Metal, 0.05f);
                        break;
                    case 1:
                        for (int k = 0; k < 3; k++) Box(parent, "Pallet", p + Vector3.up * (0.08f + k * 0.15f), new Vector3(1.2f, 0.08f, 1.0f), A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
                        Box(parent, "Pallet Crate", p + Vector3.up * 0.8f, new Vector3(0.9f, 0.7f, 0.8f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.03f);
                        break;
                    case 2:
                        RBox(parent, "Sandbag Wall", p + Vector3.up * 0.4f, new Vector3(1.8f, 0.8f, 0.6f), Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f), Tint(A.Fabric, new Color(0.5f, 0.45f, 0.3f)), 1f, true, SurfaceKind.Crate, 0.05f);
                        break;
                    default:
                        Box(parent, "Crate Stack", p + Vector3.up * 0.5f, new Vector3(1f, 1f, 1f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.03f);
                        Box(parent, "Crate Stack", p + new Vector3(0.2f, 1.4f, 0.1f), new Vector3(0.8f, 0.8f, 0.8f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.03f);
                        break;
                }
            }
        }

        // ------------------------------------------------------------------ zone detail passes

        private static void DetailAtrium(Transform root)
        {
            var g = Group(root, "Atrium Details");
            var rng = new System.Random(Seed + 12);
            var pipes = new List<(Vector3, Vector3, Quaternion)>();
            for (int i = 0; i < 18; i++)      // big vertical pipes up the walls, and horizontal runs
            {
                float t = (float)rng.NextDouble() * 38f - 19f;
                int wall = rng.Next(4);
                Vector3 p = wall == 0 ? new Vector3(-20.9f, 11f, t) : wall == 1 ? new Vector3(20.9f, 11f, t) : wall == 2 ? new Vector3(t, 11f, -20.9f) : new Vector3(t, 11f, 20.9f);
                pipes.Add((p, new Vector3(0.45f, AtH - 3f, 0.45f), Quaternion.identity));
            }
            for (int i = 0; i < 8; i++)
            {
                float y = 4f + (float)rng.NextDouble() * 15f; bool x = rng.Next(2) == 0; float s = rng.Next(2) == 0 ? -20.7f : 20.7f;
                pipes.Add((x ? new Vector3(0f, y, s) : new Vector3(s, y, 0f), x ? new Vector3(40f, 0.35f, 0.35f) : new Vector3(0.35f, 0.35f, 40f), Quaternion.identity));
            }
            Merged(g, "Pipes", pipes, A.Rust, 2f, true, SurfaceKind.Metal, 0.06f);
            // hazard-striped step edges and painted floor markings
            var paint = new List<(Vector3, Vector3, Quaternion)>();
            foreach (float y in new[] { 7f, SlideY })
                for (int side = 0; side < 4; side++)
                {
                    bool ax = side < 2; float f = (side % 2 == 0 ? -1f : 1f) * 16.5f;
                    paint.Add((ax ? new Vector3(0f, y + 0.01f, f) : new Vector3(f, y + 0.01f, 0f), ax ? new Vector3(36f, 0.02f, 0.18f) : new Vector3(0.18f, 0.02f, 36f), Quaternion.identity));
                }
            Merged(g, "Catwalk Paint", paint, A.PaintYellow, 1f, false);
            for (int i = 0; i < 6; i++) Box(g, "Floor Number", new Vector3(-18f + i * 7.2f, 0.015f, -19.4f), new Vector3(2f, 0.02f, 0.5f), A.PaintWhite, 1f, false);
            ScatterClutter(g, new Vector3(0f, 0f, 0f), 18f, 18f, 18, rng);
            // hanging chains and a few steam leaks
            for (int i = 0; i < 10; i++)
                Box(g, "Chain", new Vector3((float)rng.NextDouble() * 34f - 17f, AtH - 4f, (float)rng.NextDouble() * 34f - 17f), new Vector3(0.1f, 8f, 0.1f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            for (int i = 0; i < 4; i++) { var s = new GameObject("Steam Leak"); s.transform.SetParent(g, false); s.transform.position = new Vector3(-19f + i * 12.5f, 1.2f, i % 2 == 0 ? -20.5f : 20.5f); s.AddComponent<SteamVent>().direction = Vector3.up; }
            // the roof is hung with warning beacons
            for (int i = 0; i < 4; i++)
            {
                var b = Box(g, "Warning Beacon", new Vector3(i % 2 == 0 ? -20.5f : 20.5f, AtH - 2f, i < 2 ? -10f : 10f), new Vector3(0.4f, 0.4f, 0.4f), A.ExitRed, 1f, false);
                b.AddComponent<Spinner>().degreesPerSecond = 180f;
            }
        }

        private static void DetailCooling(Transform root, float z0, float z1)
        {
            var g = Group(root, "Cooling Details");
            var rng = new System.Random(Seed + 14);
            // great pipes along the walls, valve wheels, spinning warning lights over the walkway
            var pipes = new List<(Vector3, Vector3, Quaternion)>();
            for (int i = 0; i < 6; i++)
            {
                float y = -6f - i * 5f;
                pipes.Add((new Vector3(0f, y, z1 - 0.8f), new Vector3(70f, 0.7f, 0.7f), Quaternion.identity));
                pipes.Add((new Vector3(-38.5f, y, (z0 + z1) / 2), new Vector3(0.7f, 0.7f, z1 - z0 - 4f), Quaternion.identity));
            }
            Merged(g, "Pipes", pipes, A.Rust, 2f, true, SurfaceKind.Metal, 0.06f);
            for (int i = 0; i < 6; i++)
            {
                var w = Shape(g, "Valve Wheel", Shapes.Cylinder(10), A.Steel, new Vector3(-20f + i * 8f, -9f, z1 - 1.6f), new Vector3(0.9f, 0.08f, 0.9f), new Vector3(90f, 0f, 0f), true, SurfaceKind.Metal, 0.05f);
                w.AddComponent<Spinner>().axis = Vector3.up;
                w.GetComponent<Spinner>().degreesPerSecond = (i % 2 == 0 ? 1f : -1f) * 20f;
            }
            for (float zz = -20f; zz > z0 + 8f; zz -= 16f)
            {
                var b = Box(g, "Warning Light", new Vector3(0f, WalkY + 7f, zz), new Vector3(0.5f, 0.35f, 0.5f), A.ExitRed, 1f, false);
                b.AddComponent<Spinner>().degreesPerSecond = 240f;
                Box(g, "Light Bracket", new Vector3(0f, WalkY + 8.5f, zz), new Vector3(0.08f, 3f, 0.08f), A.Steel, 1f, false);
                var l = new GameObject("Beacon Glow"); l.transform.SetParent(g, false); l.transform.position = new Vector3(0f, WalkY + 6.8f, zz);
                var lt = l.AddComponent<Light>(); lt.type = LightType.Point; lt.range = 14f; lt.intensity = 1.2f; lt.color = new Color(1f, 0.25f, 0.15f); lt.shadows = LightShadows.None;
            }
            for (int i = 0; i < 5; i++) { var s = new GameObject("Steam Leak"); s.transform.SetParent(g, false); s.transform.position = new Vector3(-8f + i * 4f, WalkY - 1.5f, z1 - 1.2f - i * 9f); s.AddComponent<SteamVent>().direction = Vector3.down + Vector3.right * 0.3f; }
            // painted depth gauge up the cooling wall
            for (int i = 0; i < 9; i++)
                Text(g, (i * 5).ToString() + " M", new Vector3(-27.5f - i * 0.0f, CoolBottom + 3f + i * 4.5f, (z0 + z1) / 2), 0.35f, new Color(0.9f, 0.9f, 0.8f), Quaternion.LookRotation(Vector3.right * -1f));
            // stencilled walkway numbers
            for (int i = 0; i < 4; i++) Box(g, "Walkway Paint", new Vector3(0f, WalkY + 0.01f, -24f - i * 12f), new Vector3(2.6f, 0.02f, 0.3f), A.PaintYellow, 1f, false);
        }

        private static void DetailExcavation(Transform root)
        {
            var g = Group(root, "Excavation Details");
            var rng = new System.Random(Seed + 15);
            var map = _exc.map;
            // mine carts on rails along some straight tunnels, lanterns, and the odd pickaxe
            int carts = 0;
            for (int gz = 4; gz < map.H - 4 && carts < 6; gz += 5)
            {
                int run = 0, start = 0;
                for (int gx = 2; gx < map.W - 2; gx++)
                {
                    if (map.IsOpen(gx, gz) && map.IsOpen(gx, gz + 1)) { if (run == 0) start = gx; run++; }
                    else { if (run >= 8) { MakeCartRun(g, start, gz, run); carts++; } run = 0; }
                }
            }
            for (int i = 0; i < 30; i++)
            {
                int gx = rng.Next(map.W), gz = rng.Next(map.H);
                if (!map.IsOpen(gx, gz)) continue;
                Vector3 c = _exc.Centre(gx, gz);
                var lamp = Box(g, "Lantern", c + new Vector3(0f, 2.6f, 0f), new Vector3(0.22f, 0.3f, 0.22f), A.CrystalAmber, 1f, false);
                Box(g, "Lantern Chain", c + new Vector3(0f, 4.3f, 0f), new Vector3(0.04f, 3.4f, 0.04f), A.Steel, 1f, false);
                if (i % 5 == 0) { var l = new GameObject("Lantern Light"); l.transform.SetParent(_exc.ChunkAt(gx, gz), false); l.transform.position = c + new Vector3(0f, 2.6f, 0f); var lt = l.AddComponent<Light>(); lt.type = LightType.Point; lt.range = 9f; lt.intensity = 1.1f; lt.color = new Color(1f, 0.7f, 0.3f); lt.shadows = LightShadows.None; }
                if (rng.NextDouble() < 0.3) { var f = lamp.AddComponent<FlickerLight>(); f.panel = lamp.GetComponent<Renderer>(); f.on = A.CrystalAmber; f.off = A.PanelOff; f.chance = 0.3f; }
            }
            DetailGridZone(_exc, Seed + 16, 6f, false, true);
        }

        /// <summary>Outpost Zero: lived-in clutter, roots and moss creeping through the cracks, benches, posters, banners and warm lamps.</summary>
        private static void DetailOutpost(Transform root)
        {
            var g = Group(root, "Outpost Details");
            var rng = new System.Random(Seed + 17);
            ScatterClutter(g, new Vector3(-80f, OutY, -8f), 17f, 8f, 10, rng);
            // benches and a water cooler in the middle of the lobby
            foreach (float bx in new[] { -84f, -76f })
            {
                Box(g, "Bench Seat", new Vector3(bx, OutY + 0.5f, 3f), new Vector3(3f, 0.12f, 0.8f), A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
                Box(g, "Bench Back", new Vector3(bx, OutY + 0.95f, 3.35f), new Vector3(3f, 0.6f, 0.1f), A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
                foreach (float lx in new[] { -1.3f, 1.3f }) Box(g, "Bench Leg", new Vector3(bx + lx, OutY + 0.25f, 3f), new Vector3(0.1f, 0.5f, 0.7f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            }
            Box(g, "Water Cooler", new Vector3(-80f, OutY + 0.55f, 8f), new Vector3(0.5f, 1.1f, 0.5f), A.Plastic, 1f, true, SurfaceKind.Metal, 0.05f);
            Shape(g, "Water Jug", Shapes.Cylinder(8), A.Glass, new Vector3(-80f, OutY + 1.5f, 8f), new Vector3(0.38f, 0.5f, 0.38f));
            // a bulletin board with notes, a map and a mural on the north wall
            Box(g, "Bulletin Board", new Vector3(-81f, OutY + 2.6f, 19.95f), new Vector3(4f, 2.2f, 0.1f), A.Beam, 1f, false);
            Color[] paper = { new Color(0.95f, 0.9f, 0.7f), new Color(0.8f, 0.9f, 0.95f), new Color(0.95f, 0.8f, 0.8f) };
            for (int i = 0; i < 8; i++)
                Box(g, "Note", new Vector3(-82.6f + (i % 4) * 1.05f, OutY + 3.1f - (i / 4) * 0.9f, 19.9f), new Vector3(0.7f, 0.55f, 0.02f), Tint(A.PaintWhite, paper[i % 3]), 1f, false);
            Text(g, "NOTICE", new Vector3(-81f, OutY + 3.9f, 19.88f), 0.12f, new Color(0.2f, 0.1f, 0.05f), Quaternion.identity);
            Sign(g, "DO NOT SPEAK\nTHEY HEAR EVERYTHING", new Vector3(-95f, OutY + 3.4f, 19.97f), Vector3.back, 0.2f, false, new Color(1f, 0.3f, 0.2f));
            // hanging banners and lamps
            for (int i = 0; i < 4; i++)
            {
                Box(g, "Banner", new Vector3(-95f + i * 10f, OutY + 6.5f, -19.97f), new Vector3(1.6f, 4f, 0.05f), Tint(A.Fabric, i % 2 == 0 ? new Color(0.5f, 0.12f, 0.1f) : new Color(0.15f, 0.3f, 0.45f)), 1f, false);
                var lamp = Box(g, "Hanging Lamp", new Vector3(-90f + i * 10f, OutY + 8.6f, 0f), new Vector3(1.4f, 0.14f, 0.3f), A.PanelOn, 1f, false);
                if (i % 2 == 1) { var f = lamp.AddComponent<FlickerLight>(); f.panel = lamp.GetComponent<Renderer>(); f.on = A.PanelOn; f.off = A.PanelOff; f.chance = 0.5f; }
                Box(g, "Lamp Cable", new Vector3(-90f + i * 10f, OutY + 9.4f, 0f), new Vector3(0.04f, 1.6f, 0.04f), A.Steel, 1f, false);
            }
            // roots and moss working through the cracked concrete, with a little glow
            var rootParts = new List<(Mesh, Matrix4x4)>(); var mossParts = new List<(Mesh, Matrix4x4)>();
            var cone = Shapes.Cone(5); var box = Shapes.Box();
            for (int i = 0; i < 24; i++)
            {
                float t = (float)rng.NextDouble() * 36f - 18f, len = 3f + (float)rng.NextDouble() * 6f;
                int wall = rng.Next(3);
                Vector3 p = wall == 0 ? new Vector3(-99.98f, OutY + 9.5f - len / 2, t) : wall == 1 ? new Vector3(-80f + t, OutY + 9.5f - len / 2, 19.98f) : new Vector3(-80f + t, OutY + 9.5f - len / 2, -19.98f);
                rootParts.Add((cone, Matrix4x4.TRS(p, Quaternion.Euler(180f, 0f, (float)rng.NextDouble() * 12f), new Vector3(0.6f, len, 0.6f))));
                mossParts.Add((box, Matrix4x4.TRS(p + new Vector3(0f, -len * 0.3f, 0f), Quaternion.identity, wall == 0 ? new Vector3(0.04f, 0.9f, 0.9f) : new Vector3(0.9f, 0.9f, 0.04f))));
            }
            MergeMeshes(g, "Roots", rootParts, A.Root);
            MergeMeshes(g, "Moss", mossParts, A.Moss);
            // sunlit dust in the beams
            var dust = new GameObject("Sun Dust"); dust.transform.SetParent(g, false); dust.transform.position = new Vector3(-80f, OutY + 5f, 0f);
            var ps = dust.AddComponent<ParticleSystem>();
            var main = ps.main; main.loop = true; main.startLifetime = 12f; main.startSpeed = 0.1f; main.startSize = 0.05f; main.maxParticles = 160; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emi = ps.emission; emi.rateOverTime = 12f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34f, 8f, 34f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = A.Dust;
        }

        private static void MakeCartRun(Transform parent, int start, int gz, int run)
        {
            Vector3 a = _exc.Centre(start + 1, gz, 0.05f), b = _exc.Centre(start + run - 2, gz, 0.05f);
            float len = (b - a).magnitude;
            Vector3 mid = (a + b) / 2;
            foreach (float off in new[] { -0.5f, 0.5f }) Box(parent, "Rail", mid + new Vector3(0f, 0f, off + 1.5f), new Vector3(len, 0.08f, 0.1f), A.Steel, 1f, false);
            for (float x = 0f; x < len; x += 1.2f) Box(parent, "Sleeper", a + new Vector3(x, -0.02f, 1.5f), new Vector3(0.2f, 0.06f, 1.4f), A.Beam, 1f, false);
            Vector3 cart = a + new Vector3(len * 0.4f, 0f, 1.5f);
            Box(parent, "Mine Cart", cart + Vector3.up * 0.6f, new Vector3(1.8f, 0.9f, 1.1f), A.Rust, 1f, true, SurfaceKind.Metal, 0.05f);
            Box(parent, "Cart Wheels", cart + Vector3.up * 0.15f, new Vector3(1.4f, 0.3f, 1.3f), A.Steel, 1f, false);
            Node(parent, cart + Vector3.up * 1.2f, LootTier.Rare);
        }
    }
}
