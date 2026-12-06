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
        private static Transform _coolingSpawn;
        private static Vector3 _shaftTop;           // the shaft down to the deep excavation, behind the bulkhead
        private const float CoolTop = -1f, CoolBottom = -46f, WaterY = -40f, WalkY = -16f;

        /// <summary>
        /// Zone 4: the Flooded Cooling Chamber. A sunken reactor room with murky water at the bottom: hang from suspended walkways
        /// and floating crates that tilt and sink 1.5 seconds after you touch them, run the curved cooling walls (about 75
        /// degrees) without touching the floor, and don't fall in: the water slows you, splashes loudly, and something hunts splashes.
        /// </summary>
        private static void BuildCooling()
        {
            var root = Group(_root, "Zone 4 - Flooded Cooling Chamber");
            var rng = new System.Random(Seed + 4);
            const float x0 = -40f, x1 = 40f, z0 = -72f, z1 = -8f;
            float cz = (z0 + z1) / 2, d = z1 - z0;
            _shaftTop = new Vector3(0f, WalkY, -77f);

            // shell: floor, ceiling (with the reactor hatch), walls (the south wall has the bulkhead door)
            var shell = new List<(Vector3, Vector3, Quaternion)>();
            shell.Add((new Vector3(0f, CoolBottom - 0.5f, cz), new Vector3(x1 - x0, 1f, d), Quaternion.identity));
            SlabWithHole(shell, 0f, cz, x1 - x0, d, CoolTop - 0.5f, 1f, CoolingHole);
            float hmid = (CoolTop + CoolBottom) / 2;
            WallWithHoles(shell, false, x0 - 0.5f, z0, z1, CoolBottom, CoolTop, 1f, new List<(float, float, float, float)>());
            WallWithHoles(shell, false, x1 + 0.5f, z0, z1, CoolBottom, CoolTop, 1f, new List<(float, float, float, float)>());
            WallWithHoles(shell, true, z1 + 0.5f, x0, x1, CoolBottom, CoolTop, 1f, new List<(float, float, float, float)>());
            WallWithHoles(shell, true, z0 - 0.5f, x0, x1, CoolBottom, CoolTop, 1f, new List<(float, float, float, float)> { (-2.5f, 2.5f, WalkY, WalkY + 4.6f) });
            Merged(root, "Chamber Shell", shell, A.Concrete, 4f, true, SurfaceKind.Concrete, 0.05f);

            // the curved cooling walls: huge slabs leaning about 15 degrees from vertical (a ~75 degree slope) for wall-running
            RBox(root, "Cooling Wall West", new Vector3(-30f, hmid + 1f, cz), new Vector3(1.2f, 46f, d - 4f), Quaternion.Euler(0f, 0f, 16f), A.ConcreteDark, 4f, true, SurfaceKind.Concrete, 0.01f);
            RBox(root, "Cooling Wall East", new Vector3(30f, hmid + 1f, cz), new Vector3(1.2f, 46f, d - 4f), Quaternion.Euler(0f, 0f, -16f), A.ConcreteDark, 4f, true, SurfaceKind.Concrete, 0.01f);
            for (int i = 0; i < 5; i++)    // ribs along the slabs
            {
                float zz = z0 + 8f + i * 12f;
                RBox(root, "Cooling Rib", new Vector3(-29.2f, hmid + 1f, zz), new Vector3(1.8f, 46f, 0.6f), Quaternion.Euler(0f, 0f, 16f), A.Rust, 2f, true, SurfaceKind.Metal, 0.05f);
                RBox(root, "Cooling Rib", new Vector3(29.2f, hmid + 1f, zz), new Vector3(1.8f, 46f, 0.6f), Quaternion.Euler(0f, 0f, -16f), A.Rust, 2f, true, SurfaceKind.Metal, 0.05f);
            }

            // suspended steel walkways, with leap-wide gaps
            var walk = new List<(Vector3, Vector3, Quaternion)>(); var rails = new List<(Vector3, Vector3, Quaternion)>();
            walk.Add((new Vector3(0f, WalkY - 0.15f, -14f), new Vector3(9f, 0.3f, 9f), Quaternion.identity));       // landing under the hatch
            float zc = -19.5f;
            while (zc > z0 + 4f)
            {
                float len = 7f + (float)rng.NextDouble() * 4f;
                walk.Add((new Vector3(0f, WalkY - 0.15f, zc - len / 2), new Vector3(3f, 0.3f, len), Quaternion.identity));
                if (rng.NextDouble() < 0.7) rails.Add((new Vector3(-1.4f, WalkY + 0.55f, zc - len / 2), new Vector3(0.08f, 0.08f, len), Quaternion.identity));
                if (rng.NextDouble() < 0.5) rails.Add((new Vector3(1.4f, WalkY + 0.55f, zc - len / 2), new Vector3(0.08f, 0.08f, len), Quaternion.identity));
                zc -= len + 5.5f;
            }
            walk.Add((new Vector3(0f, WalkY - 0.15f, z0 + 2.5f), new Vector3(7f, 0.3f, 5f), Quaternion.identity));   // the bulkhead landing
            // side branches
            foreach (float zz in new[] { -34f, -52f })
            {
                walk.Add((new Vector3(-9f, WalkY - 0.15f, zz), new Vector3(14f, 0.3f, 2.4f), Quaternion.identity));
                walk.Add((new Vector3(14f, WalkY - 0.15f, zz), new Vector3(12f, 0.3f, 2.4f), Quaternion.identity));
            }
            Merged(root, "Walkways", walk, A.Grate, 2f, true, SurfaceKind.MetalGrate, 0.1f);
            Merged(root, "Walkway Rails", rails, A.Rust, 2f, true, SurfaceKind.Metal, 0.08f);
            for (float zz = -16f; zz > z0; zz -= 12f)    // cables holding it up
                foreach (float sx in new[] { -1.4f, 1.4f }) Box(root, "Hanger", new Vector3(sx, (WalkY + CoolTop) / 2, zz), new Vector3(0.06f, WalkY - CoolTop, 0.06f), A.Steel, 1f, false);

            // floating cargo crates that tilt and sink after 1.5 seconds
            var crates = Group(root, "Floating Crates");
            for (int i = 0; i < 14; i++)
            {
                float cx = -22f + (i % 5) * 11f + (float)rng.NextDouble() * 3f, zz = -26f - (i / 5) * 14f + (float)rng.NextDouble() * 3f;
                float y = -24f - (float)rng.NextDouble() * 6f;
                var c = Box(crates, "Cargo Crate", new Vector3(cx, y, zz), new Vector3(3f, 1.5f, 3f), A.Beam, 1.5f, true, SurfaceKind.Wood, 0.03f);
                var sp = c.AddComponent<SinkingPlatform>();
                sp.delay = 1.5f; sp.sinkDepth = 6f;
                if (i % 3 == 0) Node(crates, new Vector3(cx, y + 1.1f, zz), LootTier.Rare);
            }
            for (int i = 0; i < 6; i++)    // a few fixed steel walkway stubs to push off
            {
                float cx = (i % 2 == 0 ? -1f : 1f) * (16f + (float)rng.NextDouble() * 4f), zz = -20f - i * 8f;
                Box(root, "Steel Stub", new Vector3(cx, -30f, zz), new Vector3(5f, 0.5f, 2.2f), A.Steel, 2f, true, SurfaceKind.Metal, 0.08f);
            }
            for (int i = 0; i < 6; i++) Node(root, new Vector3(-3f + (i % 3) * 3f, WalkY + 0.4f, -26f - i * 7.5f), LootTier.Scrap);

            // the water, and what lives in it
            var wb = new Bounds(new Vector3(0f, (WaterY + CoolBottom) / 2, cz), new Vector3(46f, WaterY - CoolBottom, d - 4f));
            Box(root, "Dark Water", new Vector3(0f, WaterY, cz), new Vector3(46f, 0.1f, d - 4f), A.Water, 4f, false);
            var wv = root.gameObject.AddComponent<WaterVolume>();
            wv.area = wb;
            var pred = new GameObject("Underwater Predator");
            pred.transform.SetParent(root, false);
            pred.transform.position = new Vector3(0f, WaterY - 5f, cz);
            pred.AddComponent<AquaticPredator>().water = wv;

            // the heavy bulkhead door to the deep shafts (needs the red keycard) and the shaft behind it
            var door = Box(root, "Bulkhead Door", new Vector3(0f, WalkY + 2.3f, z0 - 0.3f), new Vector3(5.2f, 4.6f, 1.2f), A.Hazard, 2f, true, SurfaceKind.Metal, 0.05f).AddComponent<SlidingDoor>();
            door.openOffset = new Vector3(0f, 4.8f, 0f); door.seconds = 3f;
            var reader = Box(root, "Keycard Reader", new Vector3(3.6f, WalkY + 1.3f, z0 + 0.15f), new Vector3(0.12f, 0.45f, 0.3f), A.Plastic, 1f);
            var lamp = Box(root, "Reader Light", new Vector3(3.6f, WalkY + 1.62f, z0 + 0.15f), new Vector3(0.1f, 0.06f, 0.3f), A.ExitRed, 1f, false);
            var kr = reader.AddComponent<KeycardReader>(); kr.door = door; kr.color = 2; kr.lamp = lamp.GetComponent<Renderer>();
            Text(root, "RED CARD", new Vector3(3.6f, WalkY + 1.95f, z0 + 0.33f), 0.07f, new Color(1f, 0.3f, 0.25f), Quaternion.LookRotation(Vector3.back));
            // vestibule behind the door and the shaft down
            var vest = new List<(Vector3, Vector3, Quaternion)>();
            SlabWithHole(vest, 0f, -77f, 10f, 10f, WalkY - 0.5f, 1f, new Rect(-2.3f, -79.3f, 4.6f, 4.6f));
            vest.Add((new Vector3(-5f, WalkY + 2.5f, -77f), new Vector3(1f, 5f, 10f), Quaternion.identity));
            vest.Add((new Vector3(5f, WalkY + 2.5f, -77f), new Vector3(1f, 5f, 10f), Quaternion.identity));
            vest.Add((new Vector3(0f, WalkY + 2.5f, -82f), new Vector3(10f, 5f, 1f), Quaternion.identity));
            vest.Add((new Vector3(0f, WalkY + 5.5f, -77f), new Vector3(10f, 1f, 10f), Quaternion.identity));
            Merged(root, "Vestibule", vest, A.ConcreteDark, 3f, true, SurfaceKind.Concrete, 0.05f);
            float sTop = WalkY, sBottom = ExcFloorY + 6.2f, sMid = (sTop + sBottom) / 2, sLen = sTop - sBottom;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                Box(root, "Shaft Wall", _shaftTop + new Vector3(dx * 2.45f, sMid - WalkY, dz * 2.45f), dx != 0 ? new Vector3(0.3f, sLen, 5.2f) : new Vector3(5.2f, sLen, 0.3f), A.Rock, 3f, true, SurfaceKind.Concrete, 0.1f);
            for (float y = sBottom + 1.5f; y < sTop - 0.4f; y += 1.6f)
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    Box(root, "Rung", _shaftTop + new Vector3(dx * 2.05f, y - WalkY, dz * 2.05f), dx != 0 ? new Vector3(0.2f, 0.1f, 1.8f) : new Vector3(1.8f, 0.1f, 0.2f), A.Metal, 1f, true, SurfaceKind.Metal, 0.05f);
            for (int i = 0; i < 3; i++)     // ropes hanging down the shaft: quick escapes upward
                Shape(root, "Shaft Rope", Shapes.Cylinder(6), A.Rope, _shaftTop + new Vector3(-1.2f + i * 1.2f, -(sLen / 2f), 1.2f), new Vector3(0.14f, sLen - 2f, 0.14f), null, true, SurfaceKind.Wood, 0.01f);
            AddZone(root, "Shaft Atmosphere", Zone.Cooling, new Bounds(_shaftTop + new Vector3(0f, -(sLen / 2f) + 2f, 0f), new Vector3(9f, sLen - 6f, 9f)),
                new Color(0.02f, 0.03f, 0.03f), 0.03f, new Color(0.07f, 0.08f, 0.09f), 0f, false, Sfx.CaveRumble(), 0.25f);

            DetailCooling(root, z0, z1);

            // signage
            Sign(root, "SECTOR 4\nCOOLING CHAMBER", new Vector3(0f, WalkY + 3.2f, z1 - 0.03f), Vector3.back, 0.28f, true);
            Sign(root, "DANGER\nDEEP WATER", new Vector3(-20f, WalkY - 1f, z1 - 0.03f), Vector3.back, 0.2f, false, new Color(1f, 0.6f, 0.2f));
            Sign(root, "BULKHEAD 5  >\nDEEP SHAFTS", new Vector3(0f, WalkY + 5.4f, z0 + 0.03f), Vector3.forward, 0.18f, true);
            Sign(root, "EXIT  ^\nATRIUM", new Vector3(0f, WalkY + 4f, z1 - 0.03f), Vector3.back, 0.16f, true);

            var sp2 = new GameObject("Cooling Spawn").transform; sp2.SetParent(root, false); sp2.position = new Vector3(0f, WalkY + 0.05f, -14f);
            _coolingSpawn = sp2;
            AddZone(root, "Cooling Atmosphere", Zone.Cooling, new Bounds(new Vector3(0f, (CoolTop + CoolBottom) / 2, cz), new Vector3(82f, 47f, d + 2f)),
                new Color(0.03f, 0.07f, 0.08f), 0.024f, new Color(0.1f, 0.15f, 0.16f), 0f, false, Sfx.Drip(), 0.22f);
        }
    }
}
