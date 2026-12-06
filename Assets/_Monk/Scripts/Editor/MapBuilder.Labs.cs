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
        private static GridZone _labs, _vents;
        private static Transform _labsSpawn;
        private static readonly Vector3 LabsOrigin = new Vector3(22f, 0f, -96f);
        private const float LabCell = 4f, LabH = 4f;

        /// <summary>
        /// Zone 3: the Containment Labs and Ventilation Network. Tight corridors off the atrium, shattered specimen tanks, overturned
        /// desks, sparking server racks and cover pillars. Glass-and-steel keycard security rooms hold mid-tier loot; the coloured
        /// keycards are hidden in random nearby offices. Above it all runs a cramped vent maze reached through ceiling grates:
        /// tall monsters cannot enter, but can reach their claws up through an open grate.
        /// </summary>
        private static void BuildLabs()
        {
            var root = Group(_root, "Zone 3 - Containment Labs");
            var rng = new System.Random(Seed + 3);
            var map = GridMap.Facility(Seed, 48, 48);
            map.ConnectWestEdge(24, rng);

            // the biggest rooms become security rooms; the rest are offices and labs
            var rooms = new List<(int x0, int z0, int x1, int z1)>(map.Rooms);
            rooms.Sort((a, b) => ((b.x1 - b.x0 + 1) * (b.z1 - b.z0 + 1)).CompareTo((a.x1 - a.x0 + 1) * (a.z1 - a.z0 + 1)));
            var secure = new List<(int x0, int z0, int x1, int z1)>();
            foreach (var r in rooms) if (secure.Count < 2 && r.x1 - r.x0 >= 7 && r.z1 - r.z0 >= 7) secure.Add(r);
            if (secure.Count < 2) foreach (var r in rooms) if (secure.Count < 2 && !secure.Contains(r)) secure.Add(r);

            // ceiling grates: open maintenance hatches into the vents (labs cell on a 3-cell lattice)
            var grates = new List<(int x, int z)>();
            for (int gz = 3; gz < map.H - 3; gz += 3) for (int gx = 3; gx < map.W - 3; gx += 3)
                if (map.IsOpen(gx, gz) && rng.NextDouble() < 0.16) grates.Add((gx, gz));
            var noCeil = new HashSet<(int, int)>();
            foreach (var g in grates) noCeil.Add(g);

            _labs = BuildGridZone(root, "Labs", map, LabsOrigin, LabCell, LabH, A.ConcreteDark, A.Concrete, A.ConcreteDark, null, noCeil, 3f);
            _labsSpawn = new GameObject("Labs Spawn").transform;
            _labsSpawn.SetParent(root, false);
            _labsSpawn.position = _labs.Centre(2, 24, 0.05f);

            // the grate frames and the vent maze above
            var frames = new List<(Vector3, Vector3, Quaternion)>();
            var ductMap = new GridMap { W = map.W * 2, H = map.H * 2, Cells = new Cell[map.W * map.H * 4] };
            for (int dz = 0; dz < ductMap.H; dz++)
                for (int dx = 0; dx < ductMap.W; dx++)
                    if (map.IsOpen(dx / 2, dz / 2) && (dx % 6 == 0 || dz % 6 == 0) && dx > 1 && dz > 1 && dx < ductMap.W - 2 && dz < ductMap.H - 2) ductMap.Cells[dz * ductMap.W + dx] = Cell.Open;
            var noFloor = new HashSet<(int, int)>();
            var ventMarks = Group(root, "Vent Grates");
            foreach (var (gx, gz) in grates)
            {
                Vector3 c = _labs.Centre(gx, gz, LabH + 0.2f);
                SlabWithHole(frames, c.x, c.z, 4f, 4f, c.y, 0.4f, new Rect(c.x - 1f, c.z - 1f, 2f, 2f));
                var m = new GameObject("Vent Grate"); m.transform.SetParent(ventMarks, false); m.transform.position = new Vector3(c.x, LabH + 0.1f, c.z); m.AddComponent<VentGrate>();
                for (int ox = 0; ox < 2; ox++) for (int oz = 0; oz < 2; oz++)
                    { ductMap.Cells[(gz * 2 + oz) * ductMap.W + gx * 2 + ox] = Cell.Open; noFloor.Add((gx * 2 + ox, gz * 2 + oz)); }
            }
            Merged(root, "Grate Frames", frames, A.Grate, 2f, true, SurfaceKind.MetalGrate, 0.1f);
            _vents = BuildGridZone(root, "Vent Maze", ductMap, LabsOrigin + new Vector3(0f, LabH + 0.7f, 0f), 2f, 1.5f, A.Rust, A.Steel, A.Rust, noFloor, null, 2f);
            _vents.culler.radius = 40f;

            DetailGridZone(_labs, Seed + 13, LabH, true);
            var props = Group(root, "Lab Props");
            var waypoints = new List<Vector3>();
            int roomNo = 0;
            foreach (var r in map.Rooms)
            {
                bool isSecure = secure.Contains(r);
                int w = r.x1 - r.x0 + 1, h = r.z1 - r.z0 + 1;
                Vector3 centre = _labs.Centre((r.x0 + r.x1) / 2, (r.z0 + r.z1) / 2);
                waypoints.Add(centre);
                roomNo++;
                // lights, and a painted sector sign
                for (int gz = r.z0 + 1; gz <= r.z1; gz += 3)
                    for (int gx = r.x0 + 1; gx <= r.x1; gx += 3)
                    {
                        var panel = Box(props, "Tube Light", _labs.Centre(gx, gz, LabH - 0.05f), new Vector3(2.4f, 0.08f, 0.35f), A.PanelOn, 1f, false);
                        if (rng.NextDouble() < 0.4) { var f = panel.AddComponent<FlickerLight>(); f.panel = panel.GetComponent<Renderer>(); f.on = A.PanelOn; f.off = A.PanelOff; f.chance = 0.5f; }
                    }
                Sign(props, "SECTOR 3-" + roomNo.ToString("00") + (isSecure ? "\nSECURITY" : "\nLAB"), new Vector3(LabsOrigin.x + r.x0 * LabCell + 0.2f, 2.9f, centre.z), Vector3.right, 0.16f, !isSecure, isSecure ? new Color(1f, 0.4f, 0.3f) : (Color?)null);
                if (isSecure) continue;

                // offices and labs: tanks, desks, server racks, cover pillars, loot
                int items = 3 + rng.Next(5);
                for (int i = 0; i < items; i++)
                {
                    int gx = r.x0 + 1 + rng.Next(Mathf.Max(1, w - 2)), gz = r.z0 + 1 + rng.Next(Mathf.Max(1, h - 2));
                    Vector3 p = _labs.Centre(gx, gz) + new Vector3((float)rng.NextDouble() * 2f - 1f, 0f, (float)rng.NextDouble() * 2f - 1f);
                    switch (rng.Next(5))
                    {
                        case 0: Desk(props, p, (float)rng.NextDouble() * 180f, false); break;
                        case 1: Desk(props, p, (float)rng.NextDouble() * 180f, true); break;
                        case 2: ServerRack(props, p); break;
                        case 3: ShatteredTank(props, p, rng); break;
                        default: Box(props, "Cover Pillar", p + Vector3.up * 2f, new Vector3(1.1f, 4f, 1.1f), A.Concrete, 2f); break;
                    }
                }
                for (int i = 0; i < 2; i++)
                {
                    int gx = r.x0 + rng.Next(w), gz = r.z0 + rng.Next(h);
                    Node(props, _labs.Centre(gx, gz, 0.6f), LootTier.Scrap);
                }
                if (rng.NextDouble() < 0.5) Node(props, centre + new Vector3(1.5f, 1.2f, 1.5f), LootTier.Mid);
                // offices where the yellow keycard may turn up
                Node(props, _labs.Centre(r.x0 + rng.Next(w), r.z0 + rng.Next(h), 1.0f), LootTier.Key, 0, 0);
            }

            // the two keycard security rooms (yellow, then blue); each holds the next card in the chain
            int[] colours = { 0, 1 };
            for (int s = 0; s < secure.Count; s++)
                BuildSecurityRoom(props, _labs.Centre((secure[s].x0 + secure[s].x1) / 2, (secure[s].z0 + secure[s].z1) / 2), colours[s], s + 1);

            // monsters patrol the labs
            for (int i = 0; i < 3; i++)
            {
                if (!_labs.nav.RandomFar(_labs.Centre(2, 24), 40f, out var p)) p = _labs.Centre(10, 10);
                NewMonster(root, _labs.nav, p, waypoints.ToArray());
            }

            AddZone(root, "Labs Atmosphere", Zone.Labs, new Bounds(LabsOrigin + new Vector3(96f, 5f, 96f), new Vector3(194f, 14f, 194f)),
                new Color(0.05f, 0.06f, 0.06f), 0.022f, new Color(0.15f, 0.16f, 0.17f), 0f, false, Sfx.Hum(), 0.22f);
        }

        private static void Desk(Transform parent, Vector3 p, float yaw, bool overturned)
        {
            if (!overturned)
            {
                RBox(parent, "Desk Top", p + Vector3.up * 0.8f, new Vector3(1.8f, 0.08f, 0.9f), Quaternion.Euler(0f, yaw, 0f), A.Metal, 1f, true, SurfaceKind.Metal, 0.05f);
                foreach (var (x, z) in new[] { (-0.8f, -0.4f), (0.8f, -0.4f), (-0.8f, 0.4f), (0.8f, 0.4f) })
                    RBox(parent, "Desk Leg", p + Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, 0.4f, z), new Vector3(0.08f, 0.8f, 0.08f), Quaternion.identity, A.Metal, 1f, true, SurfaceKind.Metal, 0.05f);
            }
            else
            {
                RBox(parent, "Overturned Desk", p + Vector3.up * 0.55f, new Vector3(1.8f, 0.08f, 0.9f), Quaternion.Euler(0f, yaw, 80f), A.Metal, 1f, true, SurfaceKind.Metal, 0.05f);
                RBox(parent, "Desk Leg", p + Vector3.up * 0.25f + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.5f, 0f, 0.4f), new Vector3(0.08f, 0.9f, 0.08f), Quaternion.Euler(0f, yaw, 70f), A.Metal, 1f, true, SurfaceKind.Metal, 0.05f);
            }
        }

        private static void ServerRack(Transform parent, Vector3 p)
        {
            Box(parent, "Server Rack", p + Vector3.up * 1.1f, new Vector3(0.8f, 2.2f, 0.9f), A.ConcreteDark, 1f, true, SurfaceKind.Metal, 0.05f);
            var lamp = Box(parent, "Rack Lights", p + new Vector3(0f, 1.5f, -0.46f), new Vector3(0.6f, 0.6f, 0.03f), A.CrystalCyan, 1f, false);
            var s = lamp.AddComponent<SparkRack>();
            s.lamp = lamp.GetComponent<Renderer>(); s.hot = A.Spark; s.idle = A.CrystalCyan;
        }

        private static void ShatteredTank(Transform parent, Vector3 p, System.Random rng)
        {
            Box(parent, "Tank Base", p + Vector3.up * 0.2f, new Vector3(1.6f, 0.4f, 1.6f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            Box(parent, "Tank Top", p + Vector3.up * 2.9f, new Vector3(1.6f, 0.3f, 1.6f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            if (rng.NextDouble() < 0.5) Shape(parent, "Tank Glass", Shapes.Cylinder(8), A.Glass, p + Vector3.up * 1.6f, new Vector3(1.4f, 2.4f, 1.4f));
            var slime = Box(parent, "Slime Puddle", p + new Vector3(0.6f, 0.03f, 0.9f), new Vector3(2.4f, 0.05f, 2.4f), A.Slime, 2f, true, SurfaceKind.SlipperySlime, 0.9f);
            for (int i = 0; i < 6; i++)
                Box(parent, "Glass Shard", p + new Vector3((float)rng.NextDouble() * 2.4f - 1.2f, 0.06f, (float)rng.NextDouble() * 2.4f - 1.2f), new Vector3(0.18f, 0.04f, 0.1f), A.Glass, 1f, false);
        }

        /// <summary>A glass-and-steel storage room with a keycard door, mid-tier loot, and the next keycard in the chain.</summary>
        private static void BuildSecurityRoom(Transform parent, Vector3 c, int colour, int number)
        {
            var g = Group(parent, "Security Room " + number);
            Color[] cols = { new Color(1f, 0.85f, 0.15f), new Color(0.25f, 0.5f, 1f), new Color(1f, 0.2f, 0.15f) };
            const float half = 6f, steel = 0.9f, top = 3.6f;
            Material glass = A.Glass;
            foreach (int side in new[] { 0, 1, 2, 3 })
            {
                bool alongX = side < 2;
                float off = (side % 2 == 0 ? -1f : 1f) * half;
                Vector3 mid = alongX ? new Vector3(0f, 0f, off) : new Vector3(off, 0f, 0f);
                float len = half * 2f + 0.3f;
                bool doorSide = side == 0;      // the south side faces the room's open floor
                Vector3 baseSize = alongX ? new Vector3(len, steel, 0.25f) : new Vector3(0.25f, steel, len);
                Box(g, "Steel Base", c + mid + Vector3.up * (steel / 2), baseSize, A.Steel, 2f, true, SurfaceKind.Metal, 0.05f);
                Box(g, "Steel Rail", c + mid + Vector3.up * (top + 0.15f), alongX ? new Vector3(len, 0.3f, 0.25f) : new Vector3(0.25f, 0.3f, len), A.Steel, 2f, true, SurfaceKind.Metal, 0.05f);
                if (!doorSide)
                {
                    Box(g, "Reinforced Glass", c + mid + Vector3.up * ((steel + top) / 2), alongX ? new Vector3(len, top - steel, 0.1f) : new Vector3(0.1f, top - steel, len), glass, 1f, true, SurfaceKind.Glass, 0.1f);
                }
                else
                {
                    // glass either side of a 2.6 m doorway
                    foreach (float sgn in new[] { -1f, 1f })
                    {
                        float segLen = (half * 2f - 2.6f) / 2f;
                        Vector3 p = c + mid + new Vector3(sgn * (1.3f + segLen / 2f), (steel + top) / 2, 0f);
                        Box(g, "Reinforced Glass", p, new Vector3(segLen, top - steel, 0.1f), glass, 1f, true, SurfaceKind.Glass, 0.1f);
                    }
                    var door = Box(g, "Security Door", c + mid + new Vector3(0f, top / 2, 0f), new Vector3(2.6f, top, 0.18f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f).AddComponent<SlidingDoor>();
                    door.openOffset = new Vector3(2.7f, 0f, 0f);
                    var reader = Box(g, "Keycard Reader", c + mid + new Vector3(-1.9f, 1.2f, -0.3f), new Vector3(0.3f, 0.45f, 0.12f), A.Plastic, 1f);
                    var lamp = Box(g, "Reader Light", c + mid + new Vector3(-1.9f, 1.5f, -0.3f), new Vector3(0.12f, 0.06f, 0.14f), A.ExitRed, 1f, false);
                    var kr = reader.AddComponent<KeycardReader>(); kr.door = door; kr.color = colour; kr.lamp = lamp.GetComponent<Renderer>();
                    var tag = Box(g, "Card Colour", c + mid + new Vector3(-1.9f, 0.85f, -0.3f), new Vector3(0.25f, 0.1f, 0.1f), Emit(cols[colour]), 1f, false);
                    Text(g, new[] { "YELLOW", "BLUE", "RED" }[colour] + " CARD", c + mid + new Vector3(-1.9f, 1.85f, -0.4f), 0.07f, cols[colour]);
                }
            }
            // what is inside: shelves, mid-tier loot, and the next keycard
            Box(g, "Shelf", c + new Vector3(-4.8f, 1.0f, 3f), new Vector3(0.6f, 2f, 5f), A.Metal, 1f, true, SurfaceKind.Metal, 0.05f);
            Box(g, "Shelf", c + new Vector3(4.8f, 1.0f, 3f), new Vector3(0.6f, 2f, 5f), A.Metal, 1f, true, SurfaceKind.Metal, 0.05f);
            for (int i = 0; i < 4; i++) Node(g, c + new Vector3(-4.8f, 2.1f, 1f + i * 1.3f), LootTier.Mid);
            Node(g, c + new Vector3(4.8f, 2.1f, 1.5f), LootTier.Rare);
            Node(g, c + new Vector3(0f, 1.1f, 4f), LootTier.Key, number == 1 ? 1 : 2, number);    // yellow room: the blue card; blue room: the red card
        }

        private static Material Emit(Color c) { var m = new Material(A.Keycard); m.SetColor("_EmissionColor", c * 2.5f); return m; }
    }
}
