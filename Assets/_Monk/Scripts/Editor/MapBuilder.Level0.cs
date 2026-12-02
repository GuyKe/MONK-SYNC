using System.Collections.Generic;
using Monk.Gameplay;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    /// <summary>Level 0: the first place you wake up. A vast, humming, yellow-wallpapered maze of damp carpet and fluorescent tubes.</summary>
    public static partial class MapBuilder
    {
        private static readonly Vector3 Level0Origin = new Vector3(-4000f, 0f, 0f);
        private static Vector3 _l0Start;
        private static Bounds _l0Bounds;
        private static ChunkVisibility _l0Cull;
        private static Transform _bacteriaGroup, _l0Root;
        private static Level0Nav _l0Nav;
        private static TopologyShift _l0Shift;
        private static readonly List<Transform> _l0SpawnObjects = new List<Transform>();
        private static readonly List<Transform> _seamObjects = new List<Transform>();

        private static void LBox(List<(Vector3, Vector3, Quaternion)> l, float cx, float cy, float cz, float sx, float sy, float sz)
        {
            l.Add((Level0Origin + new Vector3(cx, cy, cz), new Vector3(sx, sy, sz), Quaternion.identity));
        }

        private static void BuildLevel0()
        {
            Level0Layout.Generate(SuburbLayout.Seed);
            const float S = Level0Layout.Size, H = Level0Layout.Height, T = Level0Layout.Thick;
            int cs = Level0Layout.ChunkSize;
            int chunks = Mathf.CeilToInt(S / cs);
            _l0Root = new GameObject("Level 0").transform;
            _l0Root.SetParent(_root, false);
            var root = _l0Root;

            var wallsA = new List<(Vector3, Vector3, Quaternion)>[chunks, chunks];
            var wallsB = new List<(Vector3, Vector3, Quaternion)>[chunks, chunks];
            var bases = new List<(Vector3, Vector3, Quaternion)>[chunks, chunks];
            var floors = new List<(Vector3, Vector3, Quaternion)>[chunks, chunks];
            var ceilings = new List<(Vector3, Vector3, Quaternion)>[chunks, chunks];
            var panelsOn = new List<(Vector3, Vector3, Quaternion)>[chunks, chunks];
            var panelsDead = new List<(Vector3, Vector3, Quaternion)>[chunks, chunks];
            var outlets = new List<(Vector3, Vector3, Quaternion)>[chunks, chunks];
            var chunkRoots = new Transform[chunks, chunks];
            var blocks = new List<GameObject>();
            var centres = new List<Vector3>();
            for (int kz = 0; kz < chunks; kz++)
                for (int kx = 0; kx < chunks; kx++)
                {
                    wallsA[kx, kz] = new List<(Vector3, Vector3, Quaternion)>(); wallsB[kx, kz] = new List<(Vector3, Vector3, Quaternion)>();
                    bases[kx, kz] = new List<(Vector3, Vector3, Quaternion)>(); floors[kx, kz] = new List<(Vector3, Vector3, Quaternion)>();
                    ceilings[kx, kz] = new List<(Vector3, Vector3, Quaternion)>(); panelsOn[kx, kz] = new List<(Vector3, Vector3, Quaternion)>();
                    panelsDead[kx, kz] = new List<(Vector3, Vector3, Quaternion)>(); outlets[kx, kz] = new List<(Vector3, Vector3, Quaternion)>();
                    var t = new GameObject($"L0 Chunk {kx},{kz}").transform;
                    t.SetParent(root, false);
                    chunkRoots[kx, kz] = t;
                    blocks.Add(t.gameObject);
                    centres.Add(Level0Origin + new Vector3((kx + 0.5f) * cs, 0f, (kz + 0.5f) * cs));
                    float fx = Mathf.Min(cs, S - kx * cs), fz = Mathf.Min(cs, S - kz * cs);
                    LBox(floors[kx, kz], kx * cs + fx * 0.5f, -0.2f, kz * cs + fz * 0.5f, fx, 0.4f, fz);
                    LBox(ceilings[kx, kz], kx * cs + fx * 0.5f, H + 0.2f, kz * cs + fz * 0.5f, fx, 0.4f, fz);
                }

            int Ck(float v) => Mathf.Clamp((int)(v / cs), 0, chunks - 1);

            // Fluorescent tubes on a loose grid: some on, some dead, some missing.
            var prng = new System.Random(SuburbLayout.Seed + 99);
            for (float pz = 2.5f; pz < S; pz += 5f)
                for (float px = 2.5f; px < S; px += 5f)
                {
                    double r = prng.NextDouble();
                    if (r > 0.74) continue;
                    bool dead = r > 0.64;
                    bool turn = prng.Next(2) == 0;
                    var list = dead ? panelsDead[Ck(px), Ck(pz)] : panelsOn[Ck(px), Ck(pz)];
                    LBox(list, px, H - 0.03f, pz, turn ? 1.25f : 0.62f, 0.05f, turn ? 0.62f : 1.25f);
                }

            var wrng = new System.Random(SuburbLayout.Seed + 5);
            foreach (var w in Level0Layout.Walls)
            {
                float mx = (w.x0 + w.x1) * 0.5f, mz = (w.z0 + w.z1) * 0.5f;
                bool alongX = w.AlongX;
                float len = alongX ? w.x1 - w.x0 : w.z1 - w.z0;
                int kx = Ck(mx), kz = Ck(mz);
                var list = wrng.NextDouble() < 0.18 ? wallsB[kx, kz] : wallsA[kx, kz];
                if (alongX)
                {
                    LBox(list, mx, H * 0.5f, mz, len + T, H, T);
                    LBox(bases[kx, kz], mx, 0.07f, mz, len + T, 0.14f, T + 0.06f);
                }
                else
                {
                    LBox(list, mx, H * 0.5f, mz, T, H, len + T);
                    LBox(bases[kx, kz], mx, 0.07f, mz, T + 0.06f, 0.14f, len + T);
                }
                // A wall socket here and there.
                if (len >= 4f && wrng.NextDouble() < 0.5)
                {
                    float off = ((float)wrng.NextDouble() - 0.5f) * (len - 2f);
                    float side = wrng.Next(2) == 0 ? 1f : -1f;
                    float d = T * 0.5f + 0.015f;
                    if (alongX) LBox(outlets[kx, kz], mx + off, 0.35f, mz + side * d, 0.1f, 0.14f, 0.03f);
                    else LBox(outlets[kx, kz], mx + side * d, 0.35f, mz + off, 0.03f, 0.14f, 0.1f);
                }
            }
            foreach (var p in Level0Layout.Pillars)
                LBox(wallsA[Ck(p.x), Ck(p.z)], p.x, H * 0.5f, p.z, 0.9f, H, 0.9f);

            var carpetMat = M.Carpets[0];
            var wallMatA = M.Wallpapers[0];
            var wallMatB = M.Wallpapers.Length > 1 ? M.Wallpapers[1] : M.Wallpapers[0];
            var ceilMat = M.Ceilings[0];
            for (int kz = 0; kz < chunks; kz++)
                for (int kx = 0; kx < chunks; kx++)
                {
                    var parent = chunkRoots[kx, kz];
                    PMesh("Wallpaper", parent, wallsA[kx, kz], wallMatA, 2.5f, true, SurfaceKind.Wallpaper, 0.03f);
                    PMesh("Wallpaper Pale", parent, wallsB[kx, kz], wallMatB, 2.5f, true, SurfaceKind.Wallpaper, 0.03f);
                    PMesh("Baseboards", parent, bases[kx, kz], M.Baseboard, 2f, false, SurfaceKind.Wallpaper, 0.03f);
                    PMesh("Damp Carpet", parent, floors[kx, kz], carpetMat, 3f, true, SurfaceKind.Carpet, 0f);
                    PMesh("Ceiling", parent, ceilings[kx, kz], ceilMat, 2.4f, true, SurfaceKind.Wallpaper, 0.03f);
                    PMesh("Lights", parent, panelsOn[kx, kz], M.PanelOn, 1f, false, SurfaceKind.Wallpaper, 0f);
                    PMesh("Dead Lights", parent, panelsDead[kx, kz], M.PanelDead, 1f, false, SurfaceKind.Wallpaper, 0f);
                    PMesh("Sockets", parent, outlets[kx, kz], M.Trim, 1f, false, SurfaceKind.Wallpaper, 0f);
                }

            // Scarce supplies, each on a cardboard box in the corner of a room.
            foreach (var it in Level0Layout.Items)
            {
                var parent = chunkRoots[Ck(it.x), Ck(it.z)];
                Vector3 c = Level0Origin + new Vector3(it.x, 0f, it.z);
                Part("Box", parent, c + Vector3.up * 0.25f, new Vector3(0.5f, 0.5f, 0.5f), M.Crate, 1f);
                GameObject go;
                if (it.kind == 0)
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.transform.localScale = new Vector3(0.09f, 0.14f, 0.09f);
                    go.GetComponent<MeshRenderer>().sharedMaterial = M.JugWater;
                    go.name = "Almond Water";
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.transform.localScale = new Vector3(0.09f, 0.055f, 0.09f);
                    go.GetComponent<MeshRenderer>().sharedMaterial = Tinted(M.Metal, new Color(0.75f, 0.2f, 0.15f));
                    go.name = "Tinned Food";
                }
                go.transform.SetParent(parent, false);
                go.transform.position = c + Vector3.up * (it.kind == 0 ? 0.6f : 0.56f);
                NoShadows(go);
                var con = go.AddComponent<Consumable>();
                con.kind = it.kind == 0 ? Consumable.Kind.Water : Consumable.Kind.Food;
                con.amount = it.kind == 0 ? 0.35f : 0.25f;
                con.respawnSeconds = 100000f;   // used once, gone for good
            }

            // Places you can wake up.
            var spawns = new GameObject("Spawn Points").transform;
            spawns.SetParent(root, false);
            for (int i = 0; i < Level0Layout.Spawns.Count; i++)
            {
                var sp = Level0Layout.Spawns[i];
                var go = new GameObject("Level 0 Spawn " + (i + 1));
                go.transform.SetParent(spawns, false);
                go.transform.SetPositionAndRotation(Level0Origin + new Vector3(sp.x, 0.05f, sp.z), Quaternion.Euler(0f, sp.yaw, 0f));
                _l0SpawnObjects.Add(go.transform);
            }
            var s0 = Level0Layout.Spawns[0];
            _l0Start = Level0Origin + new Vector3(s0.x, 0.05f, s0.z);
            _l0Bounds = new Bounds(Level0Origin + new Vector3(S * 0.5f, 5f, S * 0.5f), new Vector3(S + 8f, 40f, S + 8f));

            // The walkability grid for the Bacteria.
            _l0Nav = root.gameObject.AddComponent<Level0Nav>();
            _l0Nav.blocked = (byte[])Level0Layout.Blocked.Clone();
            _l0Nav.size = Level0Layout.Grid;
            _l0Nav.origin = Level0Origin;

            // The Bacteria: all identical.
            _bacteriaGroup = new GameObject("Bacteria").transform;
            _bacteriaGroup.SetParent(root, false);
            foreach (var b in Level0Layout.Bacteria)
            {
                var go = new GameObject("Bacteria");
                go.transform.SetParent(_bacteriaGroup, false);
                go.transform.position = Level0Origin + new Vector3(b.x, 0f, b.z);
                go.AddComponent<Bacteria>().template = M.Suit;
            }

            // The way out: wall that is not there.
            var seamMat = Tinted(wallMatB, new Color(0.9f, 1f, 0.82f));
            foreach (var sm in Level0Layout.Seams)
            {
                var p = Level0Origin + new Vector3(sm.x, H * 0.5f, sm.z);
                var panel = Part("Wall (thin)", root, p, sm.alongX ? new Vector3(sm.width, H, T * 0.8f) : new Vector3(T * 0.8f, H, sm.width), seamMat, 2.5f, false);
                var seam = new GameObject("Exit Seam").AddComponent<ExitSeam>();
                seam.transform.SetParent(root, false);
                seam.transform.position = Level0Origin + new Vector3(sm.x, 0f, sm.z);
                _seamObjects.Add(seam.transform);
            }

            // Doorways that are not what they seem.
            var pa = new List<Vector3>(); var pb = new List<Vector3>(); var al = new List<bool>(); var hw = new List<float>();
            foreach (var pt in Level0Layout.Portals)
            {
                pa.Add(Level0Origin + new Vector3(pt.ax, 0f, pt.az));
                pb.Add(Level0Origin + new Vector3(pt.bx, 0f, pt.bz));
                al.Add(pt.alongX);
                hw.Add(pt.halfWidth);
            }
            _l0Shift = root.gameObject.AddComponent<TopologyShift>();
            _l0Shift.a = pa.ToArray(); _l0Shift.b = pb.ToArray(); _l0Shift.alongX = al.ToArray(); _l0Shift.halfWidth = hw.ToArray();

            var cv = new GameObject("L0 Culling").AddComponent<ChunkVisibility>();
            cv.transform.SetParent(root, false);
            cv.radius = 90f;
            cv.hysteresis = 15f;
            cv.blockSize = cs;
            cv.blocks = blocks.ToArray();
            cv.centers = centres.ToArray();
            _l0Cull = cv;
        }

        private static void FinishLevel0(ArmLocomotion loco)
        {
            _l0Cull.target = loco.head;
            _l0Shift.locomotion = loco;
            foreach (var t in _seamObjects) t.GetComponent<ExitSeam>().locomotion = loco;
            var bs = _bacteriaGroup.GetComponentsInChildren<Bacteria>(true);
            var health = loco.GetComponent<PlayerHealth>();
            foreach (var b in bs) b.player = health;
        }
    }
}
