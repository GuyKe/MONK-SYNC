using System.Collections.Generic;
using Monk.Locomotion;
using Monk.Gameplay;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    /// <summary>Level 37, the Poolrooms: a vast marble-and-tile hall of pools, built far from the village and split into chunks.</summary>
    public static partial class MapBuilder
    {
        private static readonly Vector3 PoolOrigin = new Vector3(4000f, 0f, 0f);
        private static Transform _poolSpawn, _poolMonsterGroup;
        private static Level0Nav _poolNav;
        private static Bounds _poolBounds;

        private sealed class PoolLists
        {
            public readonly List<(Vector3, Vector3, Quaternion)> walls = new List<(Vector3, Vector3, Quaternion)>();
            public readonly List<(Vector3, Vector3, Quaternion)> floors = new List<(Vector3, Vector3, Quaternion)>();
            public readonly List<(Vector3, Vector3, Quaternion)> ceilings = new List<(Vector3, Vector3, Quaternion)>();
            public readonly List<(Vector3, Vector3, Quaternion)> panels = new List<(Vector3, Vector3, Quaternion)>();
            public readonly List<(Vector3, Vector3, Quaternion)> water = new List<(Vector3, Vector3, Quaternion)>();
        }

        private static void PBox(List<(Vector3, Vector3, Quaternion)> l, float cx, float cy, float cz, float sx, float sy, float sz)
        {
            if (sx < 0.01f || sy < 0.01f || sz < 0.01f) return;
            l.Add((PoolOrigin + new Vector3(cx, cy, cz), new Vector3(sx, sy, sz), Quaternion.identity));
        }

        /// <summary>One wall along an edge of a hall, with a doorway or a wide arch (or solid at the edge of the world).</summary>
        private static void PWall(List<(Vector3, Vector3, Quaternion)> l, bool alongZ, float fixedC, float from, float to, float openC, float openW, bool solid)
        {
            const float T = 0.8f, H = PoolLayout.Height, door = 4.8f;
            void Seg(float a, float b, float y0, float y1)
            {
                float len = b - a, h = y1 - y0;
                if (len < 0.05f || h < 0.05f) return;
                float mid = (a + b) * 0.5f, ym = (y0 + y1) * 0.5f;
                if (alongZ) PBox(l, fixedC, ym, mid, T, h, len); else PBox(l, mid, ym, fixedC, len, h, T);
            }
            if (solid) { Seg(from, to, 0f, H); return; }
            float o0 = openC - openW * 0.5f, o1 = openC + openW * 0.5f;
            Seg(from, o0, 0f, H);
            Seg(o1, to, 0f, H);
            Seg(o0, o1, door, H);
        }

        private static GameObject PMesh(string name, Transform parent, List<(Vector3, Vector3, Quaternion)> boxes, Material mat, float tile,
            bool collider, SurfaceKind kind, float slip)
        {
            if (boxes.Count == 0) return null;
            var mesh = MeshKit.Merge(boxes, tile);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (collider)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                var sp = go.AddComponent<SurfaceProperties>();
                sp.kind = kind;
                sp.slipPercentage = slip;
            }
            return go;
        }

        private static void BuildPoolrooms()
        {
            PoolLayout.Generate(Seed);
            const int N = PoolLayout.N;
            const float C = PoolLayout.Cell, H = PoolLayout.Height, Rim = PoolLayout.Rim;
            var root = new GameObject("Level 37 - Poolrooms").transform;
            root.SetParent(_root, false);

            int chunks = N / PoolLayout.ChunkCells;
            var lists = new PoolLists[chunks, chunks];
            var chunkRoots = new Transform[chunks, chunks];
            var blocks = new List<GameObject>();
            var centres = new List<Vector3>();
            float chunkSize = PoolLayout.ChunkCells * C;
            for (int kz = 0; kz < chunks; kz++)
                for (int kx = 0; kx < chunks; kx++)
                {
                    lists[kx, kz] = new PoolLists();
                    var t = new GameObject($"Pool Chunk {kx},{kz}").transform;
                    t.SetParent(root, false);
                    chunkRoots[kx, kz] = t;
                    blocks.Add(t.gameObject);
                    centres.Add(PoolOrigin + new Vector3((kx + 0.5f) * chunkSize, 0f, (kz + 0.5f) * chunkSize));
                }

            var plastic = M.Plastic;
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    int kx = x / PoolLayout.ChunkCells, kz = z / PoolLayout.ChunkCells;
                    var L = lists[kx, kz];
                    var room = PoolLayout.Rooms[x, z];
                    var (cx, cz) = PoolLayout.CellCentre(x, z);
                    float x0 = x * C, z0 = z * C;

                    // Walls: this hall owns its east and north edge; the world's west and south edge belong to the first row/column.
                    PWall(L.walls, true, x0 + C, z0, z0 + C, z0 + C * 0.5f + PoolLayout.EastC[x, z], PoolLayout.EastW[x, z], x == N - 1);
                    PWall(L.walls, false, z0 + C, x0, x0 + C, x0 + C * 0.5f + PoolLayout.NorthC[x, z], PoolLayout.NorthW[x, z], z == N - 1);
                    if (x == 0) PWall(L.walls, true, x0, z0, z0 + C, 0f, 0f, true);
                    if (z == 0) PWall(L.walls, false, z0, x0, x0 + C, 0f, 0f, true);

                    // Ceiling with a skylight.
                    PBox(L.ceilings, cx, H + 0.25f, cz, C, 0.5f, C);
                    if (room == PoolRoom.Dry)
                    {
                        PBox(L.panels, cx - 6f, H - 0.04f, cz - 6f, 4f, 0.08f, 4f);
                        PBox(L.panels, cx + 6f, H - 0.04f, cz + 6f, 4f, 0.08f, 4f);
                    }
                    else PBox(L.panels, cx, H - 0.04f, cz, 11f, 0.08f, 11f);

                    if (room == PoolRoom.Dry)
                    {
                        PBox(L.floors, cx, -0.3f, cz, C, 0.6f, C);
                        foreach (float sx in new[] { -8f, 8f })
                            foreach (float sz in new[] { -8f, 8f })
                                PBox(L.walls, cx + sx, H * 0.5f, cz + sz, 1.1f, H, 1.1f);
                        PBox(L.walls, cx, 0.25f, cz + 9.2f, 18f, 0.5f, 0.6f);     // a long marble bench
                    }
                    else
                    {
                        float d = PoolLayout.DepthOf(room);
                        float hole = C - 2f * Rim;
                        float edge = C * 0.5f - Rim * 0.5f;
                        PBox(L.floors, cx, -d * 0.5f, cz + edge, C, d, Rim);
                        PBox(L.floors, cx, -d * 0.5f, cz - edge, C, d, Rim);
                        PBox(L.floors, cx + edge, -d * 0.5f, cz, Rim, d, hole);
                        PBox(L.floors, cx - edge, -d * 0.5f, cz, Rim, d, hole);
                        PBox(L.floors, cx, -d - 0.2f, cz, hole + 0.4f, 0.4f, hole + 0.4f);
                        PBox(L.water, cx, PoolLayout.WaterLevel(room), cz, hole, 0.06f, hole);
                        if (room == PoolRoom.Pool)
                        {
                            foreach (float sx in new[] { -1f, 1f })
                                foreach (float sz in new[] { -1f, 1f })
                                    PBox(L.walls, cx + sx * edge, H * 0.5f, cz + sz * edge, 1.1f, H, 1.1f);
                        }
                        else
                        {
                            foreach (float sx in new[] { -5f, 5f })
                                foreach (float sz in new[] { -5f, 5f })
                                    PBox(L.walls, cx + sx, (H - d) * 0.5f, cz + sz, 1.1f, H + d, 1.1f);
                        }
                    }
                }

            // Merge each chunk's boxes into a handful of meshes.
            for (int kz = 0; kz < chunks; kz++)
                for (int kx = 0; kx < chunks; kx++)
                {
                    var L = lists[kx, kz];
                    var parent = chunkRoots[kx, kz];
                    PMesh("Marble", parent, L.walls, M.PoolMarble, 4f, true, SurfaceKind.Concrete, 0.05f);
                    PMesh("Tiles", parent, L.floors, M.PoolFloor, 3f, true, SurfaceKind.Concrete, 0.22f);
                    PMesh("Ceiling", parent, L.ceilings, M.PoolMarble, 4f, true, SurfaceKind.Concrete, 0.05f);
                    PMesh("Skylights", parent, L.panels, M.SkyPanel, 4f, false, SurfaceKind.Concrete, 0f);
                    var w = PMesh("Water", parent, L.water, M.PoolWater, 4f, false, SurfaceKind.Water, 0.4f);
                    if (w != null) w.GetComponent<MeshRenderer>().sharedMaterial = M.PoolWater;
                }

            // Survival items on the benches and pool edges.
            foreach (var it in PoolLayout.Items)
            {
                int kx = Mathf.Clamp((int)(it.x / chunkSize), 0, chunks - 1), kz = Mathf.Clamp((int)(it.z / chunkSize), 0, chunks - 1);
                var parent = chunkRoots[kx, kz];
                Vector3 pos = PoolOrigin + new Vector3(it.x, it.y, it.z);
                GameObject go;
                var c = default(Consumable);
                switch (it.kind)
                {
                    case 0:
                        go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        go.transform.localScale = new Vector3(0.09f, 0.14f, 0.09f);
                        go.GetComponent<MeshRenderer>().sharedMaterial = M.JugWater;
                        go.name = "Almond Water";
                        break;
                    case 1:
                        go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        go.transform.localScale = Vector3.one * 0.11f;
                        go.GetComponent<MeshRenderer>().sharedMaterial = Tinted(M.Plastic, new Color(0.8f, 0.1f, 0.08f));
                        go.name = "Apple";
                        break;
                    case 2:
                        go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        go.transform.localScale = new Vector3(0.32f, 0.12f, 0.14f);
                        go.GetComponent<MeshRenderer>().sharedMaterial = Tinted(M.Plastic, new Color(0.82f, 0.62f, 0.3f));
                        go.name = "Bread";
                        break;
                    default:
                        go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        go.transform.localScale = new Vector3(0.09f, 0.055f, 0.09f);
                        go.GetComponent<MeshRenderer>().sharedMaterial = Tinted(M.Metal, new Color(0.75f, 0.2f, 0.15f));
                        go.name = "Tinned Food";
                        break;
                }
                go.transform.SetParent(parent, false);
                go.transform.position = pos;
                NoShadows(go);
                c = go.AddComponent<Consumable>();
                c.kind = it.kind == 0 ? Consumable.Kind.Water : Consumable.Kind.Food;
                c.amount = it.kind == 0 ? 0.3f : it.kind == 1 ? 0.15f : it.kind == 2 ? 0.25f : 0.2f;
                c.respawnSeconds = 300f;
            }

            // Sun loungers you can sleep on.
            foreach (var lg in PoolLayout.Loungers)
            {
                int kx = Mathf.Clamp((int)(lg.x / chunkSize), 0, chunks - 1), kz = Mathf.Clamp((int)(lg.z / chunkSize), 0, chunks - 1);
                var parent = chunkRoots[kx, kz];
                var q = Quaternion.Euler(0f, lg.yaw, 0f);
                Vector3 c0 = PoolOrigin + new Vector3(lg.x, 0f, lg.z);
                var frame = Part("Lounger", parent, c0 + q * new Vector3(0f, 0.2f, 0f), new Vector3(0.8f, 0.4f, 2f), M.Trim, 1f);
                frame.transform.rotation = q;
                var mat = Part("Lounger Bed", parent, c0 + q * new Vector3(0f, 0.46f, 0f), new Vector3(0.74f, 0.12f, 1.9f), Tinted(M.Fabric, new Color(0.3f, 0.75f, 0.85f)), 0.5f);
                mat.transform.rotation = q;
                mat.AddComponent<Bed>().sleepHours = 6f;
            }

            // Visibility: only the halls near you are switched on.
            var cull = new GameObject("Pool Culling");
            cull.transform.SetParent(root, false);
            var cv = cull.AddComponent<ChunkVisibility>();
            cv.radius = 120f;
            cv.hysteresis = 20f;
            cv.blockSize = chunkSize;
            cv.blocks = blocks.ToArray();
            cv.centers = centres.ToArray();
            _poolCull = cv;

            var (sx0, sz0) = PoolLayout.CellCentre(PoolLayout.SpawnX, PoolLayout.SpawnZ);
            var spawn = new GameObject("Poolrooms Arrival");
            spawn.transform.SetParent(root, false);
            spawn.transform.position = PoolOrigin + new Vector3(sx0, 0.1f, sz0);
            _poolSpawn = spawn.transform;
            _poolBounds = new Bounds(PoolOrigin + new Vector3(PoolLayout.Size * 0.5f, 0f, PoolLayout.Size * 0.5f), new Vector3(PoolLayout.Size + 8f, 90f, PoolLayout.Size + 8f));

            // Ammunition boxes for survival.
            var ammoMat = Tinted(M.Plastic, new Color(0.3f, 0.36f, 0.2f));
            var stripe = Tinted(M.Plastic, new Color(0.95f, 0.8f, 0.2f));
            foreach (var (ax, az) in PoolLayout.AmmoSpots)
            {
                int kx = Mathf.Clamp((int)(ax / chunkSize), 0, chunks - 1), kz = Mathf.Clamp((int)(az / chunkSize), 0, chunks - 1);
                var box = Part("Ammo Box", chunkRoots[kx, kz], PoolOrigin + new Vector3(ax, 0.17f, az), new Vector3(0.45f, 0.3f, 0.28f), ammoMat, 1f, false);
                Part("Stripe", box.transform, PoolOrigin + new Vector3(ax, 0.32f, az), new Vector3(0.46f, 0.02f, 0.1f), stripe, 1f, false);
                box.AddComponent<AmmoPickup>();
            }

            // The monsters' map of where they can walk (2 m cells) and the monsters themselves.
            _poolNav = root.gameObject.AddComponent<Level0Nav>();
            int cells = Mathf.RoundToInt(PoolLayout.Size / 2f);
            _poolNav.size = cells;
            _poolNav.cellSize = 2f;
            _poolNav.origin = PoolOrigin;
            _poolNav.blocked = new byte[cells * cells];
            for (int z = 0; z < cells; z++)
                for (int x = 0; x < cells; x++)
                    _poolNav.blocked[z * cells + x] = PoolLayout.Walkable(x * 2f + 1f, z * 2f + 1f) ? (byte)0 : (byte)1;
            _poolMonsterGroup = new GameObject("Pool Monsters").transform;
            _poolMonsterGroup.SetParent(root, false);
            foreach (var m in PoolLayout.Monsters)
            {
                var go = new GameObject(m.kind == 0 ? "Bacteria" : "Crawler");
                go.transform.SetParent(_poolMonsterGroup, false);
                go.transform.position = PoolOrigin + new Vector3(m.x, 0f, m.z);
                var mon = go.AddComponent<Bacteria>();
                mon.kind = m.kind == 0 ? Bacteria.Kind.Bacteria : Bacteria.Kind.Crawler;
                mon.template = M.Suit;
            }

            // The Bobs.
            Color[] suits = { new Color(0.86f, 0.66f, 0.14f), new Color(0.55f, 0.2f, 0.78f), new Color(0.2f, 0.42f, 0.95f) };
            foreach (var b in PoolLayout.Bobs)
            {
                var go = new GameObject("Bob: " + b.name);
                go.transform.SetParent(root, false);
                go.transform.position = PoolOrigin + new Vector3(b.x, 0.02f, b.z);
                var npc = go.AddComponent<BobNpc>();
                npc.displayName = b.name;
                npc.suitColour = suits[b.colour];
                npc.tagColour = Color.Lerp(Color.white, suits[b.colour], 0.5f);
                npc.template = M.Suit;
            }
        }

        private static ChunkVisibility _poolCull;

        private static void FinishPool(Monk.Locomotion.ArmLocomotion loco)
        {
            _poolCull.target = loco.head;
            var health = loco.GetComponent<Monk.Gameplay.PlayerHealth>();
            foreach (var b in _poolMonsterGroup.GetComponentsInChildren<Monk.Gameplay.Bacteria>(true)) b.player = health;
        }
    }
}
