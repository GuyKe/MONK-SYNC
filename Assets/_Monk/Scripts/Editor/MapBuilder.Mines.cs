using Monk.Locomotion;
using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using Monk.Monsters;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private static GridZone _mines;
        private static Transform _minesSpawn;

        private static void MergeMeshes(Transform parent, string name, List<(Mesh mesh, Matrix4x4 m)> parts, Material mat)
        {
            if (parts.Count == 0) return;
            var ci = new CombineInstance[parts.Count];
            for (int i = 0; i < parts.Count; i++) { ci[i].mesh = parts[i].mesh; ci[i].transform = parts[i].m; }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(ci, true, true);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>The Deep Mines and Crystal Caverns: pitch-black winding tunnels, glowing crystals, timber supports, ropes, ziplines and the best loot.</summary>
        private static void BuildMines()
        {
            var root = Group(_root, "Deep Mines");
            var map = GridMap.Caves(Seed, 60, 60, 30, 30);
            const float cell = 3f, H = 6f;
            Vector3 origin = new Vector3(_shaftB.x - 31f * cell, -56f, _shaftB.z - 31f * cell);
            var noCeil = new HashSet<(int, int)> { (30, 30), (31, 30), (30, 31), (31, 31) };
            _mines = BuildGridZone(root, "Caves", map, origin, cell, H, A.Rock, A.Rock, A.Rock, null, noCeil, 3f);
            var props = Group(root, "Props");
            var rng = new System.Random(Seed + 23);

            var sp = new GameObject("Mines Spawn").transform;
            sp.SetParent(root, false);
            sp.position = _mines.Centre(27, 27, 0.05f);
            _minesSpawn = sp;

            // crystal clusters, merged per chunk and colour
            var cone = Shapes.Cone(5);
            var colours = new[] { A.CrystalCyan, A.CrystalMagenta, A.CrystalAmber };
            var perChunk = new Dictionary<(int, int, int), List<(Mesh, Matrix4x4)>>();
            var lightCandidates = new List<Vector3>();
            int[] dxs = { 1, -1, 0, 0 }, dzs = { 0, 0, 1, -1 };
            for (int i = 0; i < 240; i++)
            {
                int gx = rng.Next(map.W), gz = rng.Next(map.H);
                if (!map.IsOpen(gx, gz)) continue;
                int d = rng.Next(4);
                if (map.IsGeometryOpen(gx + dxs[d], gz + dzs[d])) continue;
                Vector3 wall = _mines.Centre(gx, gz) + new Vector3(dxs[d], 0f, dzs[d]) * (cell * 0.5f - 0.15f);
                int col = rng.Next(3);
                var key = (gx / _mines.chunkCells, gz / _mines.chunkCells, col);
                if (!perChunk.ContainsKey(key)) perChunk[key] = new List<(Mesh, Matrix4x4)>();
                int n = 3 + rng.Next(3);
                for (int k = 0; k < n; k++)
                {
                    Vector3 dir = (new Vector3(-dxs[d], 0f, -dzs[d]) * 0.6f + Vector3.up * (0.4f + (float)rng.NextDouble() * 0.6f) + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.5f).normalized;
                    Vector3 pos = wall + Vector3.up * (0.2f + (float)rng.NextDouble() * 3.5f) + new Vector3(dzs[d] != 0 ? ((float)rng.NextDouble() - 0.5f) * 2f : 0f, 0f, dxs[d] != 0 ? ((float)rng.NextDouble() - 0.5f) * 2f : 0f);
                    float h = 0.8f + (float)rng.NextDouble() * 1.4f;
                    perChunk[key].Add((cone, Matrix4x4.TRS(pos + dir * h * 0.5f, Quaternion.FromToRotation(Vector3.up, dir), new Vector3(0.35f, h, 0.35f))));
                }
                if (i % 14 == 0) lightCandidates.Add(wall + new Vector3(-dxs[d], 0f, -dzs[d]) * 1.2f + Vector3.up * 1.6f);
            }
            foreach (var kv in perChunk) MergeMeshes(_mines.chunkRoot[kv.Key.Item1, kv.Key.Item2], "Crystals", kv.Value, colours[kv.Key.Item3]);
            for (int i = 0; i < Mathf.Min(8, lightCandidates.Count); i++)
            {
                var pos = lightCandidates[i];
                map.ComputeReach(30, 30);
                var lg = new GameObject("Crystal Light");
                int cgx = Mathf.Clamp(Mathf.FloorToInt((pos.x - origin.x) / cell), 0, map.W - 1), cgz = Mathf.Clamp(Mathf.FloorToInt((pos.z - origin.z) / cell), 0, map.H - 1);
                lg.transform.SetParent(_mines.ChunkAt(cgx, cgz), false);
                lg.transform.position = pos;
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.range = 11f; l.intensity = 1.6f; l.shadows = LightShadows.None;
                l.color = i % 3 == 0 ? new Color(0.3f, 0.9f, 1f) : i % 3 == 1 ? new Color(1f, 0.35f, 0.85f) : new Color(1f, 0.65f, 0.25f);
            }

            // timber support frames across tunnels: pinch-climb them
            for (int gz = 2; gz < map.H - 2; gz += 5)
                for (int gx = 2; gx < map.W - 3; gx++)
                {
                    if (!(map.IsOpen(gx, gz) && map.IsOpen(gx + 1, gz) && !map.IsGeometryOpen(gx - 1, gz) && !map.IsGeometryOpen(gx + 2, gz))) continue;
                    Vector3 a = _mines.Centre(gx, gz, 0f) - new Vector3(cell * 0.5f - 0.25f, 0f, 0f), b = _mines.Centre(gx + 1, gz, 0f) + new Vector3(cell * 0.5f - 0.25f, 0f, 0f);
                    Box(props, "Support Post", a + Vector3.up * 2.7f, new Vector3(0.4f, 5.4f, 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    Box(props, "Support Post", b + Vector3.up * 2.7f, new Vector3(0.4f, 5.4f, 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    Box(props, "Support Beam", (a + b) * 0.5f + Vector3.up * 5.3f, new Vector3((b - a).x + 0.4f, 0.4f, 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    break;
                }
            for (int gx = 2; gx < map.W - 2; gx += 6)
                for (int gz = 2; gz < map.H - 3; gz++)
                {
                    if (!(map.IsOpen(gx, gz) && map.IsOpen(gx, gz + 1) && !map.IsGeometryOpen(gx, gz - 1) && !map.IsGeometryOpen(gx, gz + 2))) continue;
                    Vector3 a = _mines.Centre(gx, gz, 0f) - new Vector3(0f, 0f, cell * 0.5f - 0.25f), b = _mines.Centre(gx, gz + 1, 0f) + new Vector3(0f, 0f, cell * 0.5f - 0.25f);
                    Box(props, "Support Post", a + Vector3.up * 2.7f, new Vector3(0.4f, 5.4f, 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    Box(props, "Support Post", b + Vector3.up * 2.7f, new Vector3(0.4f, 5.4f, 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    Box(props, "Support Beam", (a + b) * 0.5f + Vector3.up * 5.3f, new Vector3(0.4f, 0.4f, (b - a).z + 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    break;
                }

            // ropes hanging from the ceiling in the open caverns
            for (int i = 0; i < 40; i++)
            {
                int gx = 3 + rng.Next(map.W - 6), gz = 3 + rng.Next(map.H - 6);
                int open = 0;
                for (int oz = -2; oz <= 2; oz++) for (int ox = -2; ox <= 2; ox++) if (map.IsOpen(gx + ox, gz + oz)) open++;
                if (open < 22 || (Mathf.Abs(gx - 30) < 3 && Mathf.Abs(gz - 30) < 3)) continue;
                var c = _mines.Centre(gx, gz);
                Shape(props, "Rope", Shapes.Cylinder(6), A.Rope, c + Vector3.up * (H - 2.1f), new Vector3(0.14f, 4.2f, 0.14f), null, true, SurfaceKind.Wood, 0.01f);
            }

            // ziplines along long straight open runs
            int zips = 0;
            for (int gz = 4; gz < map.H - 4 && zips < 3; gz += 7)
            {
                int run = 0, start = 0;
                for (int gx = 2; gx < map.W - 2; gx++)
                {
                    if (map.IsOpen(gx, gz) && map.IsOpen(gx, gz + 1)) { if (run == 0) start = gx; run++; }
                    else { if (run >= 15) { MakeZipline(props, start + 1, gz, start + run - 2, gz); zips++; run = 0; break; } run = 0; }
                }
            }

            // loot: the best in the game, far from the shaft
            var open2 = new List<(int, int)>();
            for (int gz = 0; gz < map.H; gz++) for (int gx = 0; gx < map.W; gx++)
                if (map.IsOpen(gx, gz) && Mathf.Abs(gx - 30) + Mathf.Abs(gz - 30) > 20) open2.Add((gx, gz));
            for (int i = 0; i < 45 && open2.Count > 0; i++)
            {
                var (gx, gz) = open2[rng.Next(open2.Count)];
                var kind = i < 25 ? LootKind.Gold : i < 33 ? LootKind.Relic : LootKind.Diamond;
                NewLoot(props, kind, _mines.Centre(gx, gz, 0.6f));
            }

            for (int i = 0; i < 3; i++)
            {
                if (!_mines.nav.RandomFar(_mines.Centre(30, 30), 50f, out var p)) p = _mines.Centre(10, 10);
                NewMonster(root, _mines.nav, p);
            }

            AddZone(root, "Mines Atmosphere", Zone.Mines, new Bounds(origin + new Vector3(90f, 3f, 90f), new Vector3(186f, 10f, 186f)),
                new Color(0.01f, 0.01f, 0.015f), 0.04f, new Color(0.05f, 0.05f, 0.07f), 0f, false, Sfx.CaveRumble(), 0.35f);
        }

        private static void MakeZipline(Transform parent, int ax, int az, int bx, int bz)
        {
            Vector3 a = _mines.Centre(ax, az, 4.8f), b = _mines.Centre(bx, bz, 4.2f);
            var go = new GameObject("Zipline");
            go.transform.SetParent(parent, false);
            Vector3 mid = (a + b) * 0.5f;
            var cable = Shape(go.transform, "Cable", Shapes.Box(), A.Metal, mid, new Vector3(0.05f, 0.05f, (b - a).magnitude), null, false);
            cable.transform.rotation = Quaternion.LookRotation((b - a).normalized);
            Box(go.transform, "Anchor", a, new Vector3(0.5f, 0.5f, 0.5f), A.Metal, 1f);
            Box(go.transform, "Anchor", b, new Vector3(0.5f, 0.5f, 0.5f), A.Metal, 1f);
            var handle = Box(go.transform, "Handle", a + Vector3.down * 0.7f, new Vector3(0.5f, 0.12f, 0.12f), A.CrystalAmber, 1f);
            var z = handle.AddComponent<Zipline>();
            z.from = a + Vector3.down * 0.7f; z.to = b + Vector3.down * 0.7f;
        }
    }
}
