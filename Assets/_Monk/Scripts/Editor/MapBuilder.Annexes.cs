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
        private static readonly Dictionary<long, Material> _picMats = new Dictionary<long, Material>();

        /// <summary>A flat or glowing colour for the map pictures (cached so a picture does not spawn hundreds of materials).</summary>
        private static Material PicMat(Color c, float glow)
        {
            long key = ((long)Mathf.RoundToInt(c.r * 31f) << 20) | ((long)Mathf.RoundToInt(c.g * 31f) << 15) | ((long)Mathf.RoundToInt(c.b * 31f) << 10) | (long)Mathf.RoundToInt(glow * 4f);
            if (!_picMats.TryGetValue(key, out var m)) { m = glow > 0f ? Mats.Emissive(c, glow) : Tint(A.PaintWhite, c); _picMats[key] = m; }
            return m;
        }

        private static GameObject Spot(Transform parent, string name, Vector3 pos, Color c, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return go;
        }

        /// <summary>
        /// Two rooms north of the lobby. The Map Room: a framed picture of every map with a PLAY button under it.
        /// The Monster Room: live, animated exhibits of every monster, with their perks and weaknesses on the wall.
        /// </summary>
        private static void BuildAnnexes(Transform root)
        {
            var g = Group(root, "Annexes");
            const float top = 7f;   // ceiling inner face
            // shells: north wall z 45, west x -100, partition x -80, east x -36; inner faces are exactly at those values
            var shell = new List<(Vector3, Vector3, Quaternion)>();
            WallWithHoles(shell, true, 45.5f, -101f, -35f, OutY, top + 1f, 1f, new List<(float, float, float, float)>());
            WallWithHoles(shell, false, -100.5f, 20f, 46f, OutY, top + 1f, 1f, new List<(float, float, float, float)>());
            WallWithHoles(shell, false, -80.5f, 20f, 46f, OutY, top + 1f, 1f, new List<(float, float, float, float)>());
            WallWithHoles(shell, false, -35.5f, 20f, 46f, OutY, top + 1f, 1f, new List<(float, float, float, float)>());
            WallWithHoles(shell, true, 20.5f, -60f, -35f, OutY, top + 1f, 1f, new List<(float, float, float, float)>());   // south wall east of the lobby
            shell.Add((new Vector3(-68f, top + 0.5f, 33f), new Vector3(66f, 1f, 26f), Quaternion.identity));
            Merged(g, "Annex Shell", shell, A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Map Room Floor", new Vector3(-90.5f, OutY - 0.5f, 33f), new Vector3(19f, 1f, 26f), A.Planks, 2f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Monster Room Floor", new Vector3(-58f, OutY - 0.5f, 33f), new Vector3(44f, 1f, 26f), A.ConcreteDark, 3f, true, SurfaceKind.Concrete, 0.05f);

            BuildMapRoom(g);
            BuildMonsterRoom(g);
        }

        // ------------------------------------------------------------------ Map Room (x -100..-81, z 21..45)

        private static void BuildMapRoom(Transform parent)
        {
            var g = Group(parent, "Map Room");
            Sign(g, "MAP ROOM\nPICK A DESTINATION", new Vector3(-87f, OutY + 5.6f, 21.0f), Vector3.forward, 0.22f, true);
            Sign(g, "< LOBBY", new Vector3(-87f, OutY + 4.9f, 21.0f), Vector3.forward, 0.12f, false, new Color(1f, 0.8f, 0.3f));

            var maps = new (Zone zone, string title, string blurb, Vector3 origin, Vector3 facing)[]
            {
                (Zone.Outpost, "OUTPOST ZERO", "THE SAFE LOBBY\nSHOP, LOCKERS AND MONK.MAC", new Vector3(-96f, 3.6f, 45f), Vector3.back),
                (Zone.Atrium, "CENTRAL ATRIUM", "THE GENERATOR CORE\nCATWALKS AND OBSERVATION BOOTHS", new Vector3(-90.5f, 3.6f, 45f), Vector3.back),
                (Zone.Labs, "CONTAINMENT LABS", "KEYCARD DOORS AND VENT TUNNELS\nDONT MAKE A SOUND", new Vector3(-85f, 3.6f, 45f), Vector3.back),
                (Zone.Cooling, "COOLING CHAMBER", "FLOODED AND DARK\nSOMETHING SWIMS BELOW", new Vector3(-100f, 3.6f, 33f), Vector3.right),
                (Zone.Excavation, "EXCAVATION SHAFTS", "CRYSTAL CAVES AND A LONG FALL\nTHE DEEPEST LOOT", new Vector3(-81f, 3.6f, 33f), Vector3.left),
            };
            foreach (var m in maps)
            {
                Quaternion rot = Quaternion.LookRotation(-m.facing);
                Vector3 right = Vector3.Cross(Vector3.up, -m.facing).normalized;
                // frame, embedded in the wall
                Color fc = new Color(0.55f, 0.5f, 0.4f);
                foreach (var (dx, dy, w, h) in new[] { (0f, 1.3f, 3.7f, 0.2f), (0f, -1.3f, 3.7f, 0.2f), (-1.85f, 0f, 0.2f, 2.6f), (1.85f, 0f, 0.2f, 2.6f) })
                    RBox(g, "Map Frame", m.origin + right * dx + Vector3.up * dy, new Vector3(w, h, 0.2f), rot, Tint(A.Gold, fc), 1f, false);
                DrawMap(g, m.zone, m.origin, m.facing);
                Sign(g, m.title, m.origin + Vector3.up * 2.0f, m.facing, 0.17f, true);
                Text(g, m.blurb, m.origin + Vector3.down * 1.55f + m.facing * 0.06f, 0.075f, new Color(0.9f, 0.85f, 0.7f), rot);
                // play button
                Vector3 padPos = new Vector3(m.origin.x, OutY + 1.0f, m.origin.z) + m.facing * 0.55f;
                Box(g, "Play Plinth", new Vector3(m.origin.x, OutY + 0.4f, m.origin.z) + m.facing * 0.4f, new Vector3(1.0f, 0.8f, 0.5f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f).transform.rotation = rot;
                var pad = MakePad(g, "PLAY", padPos + Vector3.up * 0.0f + m.facing * 0.05f, m.facing, new Vector2(1.3f, 0.5f), new Color(0.35f, 0.9f, 0.45f));
                var mp = pad.gameObject.AddComponent<MapPlay>(); mp.pad = pad; mp.zone = m.zone;
            }

            // a hologram globe on a plinth in the middle of the room, for the vibe
            Box(g, "Globe Plinth", new Vector3(-90.5f, 0.5f, 31f), new Vector3(1.6f, 1f, 1.6f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            Shape(g, "Holo Globe", Shapes.Sphere(12, 8), Mats.Emissive(new Color(0.2f, 0.7f, 1f), 1.2f), new Vector3(-90.5f, 2.1f, 31f), Vector3.one * 1.3f);
            var ring = new GameObject("Holo Ring"); ring.transform.SetParent(g, false); ring.transform.position = new Vector3(-90.5f, 2.1f, 31f);
            for (int k = 0; k < 4; k++)
                Box(ring.transform, "Ring Bar", ring.transform.position + new Vector3(k % 2 == 0 ? (k == 0 ? -1f : 1f) : 0f, 0f, k % 2 == 1 ? (k == 1 ? -1f : 1f) : 0f), k % 2 == 0 ? new Vector3(0.06f, 0.06f, 2.06f) : new Vector3(2.06f, 0.06f, 0.06f), A.ExitBlue, 1f, false);
            var sp = ring.AddComponent<Spinner>(); sp.axis = new Vector3(0.3f, 1f, 0f); sp.degreesPerSecond = 40f;
            Text(g, "TOUCH PLAY UNDER A MAP", new Vector3(-90.5f, 3.4f, 30.2f), 0.1f, new Color(0.5f, 0.9f, 1f), Quaternion.identity);
            foreach (float bz in new[] { 27f, 35f })   // benches
            {
                Box(g, "Bench", new Vector3(-90.5f, 0.5f, bz), new Vector3(3.2f, 0.12f, 0.8f), A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
                Box(g, "Bench Leg", new Vector3(-91.9f, 0.25f, bz), new Vector3(0.1f, 0.5f, 0.7f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
                Box(g, "Bench Leg", new Vector3(-89.1f, 0.25f, bz), new Vector3(0.1f, 0.5f, 0.7f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            }
            Box(g, "Rug", new Vector3(-90.5f, 0.02f, 31f), new Vector3(10f, 0.04f, 10f), A.Plaid, 2f, false);
            foreach (float lx in new[] { -95f, -90.5f, -86f }) foreach (float lz in new[] { 26f, 38f })
                Box(g, "Ceiling Lamp", new Vector3(lx, OutY + 6.9f, lz), new Vector3(1.4f, 0.1f, 0.4f), A.PanelOn, 1f, false);
            Spot(g, "Map Room Light", new Vector3(-90.5f, 5.5f, 31f), new Color(1f, 0.85f, 0.65f), 1.6f, 22f);
        }

        /// <summary>A stylised picture of a map, drawn with flat and glowing boxes on the frame (3.4 x 2.4 m).</summary>
        private static void DrawMap(Transform g, Zone zone, Vector3 origin, Vector3 facing)
        {
            Quaternion rot = Quaternion.LookRotation(-facing);
            Vector3 right = Vector3.Cross(Vector3.up, -facing).normalized;
            void R(int layer, float dx, float dy, float w, float h, Color c, float glow = 0f, float tilt = 0f) =>
                RBox(g, "Map Art", origin + right * dx + Vector3.up * dy + facing * (0.045f + layer * 0.008f), new Vector3(w, h, 0.01f), rot * Quaternion.Euler(0f, 0f, tilt), PicMat(c, glow), 1f, false);
            Color grey = new Color(0.45f, 0.46f, 0.48f), dark = new Color(0.03f, 0.03f, 0.04f);
            switch (zone)
            {
                case Zone.Outpost:
                    R(0, 0, 0, 3.4f, 2.4f, new Color(0.96f, 0.5f, 0.28f)); R(0, 0, 0.8f, 3.4f, 0.8f, new Color(0.55f, 0.3f, 0.5f)); R(0, 0, 0.35f, 3.4f, 0.4f, new Color(0.95f, 0.65f, 0.35f));
                    R(1, 1.0f, 0.15f, 0.55f, 0.55f, new Color(1f, 0.9f, 0.45f), 1.5f);
                    R(1, -0.6f, -0.55f, 2.6f, 0.7f, new Color(0.22f, 0.3f, 0.2f)); R(1, 0.8f, -0.5f, 1.6f, 0.5f, new Color(0.26f, 0.34f, 0.2f)); R(1, 0, -0.95f, 3.4f, 0.5f, new Color(0.3f, 0.5f, 0.2f));
                    R(2, -0.5f, -0.2f, 1.4f, 0.7f, grey); R(3, -0.5f, -0.3f, 0.3f, 0.5f, dark); R(3, -0.95f, -0.05f, 0.25f, 0.12f, new Color(1f, 0.85f, 0.4f), 1f); R(3, -0.05f, -0.05f, 0.25f, 0.12f, new Color(1f, 0.85f, 0.4f), 1f);
                    R(2, 1.2f, -0.7f, 0.08f, 0.7f, grey); R(3, 1.4f, -0.5f, 0.35f, 0.2f, new Color(0.9f, 0.2f, 0.15f));
                    break;
                case Zone.Atrium:
                    R(0, 0, 0, 3.4f, 2.4f, new Color(0.04f, 0.06f, 0.07f));
                    foreach (var (dx, dy, w, h) in new[] { (0f, 0.95f, 2.0f, 0.1f), (0f, -0.95f, 2.0f, 0.1f), (-1f, 0f, 0.1f, 2.0f), (1f, 0f, 0.1f, 2.0f) }) R(1, dx, dy, w, h, new Color(0.3f, 0.42f, 0.42f));
                    R(2, 0, 0, 3.0f, 0.08f, grey); R(2, 0, 0, 0.08f, 2.2f, grey);
                    R(2, 0, 0, 0.55f, 1.7f, new Color(0.3f, 1f, 0.5f), 1.6f); R(3, 0, 0, 1.3f, 0.2f, new Color(0.3f, 1f, 0.5f), 1.2f);
                    foreach (var (dx, dy) in new[] { (-1.45f, 0.8f), (1.45f, 0.8f), (-1.45f, -0.8f), (1.45f, -0.8f) }) { R(2, dx, dy, 0.5f, 0.4f, new Color(0.5f, 0.5f, 0.55f)); R(3, dx, dy, 0.3f, 0.2f, new Color(0.5f, 0.85f, 1f), 1f); }
                    R(3, -0.5f, -1.05f, 0.14f, 0.14f, new Color(1f, 0.3f, 0.2f), 1.5f);
                    break;
                case Zone.Labs:
                    R(0, 0, 0, 3.4f, 2.4f, new Color(0.05f, 0.06f, 0.09f));
                    for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                    {
                        float cx = -1.1f + i * 1.1f, cy = -0.75f + j * 0.75f;
                        bool red = (i == 1 && j == 1) || (i == 2 && j == 2);
                        R(1, cx, cy, 0.8f, 0.5f, red ? new Color(0.7f, 0.12f, 0.1f) : new Color(0.2f, 0.26f, 0.32f), red ? 0.7f : 0f);
                        if (i < 2) R(1, cx + 0.55f, cy, 0.3f, 0.1f, grey);
                        if (j < 2) R(1, cx, cy + 0.375f, 0.1f, 0.25f, grey);
                    }
                    R(3, -0.55f, -0.75f, 1.1f, 0.05f, new Color(1f, 0.55f, 0.1f), 1f); R(3, 0.55f, 0.75f, 1.1f, 0.05f, new Color(1f, 0.55f, 0.1f), 1f);
                    R(3, -1.1f, 0.75f, 0.16f, 0.1f, new Color(1f, 0.9f, 0.3f), 1.4f); R(3, 1.4f, -0.75f, 0.14f, 0.14f, new Color(0.3f, 1f, 0.5f), 1.4f);
                    break;
                case Zone.Cooling:
                    R(0, 0, 0, 3.4f, 2.4f, new Color(0.02f, 0.1f, 0.18f)); R(1, 0, -0.55f, 3.4f, 1.3f, new Color(0.05f, 0.35f, 0.55f), 0.4f);
                    R(2, 0, 0.1f, 3.4f, 0.05f, new Color(0.6f, 0.95f, 1f), 1.2f);
                    R(2, -1.2f, 0.6f, 0.14f, 1.2f, grey); R(2, 1.0f, 0.6f, 0.14f, 1.2f, grey); R(2, -0.6f, 0.3f, 1.0f, 0.1f, new Color(0.5f, 0.35f, 0.2f)); R(2, 0.3f, 0.3f, 1.0f, 0.1f, new Color(0.5f, 0.35f, 0.2f));
                    R(2, 1.4f, -0.55f, 0.35f, 0.7f, new Color(0.7f, 0.1f, 0.1f), 0.5f);
                    for (int k = 0; k < 7; k++) R(2, -1.2f + k * 0.34f, -0.7f + (k % 2) * 0.18f, 0.4f, 0.2f, new Color(0.02f, 0.05f, 0.08f), 0f, k % 2 == 0 ? 15f : -15f);
                    R(3, -1.25f, -0.62f, 0.07f, 0.07f, Color.white, 2f); R(3, -1.1f, -0.62f, 0.07f, 0.07f, Color.white, 2f);
                    break;
                default:    // Excavation
                    R(0, 0, 0, 3.4f, 2.4f, new Color(0.1f, 0.07f, 0.05f));
                    R(1, -1.3f, 0, 1.2f, 2.4f, new Color(0.26f, 0.2f, 0.18f)); R(1, 1.3f, 0, 1.2f, 2.4f, new Color(0.26f, 0.2f, 0.18f)); R(1, 0, 0, 1.0f, 2.4f, new Color(0.01f, 0.01f, 0.02f));
                    for (int k = 0; k < 7; k++) R(2, 0, -1.05f + k * 0.35f, 1.0f, 0.05f, grey);
                    R(2, -0.4f, 0, 0.05f, 2.4f, grey); R(2, 0.4f, 0, 0.05f, 2.4f, grey);
                    R(3, -1.15f, -0.6f, 0.22f, 0.45f, new Color(1f, 0.3f, 0.8f), 1.6f, 20f); R(3, 1.15f, 0.3f, 0.22f, 0.5f, new Color(0.3f, 0.9f, 1f), 1.6f, -15f); R(3, -1.3f, 0.55f, 0.2f, 0.4f, new Color(1f, 0.75f, 0.2f), 1.6f, 10f);
                    R(3, 0, 1.12f, 3.4f, 0.1f, new Color(0.95f, 0.75f, 0.1f));
                    break;
            }
        }

        // ------------------------------------------------------------------ Monster Room (x -80..-36, z 21..45)

        private static void BuildMonsterRoom(Transform parent)
        {
            var g = Group(parent, "Monster Room");
            Sign(g, "MONSTER ROOM\nKNOW YOUR ENEMY", new Vector3(-75f, OutY + 5.6f, 21.0f), Vector3.forward, 0.22f, true, new Color(1f, 0.35f, 0.25f));
            Sign(g, "< LOBBY", new Vector3(-75f, OutY + 4.9f, 21.0f), Vector3.forward, 0.12f, false, new Color(1f, 0.8f, 0.3f));

            var bays = new (MonsterShowcase.Kind kind, float x, string name, string perks, string weak, Color light)[]
            {
                (MonsterShowcase.Kind.Stalker, -70f, "THE STALKER",
                    "+ HEARS FOOTSTEPS AND HAND SLAPS\n+ LISTENS TO YOUR REAL MIC\n+ CLAWS REACH OUT OF VENTS\n+ SPRINTS WHEN IT SEES YOU",
                    "- LOSES YOU IF YOU STAY QUIET\n- SLOW WHILE IT PATROLS\n- ONLY SEES 16 M AHEAD", new Color(1f, 0.3f, 0.2f)),
                (MonsterShowcase.Kind.Predator, -55f, "THE DEEP PREDATOR",
                    "+ FAST AND SILENT IN THE WATER\n+ STRIKES TOWARD ANY SPLASH\n+ LONG BODY SWEEPS A WIDE AREA",
                    "- STAYS IN THE FLOODED CHAMBER\n- STAY OFF THE WATER AND LIVE", new Color(0.3f, 0.9f, 1f)),
                (MonsterShowcase.Kind.Mutant, -40f, "THE INFECTED",
                    "+ SPREADS BY A SINGLE TOUCH\n+ MOVES FAST ON ALL FOURS\n+ EVERY CATCH JOINS ITS PACK",
                    "- GLOWS: EASY TO SEE IN THE DARK\n- STARTS ALONE", new Color(0.3f, 1f, 0.4f)),
            };
            foreach (var b in bays)
            {
                Box(g, "Pedestal", new Vector3(b.x, OutY + 0.15f, 36f), new Vector3(8f, 0.3f, 10f), A.Steel, 2f, true, SurfaceKind.Metal, 0.05f);
                foreach (float ez in new[] { 31.05f, 40.95f }) Box(g, "Hazard Edge", new Vector3(b.x, OutY + 0.31f, ez), new Vector3(8f, 0.02f, 0.2f), A.Hazard, 2f, false);
                // safety rail in front of the pedestal
                for (int i = 0; i <= 4; i++) Box(g, "Rail Post", new Vector3(b.x - 4f + i * 2f, OutY + 0.5f, 30.4f), new Vector3(0.1f, 1f, 0.1f), A.Rust, 1f, true, SurfaceKind.Metal, 0.05f);
                Box(g, "Rail", new Vector3(b.x, OutY + 1.0f, 30.4f), new Vector3(8f, 0.08f, 0.08f), A.Rust, 1f, false);

                // the live exhibit
                var go = new GameObject(b.name + " Exhibit");
                go.transform.SetParent(g, false);
                go.transform.position = new Vector3(b.x, OutY + 0.3f, b.kind == MonsterShowcase.Kind.Predator ? 32f : 36f);
                if (b.kind == MonsterShowcase.Kind.Predator) go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                if (b.kind == MonsterShowcase.Kind.Mutant) go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                var sc = go.AddComponent<MonsterShowcase>();
                sc.kind = b.kind; sc.scale = b.kind == MonsterShowcase.Kind.Stalker ? 0.6f : 1f;

                // the "next move" button and the label of what it is doing
                Box(g, "Button Post", new Vector3(b.x, OutY + 0.5f, 29.85f), new Vector3(0.6f, 1f, 0.3f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
                sc.nextPad = MakePad(g, "NEXT MOVE", new Vector3(b.x, OutY + 1.0f, 29.66f), Vector3.back, new Vector2(1.4f, 0.5f), b.light);
                sc.mode = Text(g, "NOW: ", new Vector3(b.x, OutY + 1.65f, 29.62f), 0.11f, b.light, Quaternion.identity);

                // the wall: name, perks, weaknesses
                Sign(g, b.name, new Vector3(b.x, OutY + 6.0f, 45f), Vector3.back, 0.24f, true, b.light);
                Sign(g, "PERKS\n" + b.perks, new Vector3(b.x - 3.4f, OutY + 3.5f, 45f), Vector3.back, 0.1f, false, new Color(0.45f, 1f, 0.5f));
                Sign(g, "WEAKNESSES\n" + b.weak, new Vector3(b.x + 3.4f, OutY + 3.5f, 45f), Vector3.back, 0.1f, false, new Color(1f, 0.45f, 0.35f));
                Spot(g, b.name + " Light", new Vector3(b.x, OutY + 6f, 36f), b.light, 2.2f, 14f);
                Box(g, "Ceiling Lamp", new Vector3(b.x, OutY + 6.9f, 36f), new Vector3(2.4f, 0.1f, 0.4f), A.PanelOn, 1f, false);
            }
            Sign(g, "SURVIVAL TIPS\nWALK SOFTLY: THEY HEAR EVERYTHING\nYOUR REAL MIC IS A NOISE TOO\nBREAK THE LINE OF SIGHT AND HIDE", new Vector3(-36f, OutY + 3.5f, 25f), Vector3.left, 0.13f, false, new Color(1f, 0.85f, 0.4f));
        }
    }
}
