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
        private static GridZone _base;
        private static Vector3 _intakeWorld, _vaultWorld, _exitWorld;
        private static Transform _baseSpawn;
        private const float BaseCell = 4f, BaseH = 4f;
        private static readonly Vector3 BaseOrigin = Vector3.zero;

        /// <summary>The Abandoned Research Base: a decaying brutalist facility. Upper extraction zone.</summary>
        private static void BuildBase()
        {
            var map = GridMap.Facility(Seed, 40, 40);
            var noCeil = new HashSet<(int, int)> { (map.Intake.x, map.Intake.z) };
            var noFloor = new HashSet<(int, int)> { (map.Vault.x, map.Vault.z) };
            var root = Group(_root, "Research Base");
            _base = BuildGridZone(root, "Facility", map, BaseOrigin, BaseCell, BaseH, A.ConcreteDark, A.Concrete, A.ConcreteDark, noFloor, noCeil, 3f);
            _intakeWorld = _base.Centre(map.Intake.x, map.Intake.z);
            _vaultWorld = _base.Centre(map.Vault.x, map.Vault.z);
            _exitWorld = _base.Centre(map.Exit.x, map.Exit.z);
            var props = Group(root, "Props");
            var rng = new System.Random(Seed + 11);
            var box = Shapes.Box(); var cyl = Shapes.Cylinder(8);

            // spawn where the chute lands
            var spawn = new GameObject("Base Spawn").transform;
            spawn.SetParent(root, false);
            spawn.position = _intakeWorld + Vector3.up * 0.05f;
            _baseSpawn = spawn;

            // rooms: lights, crates, scaffolds, loot
            int roomIndex = 0;
            var lootRooms = new List<(int x0, int z0, int x1, int z1)>();
            foreach (var r in map.Rooms)
            {
                roomIndex++;
                bool special = (r.x0 <= map.Intake.x && map.Intake.x <= r.x1 && r.z0 <= map.Intake.z && map.Intake.z <= r.z1) ||
                               (r.x0 <= map.Exit.x && map.Exit.x <= r.x1 && r.z0 <= map.Exit.z && map.Exit.z <= r.z1) ||
                               (r.x0 <= map.Vault.x && map.Vault.x <= r.x1 && r.z0 <= map.Vault.z && map.Vault.z <= r.z1);
                for (int gz = r.z0 + 1; gz <= r.z1; gz += 3)
                    for (int gx = r.x0 + 1; gx <= r.x1; gx += 3)
                    {
                        Vector3 p = _base.Centre(gx, gz, BaseH - 0.04f);
                        var panel = Box(props, "Light Panel", p, new Vector3(2.2f, 0.08f, 0.6f), A.PanelOn, 1f, false);
                        if (rng.NextDouble() < 0.35)
                        {
                            var f = panel.AddComponent<FlickerLight>();
                            f.panel = panel.GetComponent<Renderer>(); f.on = A.PanelOn; f.off = A.PanelOff; f.chance = 0.5f;
                        }
                    }
                if (special) continue;
                lootRooms.Add(r);
                int w = r.x1 - r.x0 + 1, h = r.z1 - r.z0 + 1;
                // crates and barrels to hide behind and climb
                int crates = 2 + rng.Next(4);
                for (int i = 0; i < crates; i++)
                {
                    int gx = r.x0 + 1 + rng.Next(Mathf.Max(1, w - 2)), gz = r.z0 + 1 + rng.Next(Mathf.Max(1, h - 2));
                    float s = 0.9f + (float)rng.NextDouble() * 0.8f;
                    Box(props, "Crate", _base.Centre(gx, gz, s * 0.5f) + new Vector3((float)rng.NextDouble() * 2f - 1f, 0f, (float)rng.NextDouble() * 2f - 1f), new Vector3(s, s, s), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.03f);
                }
                if (w >= 9 && h >= 9) BuildScaffold(props, _base.Centre((r.x0 + r.x1) / 2, (r.z0 + r.z1) / 2));
            }

            // loot: scrap and gold lying about, and the keycard in the room farthest from the vault
            foreach (var r in lootRooms)
            {
                int n = 1 + rng.Next(3);
                for (int i = 0; i < n; i++)
                {
                    int gx = r.x0 + rng.Next(r.x1 - r.x0 + 1), gz = r.z0 + rng.Next(r.z1 - r.z0 + 1);
                    NewLoot(props, rng.NextDouble() < 0.28 ? LootKind.Gold : LootKind.Scrap, _base.Centre(gx, gz, 0.5f));
                }
            }
            float far = -1f; (int x0, int z0, int x1, int z1) keyRoom = lootRooms[0];
            foreach (var r in lootRooms)
            {
                var c = _base.Centre((r.x0 + r.x1) / 2, (r.z0 + r.z1) / 2);
                float d = Vector3.Distance(c, _vaultWorld) + Vector3.Distance(c, _intakeWorld) * 0.5f;
                if (d > far) { far = d; keyRoom = r; }
            }
            NewLoot(props, LootKind.Keycard, _base.Centre((keyRoom.x0 + keyRoom.x1) / 2, (keyRoom.z0 + keyRoom.z1) / 2, 1.1f));
            Box(props, "Keycard Desk", _base.Centre((keyRoom.x0 + keyRoom.x1) / 2, (keyRoom.z0 + keyRoom.z1) / 2, 0.45f), new Vector3(1.2f, 0.9f, 0.8f), A.Metal, 1f);

            BuildChute(root);
            BuildVault(root);
            BuildExit(root, map, rng);

            // monsters (2 patrol the facility)
            for (int i = 0; i < 2; i++)
            {
                if (!_base.nav.RandomFar(_intakeWorld, 45f, out var p)) p = _exitWorld;
                NewMonster(root, _base.nav, p);
            }

            // atmosphere
            AddZone(root, "Base Atmosphere", Zone.Base, new Bounds(BaseOrigin + new Vector3(80f, 2f, 80f), new Vector3(168f, 8f, 168f)),
                new Color(0.05f, 0.06f, 0.06f), 0.02f, new Color(0.16f, 0.17f, 0.18f), 0f, false, Sfx.Hum(), 0.2f);
        }

        private static void AddZone(Transform parent, string name, Zone zone, Bounds b, Color fog, float density, Color ambient, float sun, bool sky, AudioClip loop, float vol)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var z = go.AddComponent<ZoneAtmosphere>();
            z.zone = zone; z.bounds = b; z.fog = fog; z.fogDensity = density; z.ambient = ambient; z.sun = sun; z.sky = sky; z.loop = loop; z.loopVolume = vol;
        }

        private static void BuildScaffold(Transform parent, Vector3 centre)
        {
            const float y = 2.3f;
            Box(parent, "Scaffold Deck", centre + Vector3.up * y, new Vector3(8f, 0.25f, 8f), A.Rust, 2f, true, SurfaceKind.Metal, 0.08f);
            foreach (float sx in new[] { -3.7f, 3.7f })
                foreach (float sz in new[] { -3.7f, 3.7f })
                    Box(parent, "Scaffold Leg", centre + new Vector3(sx, y * 0.5f, sz), new Vector3(0.25f, y, 0.25f), A.Rust, 1f, true, SurfaceKind.Metal, 0.08f);
            for (int i = 0; i < 4; i++)    // rungs to pinch-climb
                Box(parent, "Scaffold Rung", centre + new Vector3(-4.05f, 0.5f + i * 0.55f, 0f), new Vector3(0.12f, 0.1f, 1.4f), A.Metal, 1f, true, SurfaceKind.Metal, 0.08f);
            NewLoot(parent, LootKind.Gold, centre + Vector3.up * (y + 0.5f));
        }

        /// <summary>The drop-chute from the hub: a square tube that lands in the intake room.</summary>
        private static void BuildChute(Transform root)
        {
            var g = Group(root, "Chute");
            float top = _hubY, bottom = BaseH;
            Vector3 c = _intakeWorld;
            float len = top - bottom, mid = (top + bottom) * 0.5f;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                Box(g, "Chute Wall", c + new Vector3(dx * 2.15f, mid, dz * 2.15f), dx != 0 ? new Vector3(0.3f, len, 4.6f) : new Vector3(4.6f, len, 0.3f), A.Concrete, 3f, true, SurfaceKind.Concrete, 0.2f);
            for (float y = bottom + 3f; y < top - 1f; y += 3f)    // hazard stripes so you can see it falling
                Box(g, "Chute Band", c + new Vector3(0f, y, -1.99f), new Vector3(3.9f, 0.4f, 0.05f), A.Hazard, 1f, false);
            AddZone(g, "Chute Atmosphere", Zone.Base, new Bounds(c + new Vector3(0f, (top + bottom) * 0.5f - 6f, 0f), new Vector3(8f, top - bottom - 12f, 8f)),
                new Color(0.05f, 0.06f, 0.06f), 0.02f, new Color(0.18f, 0.18f, 0.2f), 0f, false, Sfx.Hum(), 0.2f);
        }

        /// <summary>The keycard vault: a hatch over the shaft to the Flooded Abyss and the Deep Mines.</summary>
        private static void BuildVault(Transform root)
        {
            var g = Group(root, "Vault");
            Vector3 c = _vaultWorld;
            var hatch = Box(g, "Keycard Hatch", c + Vector3.up * 0.15f, new Vector3(4f, 0.3f, 4f), A.Hazard, 2f, true, SurfaceKind.Metal, 0.08f);
            var door = hatch.AddComponent<SlidingDoor>();
            door.openOffset = new Vector3(4.3f, 0f, 0f);
            door.seconds = 2f;
            var reader = Box(g, "Keycard Reader", c + new Vector3(-2.6f, 1.1f, 2.2f), new Vector3(0.3f, 0.45f, 0.15f), A.Plastic, 1f);
            var lamp = Box(g, "Reader Light", c + new Vector3(-2.6f, 1.38f, 2.2f), new Vector3(0.1f, 0.06f, 0.2f), A.CrystalAmber, 1f, false);
            var kr = reader.AddComponent<KeycardReader>();
            kr.door = door; kr.lamp = lamp.GetComponent<Renderer>();
            Text(g, "KEYCARD REQUIRED", c + new Vector3(-2.6f, 1.6f, 2.05f), 0.03f, new Color(1f, 0.6f, 0.2f));
            // the shaft below: a square tube down to the Flooded Abyss, with rungs to climb back up
            float top = 0f, bottom = _abyssLedgeY;
            float len = top - bottom, mid = (top + bottom) * 0.5f;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                Box(g, "Shaft Wall", c + new Vector3(dx * 2.15f, mid - 0.2f, dz * 2.15f), dx != 0 ? new Vector3(0.3f, len, 4.6f) : new Vector3(4.6f, len, 0.3f), A.ConcreteDark, 3f, true, SurfaceKind.Concrete, 0.1f);
            for (float y = bottom + 1.5f; y < top - 0.5f; y += 1.6f)
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    Box(g, "Rung", c + new Vector3(dx * 1.85f, y, dz * 1.85f), dx != 0 ? new Vector3(0.2f, 0.1f, 1.6f) : new Vector3(1.6f, 0.1f, 0.2f), A.Metal, 1f, true, SurfaceKind.Metal, 0.05f);
            AddZone(g, "Shaft A Atmosphere", Zone.Abyss, new Bounds(c + new Vector3(0f, mid - 0.2f, 0f), new Vector3(8f, len - 1f, 8f)),
                new Color(0.03f, 0.05f, 0.05f), 0.025f, new Color(0.1f, 0.12f, 0.13f), 0f, false, Sfx.Drip(), 0.12f);
        }

        /// <summary>The main exit: a lift behind a heavy blast door, and the Loot Recycler beside it.</summary>
        private static void BuildExit(Transform root, GridMap map, System.Random rng)
        {
            var g = Group(root, "Exit");
            Vector3 c = _exitWorld;
            // the lift cab against the room's west wall
            (int x0, int z0, int x1, int z1) room = map.Rooms[0];
            foreach (var r in map.Rooms) if (r.x0 <= map.Exit.x && map.Exit.x <= r.x1 && r.z0 <= map.Exit.z && map.Exit.z <= r.z1) room = r;
            float wx = room.x0 * BaseCell + 0.15f;
            Vector3 cab = new Vector3(wx + 1.9f, 0f, c.z);
            Box(g, "Lift Side", cab + new Vector3(0f, 2f, 1.9f), new Vector3(3.6f, 4f, 0.3f), A.Metal, 2f, true, SurfaceKind.Metal, 0.05f);
            Box(g, "Lift Side", cab + new Vector3(0f, 2f, -1.9f), new Vector3(3.6f, 4f, 0.3f), A.Metal, 2f, true, SurfaceKind.Metal, 0.05f);
            var blast = Box(g, "Blast Door", cab + new Vector3(1.9f, 1.8f, 0f), new Vector3(0.5f, 3.6f, 3.5f), A.Hazard, 2f, true, SurfaceKind.Metal, 0.05f);
            var door = blast.AddComponent<SlidingDoor>();
            var outside = Box(g, "Call Button", cab + new Vector3(2.4f, 1.3f, 2.3f), new Vector3(0.2f, 0.3f, 0.3f), A.CrystalAmber, 1f).AddComponent<ActionButton>();
            var inside = Box(g, "Lift Button", cab + new Vector3(0.6f, 1.3f, 1.72f), new Vector3(0.3f, 0.3f, 0.12f), A.Keycard, 1f).AddComponent<ActionButton>();
            Text(g, "EXIT  -  TO CANOPY", cab + new Vector3(2.75f, 3.1f, 0f), 0.05f, new Color(1f, 0.85f, 0.2f), Quaternion.Euler(0f, 90f, 0f));
            var exit = g.gameObject.AddComponent<BaseExit>();
            exit.door = door; exit.outside = outside; exit.inside = inside;

            // the recycler
            Vector3 rc = c + new Vector3(4.5f, 0f, 3f);
            var body = Box(g, "Loot Recycler", rc + Vector3.up * 0.9f, new Vector3(1.8f, 1.8f, 1.4f), A.Rust, 2f, true, SurfaceKind.Metal, 0.05f);
            body.AddComponent<Recycler>();
            Shape(g, "Hopper", Shapes.Cone(6), A.Hazard, rc + Vector3.up * 2.2f, new Vector3(1.4f, 0.9f, 1.2f), new Vector3(180f, 0f, 0f));
            Box(g, "Intake Mouth", rc + new Vector3(0f, 1.0f, -0.72f), new Vector3(1.2f, 0.7f, 0.1f), A.Keycard, 1f, false);
            Text(g, "LOOT RECYCLER\ntouch to cash in", rc + new Vector3(0f, 2.9f, -0.75f), 0.045f, new Color(0.4f, 1f, 0.6f));
        }
    }
}
