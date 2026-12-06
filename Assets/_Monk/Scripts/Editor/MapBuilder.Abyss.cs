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
        private const float _hubY = 40f;
        private const float _abyssLedgeY = -20f;
        private static Vector3 _shaftB;           // where the second shaft starts (on the far ledge)
        private static Transform _abyssSpawn;

        /// <summary>
        /// The Flooded Abyss: a sunken hall of murky water. You arrive on a ledge from the shaft above and cross on
        /// metal platforms that tilt and sink if you linger, with an aquatic predator under the surface.
        /// </summary>
        private static void BuildAbyss()
        {
            var root = Group(_root, "Flooded Abyss");
            float ax = _vaultWorld.x, az = _vaultWorld.z;
            float x0 = ax - 10f, x1 = ax + 98f, z0 = az - 28f, z1 = az + 28f;
            const float top = -6f, bottom = -36f, water = -26f, ledge = _abyssLedgeY;
            float xb = x1 - 6f;
            _shaftB = new Vector3(xb, ledge, az);

            // shell: floor (with a hole for the shaft down to the mines), four walls, ceiling (with a hole for the shaft up)
            var shell = new List<(Vector3, Vector3, Quaternion)>();
            void B(float cx, float cy, float cz, float sx, float sy, float sz) => shell.Add((new Vector3(cx, cy, cz), new Vector3(sx, sy, sz), Quaternion.identity));
            float w = x1 - x0, d = z1 - z0;
            B((x0 + x1) * 0.5f, (top + bottom) * 0.5f, z0, w, top - bottom, 1f); B((x0 + x1) * 0.5f, (top + bottom) * 0.5f, z1, w, top - bottom, 1f);
            B(x0, (top + bottom) * 0.5f, (z0 + z1) * 0.5f, 1f, top - bottom, d); B(x1, (top + bottom) * 0.5f, (z0 + z1) * 0.5f, 1f, top - bottom, d);
            // ceiling around shaft A (a 4.6 m square at ax, az)
            Ring(B, (x0 + x1) * 0.5f, top + 0.5f, (z0 + z1) * 0.5f, w, d, 1f, ax, az, 4.6f);
            // floor around shaft B
            Ring(B, (x0 + x1) * 0.5f, bottom - 0.5f, (z0 + z1) * 0.5f, w, d, 1f, xb, az, 4.6f);
            Merged(root, "Hall Shell", shell, A.ConcreteDark, 4f, true, SurfaceKind.Concrete, 0.08f);

            // entry ledge and far ledge (with a hole for shaft B)
            var ledges = new List<(Vector3, Vector3, Quaternion)>();
            ledges.Add((new Vector3(x0 + 8f, ledge - 0.5f, (z0 + z1) * 0.5f), new Vector3(16f, 1f, d), Quaternion.identity));
            Ring(l => ledges.Add(l), (x1 - 8f), ledge - 0.5f, (z0 + z1) * 0.5f, 16f, d, 1f, xb, az, 4.6f);
            Merged(root, "Ledges", ledges, A.Rust, 3f, true, SurfaceKind.Metal, 0.08f);

            // shaft B: a square tube from the far ledge down to the mines, with rungs
            float sTop = ledge, sBottom = -49.8f, sMid = (sTop + sBottom) * 0.5f, sLen = sTop - sBottom;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                Box(root, "Shaft B Wall", new Vector3(xb + dx * 2.15f, sMid, az + dz * 2.15f), dx != 0 ? new Vector3(0.3f, sLen, 4.6f) : new Vector3(4.6f, sLen, 0.3f), A.Rock, 3f, true, SurfaceKind.Concrete, 0.1f);
            for (float y = sBottom + 1.5f; y < sTop - 0.4f; y += 1.6f)
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    Box(root, "Rung", new Vector3(xb + dx * 1.85f, y, az + dz * 1.85f), dx != 0 ? new Vector3(0.2f, 0.1f, 1.6f) : new Vector3(1.6f, 0.1f, 0.2f), A.Metal, 1f, true, SurfaceKind.Metal, 0.05f);
            AddZone(root, "Shaft B Atmosphere", Zone.Mines, new Bounds(new Vector3(xb, sMid - 4f, az), new Vector3(8f, sLen - 10f, 8f)),
                new Color(0.02f, 0.02f, 0.03f), 0.03f, new Color(0.06f, 0.06f, 0.08f), 0f, false, Sfx.CaveRumble(), 0.3f);

            // platforms across the hall
            int n = 8;
            var plat = Group(root, "Platforms");
            for (int i = 0; i < n; i++)
            {
                float px = x0 + 20f + i * 9.2f, pz = az + Mathf.Sin(i * 1.9f) * 9f;
                var p = Box(plat, "Sinking Platform", new Vector3(px, ledge - 0.25f, pz), new Vector3(4.2f, 0.5f, 4.2f), A.Rust, 2f, true, SurfaceKind.Metal, 0.12f);
                p.AddComponent<SinkingPlatform>();
                foreach (var (cx, cz) in new[] { (-1.9f, -1.9f), (1.9f, -1.9f), (-1.9f, 1.9f), (1.9f, 1.9f) })    // chains to the ceiling
                    Box(plat, "Chain", new Vector3(px + cx, (ledge + top) * 0.5f, pz + cz), new Vector3(0.06f, ledge - top, 0.06f), A.Metal, 1f, false);
                if (i % 3 == 1) NewLoot(plat, i == 4 ? LootKind.Relic : LootKind.Gold, new Vector3(px, ledge + 0.6f, pz));
            }
            // fixed beams to rest on halfway
            Box(plat, "Rest Beam", new Vector3((x0 + x1) * 0.5f, ledge - 0.3f, az + 22f), new Vector3(10f, 0.6f, 2.4f), A.Beam, 2f, true, SurfaceKind.Wood, 0.03f);
            NewLoot(plat, LootKind.Diamond, new Vector3((x0 + x1) * 0.5f, ledge + 0.6f, az + 22f));

            // the water, and what lives in it
            float wx0 = x0 + 17f, wx1 = x1 - 15f;
            var wb = new Bounds(new Vector3((wx0 + wx1) * 0.5f, (water + bottom) * 0.5f, (z0 + z1) * 0.5f), new Vector3(wx1 - wx0, water - bottom, d - 2f));
            Box(root, "Water", new Vector3((wx0 + wx1) * 0.5f, water, (z0 + z1) * 0.5f), new Vector3(wx1 - wx0, 0.1f, d - 2f), A.Water, 4f, false);
            var wv = root.gameObject.AddComponent<WaterVolume>();
            wv.area = wb;
            var pred = new GameObject("Aquatic Predator");
            pred.transform.SetParent(root, false);
            pred.transform.position = new Vector3((wx0 + wx1) * 0.5f, water - 5f, (z0 + z1) * 0.5f);
            pred.AddComponent<AquaticPredator>().water = wv;

            var sp = new GameObject("Abyss Spawn").transform;
            sp.SetParent(root, false);
            sp.position = new Vector3(x0 + 6f, ledge + 0.05f, az + 8f);
            _abyssSpawn = sp;

            AddZone(root, "Abyss Atmosphere", Zone.Abyss, new Bounds(new Vector3((x0 + x1) * 0.5f, (top + bottom) * 0.5f, (z0 + z1) * 0.5f), new Vector3(w, top - bottom, d)),
                new Color(0.03f, 0.06f, 0.07f), 0.022f, new Color(0.1f, 0.14f, 0.16f), 0f, false, Sfx.Drip(), 0.18f);
        }

        /// <summary>Boxes for a slab that has a square hole in it (four boxes around the hole).</summary>
        private static void Ring(System.Action<float, float, float, float, float, float> B, float cx, float cy, float cz, float w, float d, float t, float hx, float hz, float hole)
        {
            float x0 = cx - w * 0.5f, x1 = cx + w * 0.5f, z0 = cz - d * 0.5f, z1 = cz + d * 0.5f, h = hole * 0.5f;
            B((x0 + hx - h) * 0.5f, cy, cz, hx - h - x0, t, d);
            B((hx + h + x1) * 0.5f, cy, cz, x1 - hx - h, t, d);
            B(hx, cy, (z0 + hz - h) * 0.5f, hole, t, hz - h - z0);
            B(hx, cy, (hz + h + z1) * 0.5f, hole, t, z1 - hz - h);
        }

        private static void Ring(System.Action<(Vector3, Vector3, Quaternion)> add, float cx, float cy, float cz, float w, float d, float t, float hx, float hz, float hole)
        {
            Ring((a, b, c, e, f, g) => add((new Vector3(a, b, c), new Vector3(e, f, g), Quaternion.identity)), cx, cy, cz, w, d, t, hx, hz, hole);
        }
    }
}
