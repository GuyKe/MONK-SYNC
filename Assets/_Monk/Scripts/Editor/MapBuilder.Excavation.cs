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
        private const float ExcFloorY = -80f;
        private static GridZone _exc;
        private static Transform _excSpawn;

        /// <summary>
        /// Zone 5: the Deep Excavation Shafts, behind the bulkhead. Pitch-black rough rock tunnels held up by rotting timber and
        /// scaffolding, lit only by glowing crystals and whatever lamp you carry. Ropes and ziplines give quick ways up. The vault
        /// at the far end holds the rarest loot, and the most monsters.
        /// </summary>
        private static void BuildExcavation()
        {
            var root = Group(_root, "Zone 5 - Deep Excavation");
            var map = GridMap.Caves(Seed, 60, 60, 30, 30);
            const float cell = 3f, H = 6f;
            Vector3 origin = new Vector3(_shaftTop.x - 31f * cell, ExcFloorY, _shaftTop.z - 31f * cell);
            var noCeil = new HashSet<(int, int)> { (30, 30), (31, 30), (30, 31), (31, 31) };
            _exc = BuildGridZone(root, "Rock Tunnels", map, origin, cell, H, A.Rock, A.Rock, A.Rock, null, noCeil, 3f);
            var props = Group(root, "Props");
            var rng = new System.Random(Seed + 5);

            _excSpawn = new GameObject("Excavation Spawn").transform;
            _excSpawn.SetParent(root, false);
            _excSpawn.position = _exc.Centre(27, 27, 0.05f);

            // bioluminescent crystals embedded in the walls, merged per chunk and colour
            var cone = Shapes.Cone(5);
            var colours = new[] { A.CrystalCyan, A.CrystalMagenta, A.CrystalAmber };
            var perChunk = new Dictionary<(int, int, int), List<(Mesh, Matrix4x4)>>();
            var lightCandidates = new List<Vector3>();
            int[] dxs = { 1, -1, 0, 0 }, dzs = { 0, 0, 1, -1 };
            for (int i = 0; i < 220; i++)
            {
                int gx = rng.Next(map.W), gz = rng.Next(map.H);
                if (!map.IsOpen(gx, gz)) continue;
                int d = rng.Next(4);
                if (map.IsGeometryOpen(gx + dxs[d], gz + dzs[d])) continue;
                Vector3 wall = _exc.Centre(gx, gz) + new Vector3(dxs[d], 0f, dzs[d]) * (cell * 0.5f - 0.15f);
                int col = rng.Next(3);
                var key = (gx / _exc.chunkCells, gz / _exc.chunkCells, col);
                if (!perChunk.ContainsKey(key)) perChunk[key] = new List<(Mesh, Matrix4x4)>();
                int n = 3 + rng.Next(3);
                for (int k = 0; k < n; k++)
                {
                    Vector3 dir = (new Vector3(-dxs[d], 0f, -dzs[d]) * 0.6f + Vector3.up * (0.4f + (float)rng.NextDouble() * 0.6f) + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.5f).normalized;
                    Vector3 pos = wall + Vector3.up * (0.2f + (float)rng.NextDouble() * 3.5f) + new Vector3(dzs[d] != 0 ? ((float)rng.NextDouble() - 0.5f) * 2f : 0f, 0f, dxs[d] != 0 ? ((float)rng.NextDouble() - 0.5f) * 2f : 0f);
                    float h = 0.8f + (float)rng.NextDouble() * 1.4f;
                    perChunk[key].Add((cone, Matrix4x4.TRS(pos + dir * h * 0.5f, Quaternion.FromToRotation(Vector3.up, dir), new Vector3(0.35f, h, 0.35f))));
                }
                if (i % 16 == 0) lightCandidates.Add(wall + new Vector3(-dxs[d], 0f, -dzs[d]) * 1.2f + Vector3.up * 1.6f);
            }
            foreach (var kv in perChunk) MergeMeshes(_exc.chunkRoot[kv.Key.Item1, kv.Key.Item2], "Crystals", kv.Value, colours[kv.Key.Item3]);
            for (int i = 0; i < Mathf.Min(7, lightCandidates.Count); i++)
            {
                var pos = lightCandidates[i];
                var lg = new GameObject("Crystal Light");
                int cgx = Mathf.Clamp(Mathf.FloorToInt((pos.x - origin.x) / cell), 0, map.W - 1), cgz = Mathf.Clamp(Mathf.FloorToInt((pos.z - origin.z) / cell), 0, map.H - 1);
                lg.transform.SetParent(_exc.ChunkAt(cgx, cgz), false);
                lg.transform.position = pos;
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.range = 10f; l.intensity = 1.4f; l.shadows = LightShadows.None;
                l.color = i % 3 == 0 ? new Color(0.3f, 0.9f, 1f) : i % 3 == 1 ? new Color(1f, 0.35f, 0.85f) : new Color(1f, 0.65f, 0.25f);
            }

            // rotting timber supports and wooden scaffolds
            for (int gz = 2; gz < map.H - 2; gz += 5)
                for (int gx = 2; gx < map.W - 3; gx++)
                {
                    if (!(map.IsOpen(gx, gz) && map.IsOpen(gx + 1, gz) && !map.IsGeometryOpen(gx - 1, gz) && !map.IsGeometryOpen(gx + 2, gz))) continue;
                    Vector3 a = _exc.Centre(gx, gz, 0f) - new Vector3(cell * 0.5f - 0.25f, 0f, 0f), b = _exc.Centre(gx + 1, gz, 0f) + new Vector3(cell * 0.5f - 0.25f, 0f, 0f);
                    Box(props, "Rotting Post", a + Vector3.up * 2.7f, new Vector3(0.4f, 5.4f, 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    Box(props, "Rotting Post", b + Vector3.up * 2.7f, new Vector3(0.4f, 5.4f, 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    Box(props, "Rotting Beam", (a + b) * 0.5f + Vector3.up * 5.3f, new Vector3((b - a).x + 0.4f, 0.4f, 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    break;
                }
            for (int gx = 2; gx < map.W - 2; gx += 6)
                for (int gz = 2; gz < map.H - 3; gz++)
                {
                    if (!(map.IsOpen(gx, gz) && map.IsOpen(gx, gz + 1) && !map.IsGeometryOpen(gx, gz - 1) && !map.IsGeometryOpen(gx, gz + 2))) continue;
                    Vector3 a = _exc.Centre(gx, gz, 0f) - new Vector3(0f, 0f, cell * 0.5f - 0.25f), b = _exc.Centre(gx, gz + 1, 0f) + new Vector3(0f, 0f, cell * 0.5f - 0.25f);
                    Box(props, "Rotting Post", a + Vector3.up * 2.7f, new Vector3(0.4f, 5.4f, 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    Box(props, "Rotting Post", b + Vector3.up * 2.7f, new Vector3(0.4f, 5.4f, 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    Box(props, "Rotting Beam", (a + b) * 0.5f + Vector3.up * 5.3f, new Vector3(0.4f, 0.4f, (b - a).z + 0.4f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                    break;
                }
            for (int i = 0; i < 12; i++)      // scaffolds in the open caverns
            {
                int gx = 4 + rng.Next(map.W - 8), gz = 4 + rng.Next(map.H - 8);
                int open = 0;
                for (int oz = -2; oz <= 2; oz++) for (int ox = -2; ox <= 2; ox++) if (map.IsOpen(gx + ox, gz + oz)) open++;
                if (open < 23 || (Mathf.Abs(gx - 30) < 6 && Mathf.Abs(gz - 30) < 6)) continue;
                var c = _exc.Centre(gx, gz);
                Box(props, "Scaffold Deck", c + Vector3.up * 2.6f, new Vector3(4.5f, 0.2f, 4.5f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.03f);
                foreach (var (sx, sz) in new[] { (-2f, -2f), (2f, -2f), (-2f, 2f), (2f, 2f) })
                    Box(props, "Scaffold Pole", c + new Vector3(sx, 1.3f, sz), new Vector3(0.18f, 2.6f, 0.18f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.02f);
                for (int r = 0; r < 4; r++) Box(props, "Scaffold Rung", c + new Vector3(-2.3f, 0.5f + r * 0.6f, 0f), new Vector3(0.1f, 0.1f, 1.2f), A.Beam, 1f, true, SurfaceKind.Wood, 0.02f);
                Node(props, c + Vector3.up * 3f, LootTier.Rare);
            }

            // ropes hanging in the caverns, and steel ziplines along the long straight runs
            for (int i = 0; i < 40; i++)
            {
                int gx = 3 + rng.Next(map.W - 6), gz = 3 + rng.Next(map.H - 6);
                int open = 0;
                for (int oz = -2; oz <= 2; oz++) for (int ox = -2; ox <= 2; ox++) if (map.IsOpen(gx + ox, gz + oz)) open++;
                if (open < 22 || (Mathf.Abs(gx - 30) < 3 && Mathf.Abs(gz - 30) < 3)) continue;
                Shape(props, "Rope", Shapes.Cylinder(6), A.Rope, _exc.Centre(gx, gz) + Vector3.up * (H - 2.1f), new Vector3(0.14f, 4.2f, 0.14f), null, true, SurfaceKind.Wood, 0.01f);
            }
            int zips = 0;
            for (int gz = 4; gz < map.H - 4 && zips < 4; gz += 6)
            {
                int run = 0, start = 0;
                for (int gx = 2; gx < map.W - 2; gx++)
                {
                    if (map.IsOpen(gx, gz) && map.IsOpen(gx, gz + 1)) { if (run == 0) start = gx; run++; }
                    else { if (run >= 15) { MakeZipline(props, start + 1, gz, start + run - 2, gz); zips++; run = 0; break; } run = 0; }
                }
            }

            // the vault: the farthest cavern from the shaft, with the rarest loot and the most monsters
            (int x, int z) vault = (30, 30); int best = -1;
            for (int gz = 0; gz < map.H; gz++) for (int gx = 0; gx < map.W; gx++)
                if (map.IsOpen(gx, gz) && Mathf.Abs(gx - 30) + Mathf.Abs(gz - 30) > best) { best = Mathf.Abs(gx - 30) + Mathf.Abs(gz - 30); vault = (gx, gz); }
            Vector3 vc = _exc.Centre(vault.x, vault.z);
            Box(props, "Vault Plinth", vc + Vector3.up * 0.4f, new Vector3(2.2f, 0.8f, 2.2f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            Box(props, "Vault Glow", vc + Vector3.up * 0.85f, new Vector3(1.6f, 0.06f, 1.6f), A.Gold, 1f, false);
            Node(props, vc + Vector3.up * 1.2f, LootTier.Rare);
            for (int i = 0; i < 10; i++)
            {
                float ang = i / 10f * 6.28318f;
                Node(props, vc + new Vector3(Mathf.Cos(ang) * 4f, 0.6f, Mathf.Sin(ang) * 4f), LootTier.Rare);
            }
            Text(props, "VAULT", vc + new Vector3(0f, 3.2f, 0f), 0.35f, new Color(1f, 0.8f, 0.2f), Quaternion.LookRotation(Vector3.right));
            Text(props, "VAULT", vc + new Vector3(0f, 3.2f, 0f), 0.35f, new Color(1f, 0.8f, 0.2f), Quaternion.LookRotation(Vector3.left));

            // loot nodes through the tunnels, and the most patrols in the game
            var open2 = new List<(int, int)>();
            for (int gz = 0; gz < map.H; gz++) for (int gx = 0; gx < map.W; gx++)
                if (map.IsOpen(gx, gz) && Mathf.Abs(gx - 30) + Mathf.Abs(gz - 30) > 12) open2.Add((gx, gz));
            for (int i = 0; i < 70 && open2.Count > 0; i++)
            {
                var (gx, gz) = open2[rng.Next(open2.Count)];
                Node(props, _exc.Centre(gx, gz, 0.6f), i < 45 ? LootTier.Rare : LootTier.Mid);
            }
            var wps = new List<Vector3>();
            for (int i = 0; i < 8; i++) { var (gx, gz) = open2[rng.Next(open2.Count)]; wps.Add(_exc.Centre(gx, gz)); }
            wps.Add(vc);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p;
                if (i < 3) p = vc + new Vector3(rng.Next(-4, 5), 0f, rng.Next(-4, 5));
                else if (!_exc.nav.RandomFar(_exc.Centre(30, 30), 40f, out p)) p = vc;
                NewMonster(root, _exc.nav, p, wps.ToArray());
            }

            DetailExcavation(root);
            Sign(props, "SECTOR 5\nDEEP EXCAVATION", _exc.Centre(31, 26, 3.4f), Vector3.back, 0.3f, true);
            AddZone(root, "Excavation Atmosphere", Zone.Excavation, new Bounds(origin + new Vector3(90f, 3f, 90f), new Vector3(186f, 10f, 186f)),
                new Color(0.008f, 0.008f, 0.012f), 0.05f, new Color(0.035f, 0.035f, 0.05f), 0f, false, Sfx.CaveRumble(), 0.35f);
        }

        private static void MakeZipline(Transform parent, int ax, int az, int bx, int bz)
        {
            Vector3 a = _exc.Centre(ax, az, 4.8f), b = _exc.Centre(bx, bz, 4.2f);
            var go = new GameObject("Zipline");
            go.transform.SetParent(parent, false);
            Vector3 mid = (a + b) * 0.5f;
            var cable = Shape(go.transform, "Cable", Shapes.Box(), A.Steel, mid, new Vector3(0.05f, 0.05f, (b - a).magnitude), null, false);
            cable.transform.rotation = Quaternion.LookRotation((b - a).normalized);
            Box(go.transform, "Anchor", a, new Vector3(0.5f, 0.5f, 0.5f), A.Steel, 1f);
            Box(go.transform, "Anchor", b, new Vector3(0.5f, 0.5f, 0.5f), A.Steel, 1f);
            var handle = Box(go.transform, "Handle", a + Vector3.down * 0.7f, new Vector3(0.5f, 0.12f, 0.12f), A.CrystalAmber, 1f);
            var z = handle.AddComponent<Zipline>();
            z.from = a + Vector3.down * 0.7f; z.to = b + Vector3.down * 0.7f;
        }
    }
}
