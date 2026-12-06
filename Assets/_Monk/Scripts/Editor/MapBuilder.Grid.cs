using Monk.Locomotion;
using System.Collections.Generic;
using Monk.Monsters;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public sealed class GridZone
    {
        public Transform root;
        public GridMap map;
        public Vector3 origin;
        public float cell, height;
        public int chunkCells = 8;
        public Transform[,] chunkRoot;
        public List<GameObject> chunks = new List<GameObject>();
        public List<Vector3> centres = new List<Vector3>();
        public NavGrid nav;
        public ChunkCuller culler;

        public Vector3 Centre(int x, int z, float y = 0f) => origin + new Vector3((x + 0.5f) * cell, y, (z + 0.5f) * cell);
        public Transform ChunkAt(int x, int z) => chunkRoot[Mathf.Clamp(x / chunkCells, 0, chunkRoot.GetLength(0) - 1), Mathf.Clamp(z / chunkCells, 0, chunkRoot.GetLength(1) - 1)];
    }

    public static partial class MapBuilder
    {
        /// <summary>
        /// Turns a GridMap into geometry: a floor and ceiling slab per open cell, walls where open meets solid, glass panes
        /// where a window cell meets open floor, and low metal ducts for vent cells. Everything is merged per chunk.
        /// </summary>
        private static GridZone BuildGridZone(Transform parent, string name, GridMap map, Vector3 origin, float cell, float H, Material floorMat, Material wallMat, Material ceilMat,
            ISet<(int, int)> noFloor = null, ISet<(int, int)> noCeil = null, float tile = 3f)
        {
            var z = new GridZone { root = Group(parent, name), map = map, origin = origin, cell = cell, height = H };
            int cx = Mathf.CeilToInt(map.W / (float)z.chunkCells), cz = Mathf.CeilToInt(map.H / (float)z.chunkCells);
            z.chunkRoot = new Transform[cx, cz];
            var floors = new List<(Vector3, Vector3, Quaternion)>[cx, cz];
            var ceils = new List<(Vector3, Vector3, Quaternion)>[cx, cz];
            var walls = new List<(Vector3, Vector3, Quaternion)>[cx, cz];
            var ducts = new List<(Vector3, Vector3, Quaternion)>[cx, cz];
            for (int j = 0; j < cz; j++)
                for (int i = 0; i < cx; i++)
                {
                    floors[i, j] = new List<(Vector3, Vector3, Quaternion)>(); ceils[i, j] = new List<(Vector3, Vector3, Quaternion)>();
                    walls[i, j] = new List<(Vector3, Vector3, Quaternion)>(); ducts[i, j] = new List<(Vector3, Vector3, Quaternion)>();
                    var t = Group(z.root, $"Chunk {i},{j}");
                    z.chunkRoot[i, j] = t;
                    z.chunks.Add(t.gameObject);
                    z.centres.Add(origin + new Vector3((i + 0.5f) * z.chunkCells * cell, 0f, (j + 0.5f) * z.chunkCells * cell));
                }

            const float T = 0.3f;
            int[] dxs = { 1, -1, 0, 0 }, dzs = { 0, 0, 1, -1 };
            for (int gz = 0; gz < map.H; gz++)
                for (int gx = 0; gx < map.W; gx++)
                {
                    var c = map.Get(gx, gz);
                    if (c == Cell.Solid) continue;
                    int ci = gx / z.chunkCells, cj = gz / z.chunkCells;
                    bool vent = c == Cell.Vent;
                    float hc = vent ? 1.7f : H;
                    Vector3 cc = z.Centre(gx, gz, 0f);
                    var floorList = vent ? ducts[ci, cj] : floors[ci, cj];
                    var wallList = vent ? ducts[ci, cj] : walls[ci, cj];
                    if (noFloor == null || !noFloor.Contains((gx, gz))) floorList.Add((cc + Vector3.down * 0.2f, new Vector3(cell, 0.4f, cell), Quaternion.identity));
                    if (noCeil == null || !noCeil.Contains((gx, gz))) (vent ? ducts[ci, cj] : ceils[ci, cj]).Add((cc + Vector3.up * (hc + 0.2f), new Vector3(cell, 0.4f, cell), Quaternion.identity));

                    for (int d = 0; d < 4; d++)
                    {
                        int nx = gx + dxs[d], nz = gz + dzs[d];
                        var n = map.Get(nx, nz);
                        Vector3 edge = cc + new Vector3(dxs[d] * cell * 0.5f, 0f, dzs[d] * cell * 0.5f);
                        bool alongZ = dxs[d] != 0;      // this edge is a wall running along Z
                        Vector3 Size(float y) => alongZ ? new Vector3(T, y, cell + T) : new Vector3(cell + T, y, T);
                        if (n == Cell.Solid) { wallList.Add((edge + Vector3.up * (hc * 0.5f), Size(hc), Quaternion.identity)); continue; }
                        float hn = n == Cell.Vent ? 1.7f : H;
                        if (hc > hn + 0.01f) wallList.Add((edge + Vector3.up * ((hc + hn) * 0.5f), Size(hc - hn), Quaternion.identity));    // header over a low duct
                        if (n == Cell.Window && c == Cell.Open)
                        {
                            // a glass window: a sill below, a lintel above, and a pane to smash
                            wallList.Add((edge + Vector3.up * 0.45f, Size(0.9f), Quaternion.identity));
                            wallList.Add((edge + Vector3.up * ((2.6f + hc) * 0.5f), Size(hc - 2.6f), Quaternion.identity));
                            var pane = Box(z.chunkRoot[ci, cj], "Window Glass", edge + Vector3.up * 1.75f, alongZ ? new Vector3(0.06f, 1.7f, cell - 0.1f) : new Vector3(cell - 0.1f, 1.7f, 0.06f), A.Glass, 1f, true, SurfaceKind.Glass, 0.1f);
                            pane.AddComponent<GlassPane>();
                        }
                    }
                }

            for (int j = 0; j < cz; j++)
                for (int i = 0; i < cx; i++)
                {
                    var p = z.chunkRoot[i, j];
                    Merged(p, "Floor", floors[i, j], floorMat, tile, true, SurfaceKind.Concrete, 0.02f);
                    Merged(p, "Walls", walls[i, j], wallMat, tile, true, SurfaceKind.Concrete, 0.05f);
                    Merged(p, "Ceiling", ceils[i, j], ceilMat, tile, true, SurfaceKind.Concrete, 0.05f);
                    Merged(p, "Ducts", ducts[i, j], A.Rust, 2f, true, SurfaceKind.Metal, 0.08f);
                }

            z.nav = z.root.gameObject.AddComponent<NavGrid>();
            z.nav.blocked = map.NavBlocked();
            z.nav.width = map.W; z.nav.height = map.H;
            z.nav.cellSize = cell; z.nav.origin = origin;
            z.culler = z.root.gameObject.AddComponent<ChunkCuller>();
            z.culler.blocks = z.chunks.ToArray();
            z.culler.centers = z.centres.ToArray();
            z.culler.blockSize = z.chunkCells * cell;
            return z;
        }
    }
}
