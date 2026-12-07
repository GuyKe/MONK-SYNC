using System.Collections.Generic;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private static readonly Color Warm = new Color(1f, 0.82f, 0.5f);
        private static readonly Quaternion FaceNorth = Quaternion.LookRotation(Vector3.forward);     // readable from -Z (viewer in the room looking +Z at a north wall)
        private static readonly Quaternion FaceSouth = Quaternion.LookRotation(Vector3.back);        // readable from +Z (south wall)
        private static readonly Quaternion FaceEast = Quaternion.LookRotation(Vector3.right);        // readable from -X (east wall)
        private static readonly Quaternion FaceWest = Quaternion.LookRotation(Vector3.left);         // readable from +X (west wall)

        /// <summary>
        /// The safe complex: Maintenance Breakroom (x -9..9, z -7..7, 3.2 m), Vertical Practice Gym (x -24..-10), a small collectibles room (x -34..-25),
        /// and a reinforced window in the shared north wall that looks onto the courtyard.
        /// </summary>
        private static void BuildSafeComplex(Transform root)
        {
            var g = Group(root, "Safe Complex");
            var none = new List<(float, float, float, float)>();

            // ---------------- shells
            var wood = new List<(Vector3, Vector3, Quaternion)>();
            WallWithHoles(wood, true, 7.25f, -10f, 10f, 0f, 3.7f, 0.5f, new List<(float, float, float, float)> { (-7f, -2f, 0.9f, 2.7f) });        // north (window)
            WallWithHoles(wood, true, -7.5f, -10f, 10f, 0f, 3.7f, 1f, none);                                                                     // south
            WallWithHoles(wood, false, 9.5f, -7f, 7f, 0f, 3.7f, 1f, new List<(float, float, float, float)> { (-4f, -2f, 0f, 2.6f) });            // east (elevator)
            WallWithHoles(wood, false, -9.5f, -7f, 7f, 0f, 3.7f, 1f, new List<(float, float, float, float)> { (-1.5f, 1.5f, 0f, 2.6f) });        // west (to the gym)
            Merged(g, "Breakroom Walls", wood, A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Breakroom Ceiling", new Vector3(0f, 3.45f, -0.25f), new Vector3(20f, 0.5f, 15.5f), A.Ceiling, 4f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Breakroom Carpet", new Vector3(0.5f, -0.5f, -0.25f), new Vector3(19f, 1f, 15.5f), A.Carpet, 2f, true, SurfaceKind.Carpet, 0.01f);

            var gym = new List<(Vector3, Vector3, Quaternion)>();
            WallWithHoles(gym, true, 7.25f, -25f, -10f, 0f, 8f, 0.5f, none);
            WallWithHoles(gym, true, -7.5f, -25f, -10f, 0f, 8f, 1f, none);
            WallWithHoles(gym, false, -24.5f, -7f, 7f, 0f, 8f, 1f, new List<(float, float, float, float)> { (-1.5f, 1.5f, 0f, 2.6f) });
            // the gym is taller than the breakroom: close its east side above the breakroom roof
            gym.Add((new Vector3(-9.5f, 5.85f, -0.25f), new Vector3(1f, 4.3f, 15.5f), Quaternion.identity));
            Merged(g, "Gym Walls", gym, A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Gym Ceiling", new Vector3(-17.5f, 7.75f, -0.25f), new Vector3(15f, 0.5f, 15.5f), A.ConcreteDark, 4f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Gym Floor", new Vector3(-17f, -0.5f, -0.25f), new Vector3(16f, 1f, 15.5f), A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);

            var col = new List<(Vector3, Vector3, Quaternion)>();
            WallWithHoles(col, true, 5.5f, -35f, -24f, 0f, 3.5f, 1f, none);
            WallWithHoles(col, true, -5.5f, -35f, -24f, 0f, 3.5f, 1f, none);
            WallWithHoles(col, false, -34.5f, -5f, 5f, 0f, 3.5f, 1f, none);
            Merged(g, "Collectibles Room Walls", col, A.MetalPanel, 2f, true, SurfaceKind.Metal, 0.05f);
            Box(g, "Collectibles Ceiling", new Vector3(-29.5f, 3.25f, 0f), new Vector3(11f, 0.5f, 11f), A.MetalPanel, 2f, true, SurfaceKind.Metal, 0.05f);
            Box(g, "Collectibles Carpet", new Vector3(-29.5f, -0.5f, 0f), new Vector3(11f, 1f, 11f), A.Carpet, 2f, true, SurfaceKind.Carpet, 0.01f);

            // ---------------- the window to the void
            Box(g, "Observation Glass", new Vector3(-4.5f, 1.8f, 7.6f), new Vector3(5f, 1.8f, 0.08f), A.Glass, 1f, true, SurfaceKind.Glass, 0.02f);
            foreach (float y in new[] { 0.88f, 2.72f }) Box(g, "Window Frame", new Vector3(-4.5f, y, 7.5f), new Vector3(5.2f, 0.08f, 1f), A.Steel, 1f, false);
            foreach (float x in new[] { -7.04f, -1.96f }) Box(g, "Window Frame", new Vector3(x, 1.8f, 7.5f), new Vector3(0.08f, 1.9f, 1f), A.Steel, 1f, false);
            foreach (float x in new[] { -6.2f, -5.4f, -4.6f, -3.8f, -3.0f }) Box(g, "Glass Wire", new Vector3(x, 1.8f, 7.6f), new Vector3(0.015f, 1.8f, 0.09f), A.Steel, 1f, false);
            Sign(g, "OBSERVATION  -  DO NOT TAP THE GLASS", new Vector3(-4.5f, 0.45f, 7.0f), Vector3.back, 0.07f, false, new Color(1f, 0.85f, 0.5f));

            BuildBreakroom(g);
            BuildGym(g);
            BuildCollectiblesRoom(g);
        }

        // ============================================================================================ breakroom

        private static void BuildBreakroom(Transform g)
        {
            var b = Group(g, "Breakroom");
            // warm tungsten bulbs that waver, in the ceiling
            foreach (var p in new[] { new Vector3(-5f, 0f, -3f), new Vector3(3f, 0f, -3f), new Vector3(-4f, 0f, 3.5f), new Vector3(4f, 0f, 3.5f) })
            {
                var bulb = Box(b, "Tungsten Bulb", new Vector3(p.x, 3.12f, p.z), new Vector3(0.3f, 0.08f, 0.3f), A.TungstenBulb, 1f, false);
                var lamp = Spot(b, "Tungsten Light", new Vector3(p.x, 2.8f, p.z), new Color(1f, 0.68f, 0.34f), 1.7f, 9f);
                var f = lamp.AddComponent<LampFlicker>(); f.lamp = lamp.GetComponent<Light>(); f.bulb = bulb.GetComponent<Renderer>(); f.baseIntensity = 1.7f; f.wobble = 0.12f;
            }

            // wall clock frozen at 3:33, second hand ticking backwards
            {
                var clock = new GameObject("Wall Clock"); clock.transform.SetParent(b, false); clock.transform.position = new Vector3(0f, 2.5f, 6.96f);
                Shape(clock.transform, "Face", Shapes.Cylinder(20), A.PaintWhite, clock.transform.position, new Vector3(0.5f, 0.04f, 0.5f), new Vector3(90f, 0f, 0f));
                Shape(clock.transform, "Rim", Shapes.Cylinder(20), A.Rust, clock.transform.position + new Vector3(0f, 0f, 0.012f), new Vector3(0.56f, 0.04f, 0.56f), new Vector3(90f, 0f, 0f));
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f * Mathf.Deg2Rad;
                    Box(clock.transform, "Tick", clock.transform.position + new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * 0.21f + Vector3.back * 0.03f, new Vector3(0.015f, 0.04f, 0.01f), A.Screen, 1f, false).transform.rotation = Quaternion.Euler(0f, 0f, -i * 30f);
                }
                Transform Hand(string n, float len, float w, Material m, float z)
                {
                    var pivot = new GameObject(n).transform; pivot.SetParent(clock.transform, false); pivot.position = clock.transform.position + new Vector3(0f, 0f, z);
                    var bx = Box(pivot, n + " Bar", pivot.position + new Vector3(0f, len * 0.5f, 0f), new Vector3(w, len, 0.01f), m, 1f, false);
                    return pivot;
                }
                var wc = clock.AddComponent<WallClock>();
                wc.hourHand = Hand("Hour Hand", 0.12f, 0.02f, A.Screen, -0.03f);
                wc.minuteHand = Hand("Minute Hand", 0.18f, 0.014f, A.Screen, -0.035f);
                wc.secondHand = Hand("Second Hand", 0.2f, 0.006f, A.ExitRed, -0.04f);
            }

            // corkboard
            {
                Box(b, "Corkboard", new Vector3(4.6f, 1.75f, 6.97f), new Vector3(2.2f, 1.2f, 0.05f), Tint(A.Planks, new Color(0.85f, 0.62f, 0.4f)), 1f, false);
                Box(b, "Corkboard Frame", new Vector3(4.6f, 1.75f, 6.99f), new Vector3(2.3f, 1.3f, 0.03f), A.Rust, 1f, false);
                var notes = new[] { ("NO SMOKING\n(OR BREATHING)", -0.7f, 0.25f), ("LOST: 1 STAPLER\nREWARD: ???", 0.1f, 0.3f), ("SHIFT 3:33\nTHEY ARE LATE", 0.75f, 0.2f), ("DO NOT USE\nTHE ELEVATOR", -0.4f, -0.25f), ("HAVE YOU SEEN\nTHE WINDOW?", 0.5f, -0.25f) };
                foreach (var n in notes)
                {
                    Box(b, "Note", new Vector3(4.6f + n.Item2, 1.75f + n.Item3, 6.94f), new Vector3(0.5f, 0.32f, 0.01f), A.PaintWhite, 1f, false);
                    Text(b, n.Item1, new Vector3(4.6f + n.Item2, 1.75f + n.Item3, 6.925f), 0.03f, new Color(0.15f, 0.12f, 0.1f), FaceNorth);
                }
            }

            BuildSwitchboard(b);

            // vending machine (west wall): humming, warm orange glow, snacks with misspelled labels
            {
                float x = -8.55f, z = -5f;
                Box(b, "Vending Machine", new Vector3(x, 0.95f, z), new Vector3(0.9f, 1.9f, 1.1f), A.VendingBody, 1f, true, SurfaceKind.Metal, 0.05f);
                Box(b, "Vending Glow", new Vector3(-8.095f, 1.15f, z), new Vector3(0.02f, 1.2f, 0.8f), A.VendingGlow, 1f, false);
                Box(b, "Vending Slot", new Vector3(-8.1f, 0.35f, z), new Vector3(0.04f, 0.18f, 0.5f), A.Screen, 1f, false);
                string[] labels = { "CHPIS", "SNAKCS", "(NO LABEL)", "SODDA", "CANDDY" };
                var rng = new System.Random(5);
                for (int row = 0; row < 5; row++)
                {
                    float y = 0.78f + row * 0.22f + 0.1f;
                    for (int i = 0; i < 4; i++)
                        Box(b, "Snack", new Vector3(-8.13f, y, z - 0.3f + i * 0.2f), new Vector3(0.03f, 0.13f, 0.13f), Tint(A.Plastic, Color.HSVToRGB((float)rng.NextDouble(), 0.4f, 0.85f)), 1f, false);
                    Text(b, labels[row], new Vector3(-8.085f, y - 0.1f, z), 0.025f, new Color(0.15f, 0.08f, 0.04f), FaceWest);
                }
                Text(b, "DRNIKS", new Vector3(-8.095f, 1.93f, z), 0.07f, new Color(1f, 0.95f, 0.8f), FaceWest);
                var lamp = Spot(b, "Vending Light", new Vector3(-7.4f, 1.4f, z), new Color(1f, 0.55f, 0.2f), 2.2f, 7f);
                var f = lamp.AddComponent<LampFlicker>(); f.lamp = lamp.GetComponent<Light>(); f.baseIntensity = 2.2f; f.wobble = 0.25f; f.stutterChance = 0.05f;
                var hum = new GameObject("Vending Hum"); hum.transform.SetParent(b, false); hum.transform.position = new Vector3(x, 1f, z);
                var hs = hum.AddComponent<HumSource>(); hs.kind = HumSource.Kind.Vending; hs.volume = 0.55f; hs.range = 10f;
            }

            // counter with a radio (static) and a fridge (hum), west wall north
            {
                Box(b, "Counter", new Vector3(-8.65f, 0.45f, 3.2f), new Vector3(0.7f, 0.9f, 2.4f), A.WoodPanel, 1f, true, SurfaceKind.Wood, 0.03f);
                Box(b, "Radio", new Vector3(-8.6f, 1.0f, 3.2f), new Vector3(0.22f, 0.2f, 0.4f), A.Plastic, 1f, false);
                Box(b, "Radio Dial", new Vector3(-8.49f, 1.02f, 3.2f), new Vector3(0.02f, 0.08f, 0.2f), A.TungstenBulb, 1f, false);
                var radio = new GameObject("Radio Static"); radio.transform.SetParent(b, false); radio.transform.position = new Vector3(-8.6f, 1f, 3.2f);
                var rs = radio.AddComponent<HumSource>(); rs.kind = HumSource.Kind.RadioStatic; rs.volume = 0.18f; rs.range = 7f;
                Box(b, "Fridge", new Vector3(-8.55f, 0.55f, 5.9f), new Vector3(0.9f, 1.1f, 0.9f), A.PaintWhite, 1f, true, SurfaceKind.Metal, 0.05f);
                var fr = new GameObject("Fridge Hum"); fr.transform.SetParent(b, false); fr.transform.position = new Vector3(-8.55f, 0.6f, 5.9f);
                var fh = fr.AddComponent<HumSource>(); fh.kind = HumSource.Kind.Fridge; fh.volume = 0.45f; fh.range = 9f;
                Text(b, "MAINTENANCE\nBREAKROOM", new Vector3(-8.99f, 2.6f, 0f), 0.14f, Warm, FaceWest);
                Sign(b, "GYM  >>>", new Vector3(-9f, 2.95f, 0f), Vector3.right, 0.1f, false, new Color(1f, 0.8f, 0.4f));
            }

            // folding chairs and a table
            {
                var parts = new List<(Vector3, Vector3, Quaternion)>();
                void Chair(Vector3 p, float yaw)
                {
                    var q = Quaternion.Euler(0f, yaw, 0f);
                    void Add(Vector3 local, Vector3 size) => parts.Add((p + q * local, size, q));
                    Add(new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.04f, 0.42f));
                    Add(new Vector3(0f, 0.7f, -0.2f), new Vector3(0.42f, 0.34f, 0.03f));
                    foreach (float sx in new[] { -0.18f, 0.18f }) foreach (float sz in new[] { -0.18f, 0.18f }) Add(new Vector3(sx, 0.225f, sz), new Vector3(0.03f, 0.45f, 0.03f));
                }
                Chair(new Vector3(3.2f, 0f, 1.2f), 110f); Chair(new Vector3(4.8f, 0f, 1.0f), -80f); Chair(new Vector3(4.0f, 0f, 3.0f), 190f); Chair(new Vector3(-2f, 0f, 0.5f), 40f); Chair(new Vector3(-6f, 0f, -1.5f), 85f);
                Merged(b, "Folding Chairs", parts, A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
                var table = new List<(Vector3, Vector3, Quaternion)> { (new Vector3(4f, 0.74f, 2f), new Vector3(1.7f, 0.05f, 0.9f), Quaternion.identity) };
                foreach (float sx in new[] { -0.75f, 0.75f }) foreach (float sz in new[] { -0.38f, 0.38f }) table.Add((new Vector3(4f + sx, 0.36f, 2f + sz), new Vector3(0.05f, 0.72f, 0.05f), Quaternion.identity));
                Merged(b, "Table", table, A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
                Box(b, "Mug", new Vector3(3.6f, 0.82f, 2f), new Vector3(0.08f, 0.1f, 0.08f), A.PaintWhite, 1f, false);
            }

            BuildComputerDesk(b, new Vector3(7.5f, 0f, 4.5f), false);       // the MONK.MAC computer from the first map
            BuildVhsCorner(b);
            BuildLockerWall(b);
            // dark, empty rug in the middle: the only carpet pattern
            Box(b, "Rug", new Vector3(-1f, 0.012f, -1.5f), new Vector3(4f, 0.02f, 3f), Tint(A.Carpet, new Color(0.45f, 0.5f, 0.55f)), 1f, false);
        }

        /// <summary>The analog switchboard on the north wall: three levers (voice chat, VHS filter, AI difficulty) and four dials for the private room code.</summary>
        private static void BuildSwitchboard(Transform b)
        {
            float cx = 7.35f;
            Box(b, "Breaker Box", new Vector3(cx, 1.65f, 6.9f), new Vector3(2.1f, 2.0f, 0.2f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            Box(b, "Breaker Face", new Vector3(cx, 1.65f, 6.795f), new Vector3(2.0f, 1.9f, 0.02f), Tint(A.Steel, new Color(0.55f, 0.58f, 0.52f)), 1f, false);
            Text(b, "MAIN BREAKER", new Vector3(cx, 2.5f, 6.78f), 0.07f, new Color(0.2f, 0.12f, 0.08f), FaceNorth);
            var settings = new[] { SettingsLever.Setting.VoiceChat, SettingsLever.Setting.VhsFilter, SettingsLever.Setting.AiDifficulty };
            for (int i = 0; i < 3; i++)
            {
                float x = cx - 0.65f + i * 0.65f;
                var baseGo = Box(b, "Lever", new Vector3(x, 1.95f, 6.7f), new Vector3(0.3f, 0.6f, 0.18f), A.Rust, 1f, true, SurfaceKind.Metal, 0.05f);
                var pivot = new GameObject("Lever Pivot").transform; pivot.SetParent(baseGo.transform, false); pivot.position = new Vector3(x, 1.95f, 6.6f);
                Box(pivot, "Lever Arm", new Vector3(x, 1.95f, 6.6f) + new Vector3(0f, 0.17f, 0f), new Vector3(0.05f, 0.34f, 0.05f), A.Steel, 1f, false);
                Shape(pivot, "Lever Knob", Shapes.Sphere(), A.ExitRed, new Vector3(x, 1.95f + 0.36f, 6.6f), Vector3.one * 0.11f);
                var lever = baseGo.AddComponent<Lever>();
                lever.handle = pivot; lever.states = i == 2 ? 3 : 2; lever.angles = i == 2 ? new[] { -40f, 0f, 40f } : new[] { -35f, 35f };
                var sl = baseGo.AddComponent<SettingsLever>();
                sl.setting = settings[i]; sl.lever = lever;
                sl.label = Text(b, "", new Vector3(x, 1.52f, 6.78f), 0.04f, new Color(0.15f, 0.1f, 0.06f), FaceNorth);
            }
            // room code dials
            Text(b, "PRIVATE ROOM CODE", new Vector3(cx, 1.22f, 6.78f), 0.035f, new Color(0.2f, 0.12f, 0.08f), FaceNorth);
            var display = Text(b, "0000", new Vector3(cx, 0.78f, 6.78f), 0.1f, new Color(1f, 0.55f, 0.15f), FaceNorth);
            for (int i = 0; i < 4; i++)
            {
                float x = cx - 0.75f + i * 0.5f;
                var knob = new GameObject("Code Knob " + i); knob.transform.SetParent(b, false); knob.transform.position = new Vector3(x, 1.0f, 6.7f);
                Shape(knob.transform, "Knob", Shapes.Cylinder(10), A.Plastic, knob.transform.position, new Vector3(0.22f, 0.1f, 0.22f), new Vector3(90f, 0f, 0f));
                Box(knob.transform, "Pointer", knob.transform.position + new Vector3(0f, 0.08f, -0.05f), new Vector3(0.025f, 0.1f, 0.02f), A.ExitRed, 1f, false);
                var bc = knob.AddComponent<BoxCollider>(); bc.size = new Vector3(0.26f, 0.26f, 0.15f);
                var ck = knob.AddComponent<CodeKnob>(); ck.index = i; ck.display = display;
            }
        }

        /// <summary>CRT TV and VCR on the south wall, with a rack of VHS tapes to slap in: the level select.</summary>
        private static void BuildVhsCorner(Transform b)
        {
            float z = -6.55f;
            Box(b, "TV Stand", new Vector3(-5f, 0.25f, z), new Vector3(2.6f, 0.5f, 0.8f), A.WoodPanel, 1f, true, SurfaceKind.Wood, 0.03f);
            Box(b, "CRT Body", new Vector3(-5.6f, 0.95f, z), new Vector3(1.1f, 0.9f, 0.9f), Tint(A.Plastic, new Color(0.25f, 0.24f, 0.22f)), 1f, true, SurfaceKind.Metal, 0.05f);
            Box(b, "CRT Bezel", new Vector3(-5.6f, 0.95f, -6.1f), new Vector3(0.96f, 0.76f, 0.04f), A.Screen, 1f, false);
            var scr = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(scr.GetComponent<Collider>());
            scr.name = "CRT Screen"; scr.transform.SetParent(b, false);
            scr.transform.SetPositionAndRotation(new Vector3(-5.6f, 0.97f, -6.075f), Quaternion.LookRotation(Vector3.back));
            scr.transform.localScale = new Vector3(0.78f, 0.6f, 1f);
            var smat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture")) { color = Color.white };
            var sr = scr.GetComponent<MeshRenderer>(); sr.sharedMaterial = smat; sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Box(b, "CRT Knob", new Vector3(-5.6f + 0.42f, 0.55f, -6.08f), new Vector3(0.08f, 0.08f, 0.04f), A.Steel, 1f, false);
            var glow = Spot(b, "CRT Glow", new Vector3(-5.6f, 1.0f, -5.4f), new Color(0.6f, 0.85f, 1f), 0.5f, 3.5f);
            Box(b, "VCR", new Vector3(-4.4f, 0.56f, z), new Vector3(0.7f, 0.12f, 0.5f), Tint(A.Plastic, new Color(0.15f, 0.15f, 0.16f)), 1f, false);
            Box(b, "VCR Slot", new Vector3(-4.4f, 0.58f, -6.295f), new Vector3(0.4f, 0.03f, 0.02f), A.Screen, 1f, false);
            var slot = new GameObject("Tape Slot").transform; slot.SetParent(b, false); slot.position = new Vector3(-4.4f, 0.64f, -6.5f); slot.rotation = Quaternion.Euler(90f, 0f, 0f);

            // tape rack: two shelves of five (one tape per map)
            foreach (float y in new[] { 1.45f, 1.95f }) Box(b, "Tape Shelf", new Vector3(-7.7f, y, -6.78f), new Vector3(2.1f, 0.05f, 0.4f), A.WoodPanel, 1f, true, SurfaceKind.Wood, 0.03f);
            var deck = b.gameObject.AddComponent<VhsDeck>();
            string[] titles = { "COURTYARD", "HOTEL HALL", "RED HOUSE", "NIGHT HILL", "PICKET HILLS", "STAIRWELL", "FOGGY CITY", "BLUEBELLS", "MONOLITH", "TUBE WORLD" };
            var tapes = new VhsTape[10];
            for (int i = 0; i < 10; i++)
            {
                float y = i < 5 ? 1.45f : 1.95f; float x = -8.4f + (i % 5) * 0.4f;
                var pos = new Vector3(x, y + 0.025f + 0.05f, -6.74f);
                var tape = Box(b, "VHS Tape " + titles[i], pos, new Vector3(0.19f, 0.1f, 0.03f), Tint(A.Plastic, Color.HSVToRGB(i / 10f, 0.25f, 0.2f)), 1f, true, SurfaceKind.Crate, 0.05f);
                Box(tape.transform, "Tape Label", pos + new Vector3(0f, 0f, 0.017f), new Vector3(0.17f, 0.07f, 0.004f), A.PaintWhite, 1f, false);
                Text(tape.transform, titles[i], pos + new Vector3(0f, 0f, 0.021f), Mathf.Min(0.02f, 0.15f / (titles[i].Length * 0.86f)), new Color(0.1f, 0.05f, 0.05f), FaceSouth);
                var vt = tape.AddComponent<VhsTape>(); vt.deck = deck; vt.index = i; vt.title = titles[i]; vt.shelfPos = pos; vt.shelfRot = tape.transform.rotation;
                tapes[i] = vt;
            }
            deck.tapes = tapes; deck.slot = slot; deck.screen = sr;
            deck.caption = Text(b, "", new Vector3(-5.0f, 1.65f, -6.96f), 0.07f, new Color(0.7f, 1f, 0.8f), FaceSouth);
            _vhs = deck;
            Text(b, "SLAP A TAPE TO CHOOSE A LEVEL", new Vector3(-6.2f, 2.5f, -6.96f), 0.07f, Warm, FaceSouth);
        }

        /// <summary>Lockers, wardrobe, fur terminal and mirror: the cosmetics corner.</summary>
        private static void BuildLockerWall(Transform b)
        {
            for (int i = 0; i < 6; i++)
                Box(b, "Locker", new Vector3(0.7f + i * 0.78f, 1.1f, -6.74f), new Vector3(0.74f, 2.2f, 0.5f), i % 2 == 0 ? A.Steel : A.Rust, 1f, true, SurfaceKind.Metal, 0.05f);
            Box(b, "Locker Screen", new Vector3(6.6f, 1.75f, -6.93f), new Vector3(2.8f, 1.1f, 0.15f), A.Screen, 1f, false);
            var st = b.gameObject.AddComponent<WardrobeStation>();
            st.screen = Text(b, "", new Vector3(6.6f, 1.78f, -6.84f), 0.09f, new Color(0.5f, 1f, 0.7f), FaceSouth);
            Vector3 f = Vector3.forward;
            st.padCategory = MakePad(b, "CATEGORY", new Vector3(7.9f, 0.95f, -6.9f), f, new Vector2(0.9f, 0.3f));
            st.padPrev = MakePad(b, "<", new Vector3(6.95f, 0.95f, -6.9f), f, new Vector2(0.4f, 0.3f));
            st.padNext = MakePad(b, ">", new Vector3(6.4f, 0.95f, -6.9f), f, new Vector2(0.4f, 0.3f));
            st.padBuy = MakePad(b, "BUY / EQUIP", new Vector3(5.2f, 0.95f, -6.9f), f, new Vector2(1.0f, 0.3f));
            _wardrobe = st;

            // fur terminal on the east wall
            Box(b, "Fur Screen", new Vector3(8.9f, 1.6f, 1.2f), new Vector3(0.1f, 1.0f, 1.4f), A.Screen, 1f, false);
            var fur = b.gameObject.AddComponent<FurTerminal>();
            fur.screen = Text(b, "", new Vector3(8.84f, 1.6f, 1.2f), 0.09f, new Color(0.95f, 0.8f, 0.5f), FaceEast);
            fur.padPrev = MakePad(b, "<", new Vector3(8.88f, 0.95f, 1.6f), Vector3.left, new Vector2(0.4f, 0.3f));
            fur.padNext = MakePad(b, ">", new Vector3(8.88f, 0.95f, 0.8f), Vector3.left, new Vector2(0.4f, 0.3f));

            // mirror on the east wall, south end
            Vector3 mc = new Vector3(8.93f, 1.5f, -5.6f);
            Box(b, "Mirror Back", new Vector3(8.97f, 1.5f, -5.6f), new Vector3(0.08f, 2.7f, 2.5f), A.Steel, 1f, false);
            Box(b, "Mirror Frame", new Vector3(8.92f, 2.88f, -5.6f), new Vector3(0.12f, 0.1f, 2.6f), A.Rust, 1f, false);
            Box(b, "Mirror Frame", new Vector3(8.92f, 0.12f, -5.6f), new Vector3(0.12f, 0.1f, 2.6f), A.Rust, 1f, false);
            foreach (float z in new[] { -6.85f, -4.35f }) Box(b, "Mirror Frame", new Vector3(8.92f, 1.5f, z), new Vector3(0.12f, 2.8f, 0.1f), A.Rust, 1f, false);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Mirror"; quad.transform.SetParent(b, false);
            quad.transform.SetPositionAndRotation(mc, Quaternion.LookRotation(Vector3.right));
            quad.transform.localScale = new Vector3(2.4f, 2.6f, 1f);
            var mr = quad.GetComponent<MeshRenderer>(); mr.sharedMaterial = A.Mirror; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = quad.AddComponent<MirrorSurface>(); m.surface = mr; m.mirrorMaterial = A.Mirror; m.activeDistance = 14f;
            Text(b, "LOCKERS", new Vector3(2.4f, 2.5f, -6.96f), 0.1f, Warm, FaceSouth);
        }

        // ============================================================================================ gym

        private static void BuildGym(Transform g)
        {
            var gm = Group(g, "Vertical Practice Gym");
            // cold fluorescent strips that stutter now and then
            foreach (var p in new[] { new Vector3(-20f, 0f, -3f), new Vector3(-14f, 0f, 3f) })
            {
                var strip = Box(gm, "Fluorescent", new Vector3(p.x, 7.42f, p.z), new Vector3(0.25f, 0.05f, 3.2f), A.Fluoro, 1f, false);
                var lamp = Spot(gm, "Fluorescent Light", new Vector3(p.x, 6.9f, p.z), new Color(0.82f, 0.93f, 1f), 1.5f, 13f);
                var f = lamp.AddComponent<LampFlicker>(); f.lamp = lamp.GetComponent<Light>(); f.bulb = strip.GetComponent<Renderer>(); f.baseIntensity = 1.5f; f.wobble = 0.03f; f.stutterChance = 0.25f;
            }
            Sign(gm, "VERTICAL PRACTICE GYM", new Vector3(-10f, 3.4f, 0f), Vector3.left, 0.14f, true, new Color(0.7f, 0.9f, 1f));

            // exposed ceiling pipes
            foreach (float z in new[] { -5f, -2.4f, 2.4f, 5f })
                Shape(gm, "Ceiling Pipe", Shapes.Cylinder(8), z > 0 ? A.Rust : A.Steel, new Vector3(-17.5f, 7.1f, z), new Vector3(0.18f, 14.8f, 0.18f), new Vector3(0f, 0f, 90f));
            foreach (var p in new[] { new Vector2(-23.7f, 6.6f), new Vector2(-10.4f, 6.6f), new Vector2(-23.7f, -6.6f) })
                Shape(gm, "Riser Pipe", Shapes.Cylinder(8), A.Steel, new Vector3(p.x, 3.9f, p.y), new Vector3(0.22f, 7.8f, 0.22f));

            // cardboard box stacks to practise on
            var boxes = new List<(Vector3, Vector3, Quaternion)>();
            var rng = new System.Random(11);
            var stacks = new (float x, float z, int h)[] { (-13f, -4.5f, 3), (-13f, -3.3f, 2), (-14.2f, -4.5f, 1), (-12.4f, 2.4f, 4), (-13.6f, 2.4f, 3), (-14.8f, 2.4f, 2), (-16f, 2.4f, 1), (-17f, -1f, 2), (-19f, 3.5f, 3), (-20f, 3.5f, 2), (-16f, 5.2f, 5), (-22f, 1f, 2), (-22f, -1f, 3), (-22f, -2.2f, 1) };
            foreach (var s in stacks)
                for (int k = 0; k < s.h; k++)
                {
                    float sz = 0.9f + (float)rng.NextDouble() * 0.2f;
                    boxes.Add((new Vector3(s.x + ((float)rng.NextDouble() - 0.5f) * 0.1f, 0.5f + k * 1.0f, s.z), new Vector3(sz, 1f, sz), Quaternion.Euler(0f, (float)rng.NextDouble() * 14f - 7f, 0f)));
                }
            Merged(gm, "Cardboard Boxes", boxes, A.Cardboard, 1f, true, SurfaceKind.Crate, 0.03f);

            // metal shelving: a low unit on the north wall, and the Hard Climb up to the duck
            Shelving(gm, new Vector3(-15.5f, 0f, 6.35f), 3.0f, 1.2f, 2.4f, 3);
            Shelving(gm, new Vector3(-12.2f, 0f, 6.35f), 2.2f, 1.2f, 2.4f, 3);
            Shelving(gm, new Vector3(-21.5f, 0f, -6.35f), 3.2f, 1.2f, 5.2f, 7);
            Box(gm, "Climb Platform", new Vector3(-21.5f, 5.35f, -5.7f), new Vector3(3.4f, 0.18f, 2.2f), A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
            foreach (float x in new[] { -23f, -20f }) Box(gm, "Platform Rail", new Vector3(x, 5.75f, -5.0f), new Vector3(0.06f, 0.6f, 0.06f), A.Steel, 1f, false);
            Sign(gm, "THE HARD CLIMB\nEMERGENCY DUCK AT THE TOP", new Vector3(-17f, 2.6f, -7f), Vector3.forward, 0.09f, false, new Color(1f, 0.9f, 0.4f));
            AddDuck(gm, new Vector3(-21.5f, 5.44f, -5.9f));
            AddCollectible(gm, "fingercones", new Vector3(-12.2f, 2.9f, 6.3f), 1.5f);

            // chalk handprints: the walls are covered in them, thicker toward the climb
            var chalk = new List<(Vector3, Vector3, Quaternion)>();
            var cr = new System.Random(21);
            for (int i = 0; i < 28; i++)
            {
                int wall = cr.Next(3);
                float y = 1.0f + (float)cr.NextDouble() * (i % 4 == 0 ? 5f : 2.4f);
                if (wall == 0) ChalkPrint(chalk, new Vector3(-24f + (float)cr.NextDouble() * 12f - 0.01f * 0f, y, -7f + 0.005f), Vector3.forward, cr);
                else if (wall == 1) ChalkPrint(chalk, new Vector3(-23.995f, y, -5f + (float)cr.NextDouble() * 10f), Vector3.right, cr);
                else ChalkPrint(chalk, new Vector3(-24f + (float)cr.NextDouble() * 14f, y, 6.995f), Vector3.back, cr);
            }
            Merged(gm, "Chalk Handprints", chalk, A.ChalkWhite, 1f, false);
            Text(gm, "WIPE YOUR HANDS", new Vector3(-17f, 1.9f, -6.95f), 0.1f, new Color(0.85f, 0.85f, 0.8f), FaceSouth);
        }

        private static void Shelving(Transform parent, Vector3 basePos, float w, float d, float h, int levels, bool stock = true)
        {
            var parts = new List<(Vector3, Vector3, Quaternion)>();
            foreach (float sx in new[] { -w * 0.5f + 0.04f, w * 0.5f - 0.04f }) foreach (float sz in new[] { -d * 0.5f + 0.04f, d * 0.5f - 0.04f })
                parts.Add((basePos + new Vector3(sx, h * 0.5f, sz), new Vector3(0.07f, h, 0.07f), Quaternion.identity));
            for (int i = 0; i < levels; i++)
            {
                float y = 0.4f + i * ((h - 0.5f) / Mathf.Max(1, levels - 1));
                parts.Add((basePos + new Vector3(0f, y, 0f), new Vector3(w, 0.05f, d), Quaternion.identity));
            }
            Merged(parent, "Metal Shelving", parts, A.MetalPanel, 1f, true, SurfaceKind.Metal, 0.05f);
            // a few boxes on the low shelves
            if (stock && levels <= 3) for (int i = 0; i < 3; i++) Box(parent, "Shelf Box", basePos + new Vector3(-w * 0.3f + i * w * 0.3f, 0.65f, 0f), new Vector3(0.5f, 0.45f, 0.5f), A.Cardboard, 1f, true, SurfaceKind.Crate, 0.03f);
        }

        private static void ChalkPrint(List<(Vector3, Vector3, Quaternion)> list, Vector3 pos, Vector3 normal, System.Random r)
        {
            Quaternion q = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, (float)r.NextDouble() * 50f - 25f);
            Vector3 p = pos + normal * 0.006f;
            list.Add((p, new Vector3(0.1f, 0.11f, 0.008f), q));
            for (int f = 0; f < 4; f++)
                list.Add((p + q * new Vector3(-0.045f + f * 0.03f, 0.1f - Mathf.Abs(f - 1.5f) * 0.01f, 0f), new Vector3(0.022f, 0.09f, 0.008f), q));
            list.Add((p + q * new Vector3(0.07f, 0.0f, 0f), new Vector3(0.02f, 0.07f, 0.008f), q * Quaternion.Euler(0f, 0f, -60f)));
        }

        private static void AddDuck(Transform parent, Vector3 pos)
        {
            var duck = new GameObject("Emergency Rubber Duck"); duck.transform.SetParent(parent, false); duck.transform.position = pos;
            var yellow = Tint(A.PaintYellow, new Color(1f, 0.85f, 0.1f));
            Shape(duck.transform, "Body", Shapes.Sphere(), yellow, pos + new Vector3(0f, 0.12f, 0f), new Vector3(0.3f, 0.24f, 0.36f));
            Shape(duck.transform, "Head", Shapes.Sphere(), yellow, pos + new Vector3(0f, 0.3f, -0.12f), Vector3.one * 0.2f);
            Shape(duck.transform, "Tail", Shapes.Cone(5), yellow, pos + new Vector3(0f, 0.2f, 0.19f), new Vector3(0.1f, 0.14f, 0.1f), new Vector3(110f, 0f, 0f));
            Box(duck.transform, "Beak", pos + new Vector3(0f, 0.28f, -0.25f), new Vector3(0.1f, 0.04f, 0.1f), A.Rust, 1f, false);
            foreach (float s in new[] { -1f, 1f }) Shape(duck.transform, "Eye", Shapes.Sphere(), A.Screen, pos + new Vector3(0.06f * s, 0.34f, -0.2f), Vector3.one * 0.035f);
            var c = duck.AddComponent<SphereCollider>(); c.radius = 0.25f; c.center = new Vector3(0f, 0.2f, 0f); c.isTrigger = true;
            duck.AddComponent<RubberDuck>();
            Text(parent, "SQUEEZE THE TRIGGER", pos + new Vector3(0f, 0.7f, -0.3f), 0.06f, new Color(1f, 0.9f, 0.3f), FaceSouth);
            Spot(parent, "Duck Light", pos + new Vector3(0f, 1.2f, -0.5f), new Color(1f, 0.9f, 0.6f), 1.0f, 5f);
        }

        // ============================================================================================ collectibles

        private static void BuildCollectiblesRoom(Transform g)
        {
            var c = Group(g, "Collectibles Room");
            var lamp = Spot(c, "Cold Light", new Vector3(-29.5f, 2.6f, 0f), new Color(0.85f, 0.95f, 1f), 1.4f, 10f);
            Box(c, "Fluorescent", new Vector3(-29.5f, 2.97f, 0f), new Vector3(0.25f, 0.05f, 4f), A.Fluoro, 1f, false);
            Text(c, "FOUND THINGS", new Vector3(-33.95f, 2.5f, 0f), 0.2f, new Color(0.8f, 0.95f, 1f), FaceWest);
            Text(c, "TAKE THEM TO THE LOCKERS", new Vector3(-33.95f, 2.1f, 0f), 0.08f, new Color(0.7f, 0.85f, 0.9f), FaceWest);
            Sign(c, "COLLECTIBLES", new Vector3(-25f, 2.9f, 0f), Vector3.left, 0.1f, false, new Color(0.7f, 0.9f, 1f));

            // pedestals with the two found cosmetics
            foreach (var p in new[] { (-28f, 3.5f, "conehat"), (-31f, 3.5f, "googly") })
            {
                Box(c, "Pedestal", new Vector3(p.Item1, 0.5f, p.Item2), new Vector3(0.7f, 1f, 0.7f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
                AddCollectible(c, p.Item3, new Vector3(p.Item1, 1.45f, p.Item2), 1.6f);
            }
            // mystery cans on a shelf and on the floor
            Shelving(c, new Vector3(-29.5f, 0f, -4.7f), 3.4f, 0.7f, 2f, 3, false);
            var rng = new System.Random(3);
            for (int i = 0; i < 12; i++)
            {
                bool beans = i % 2 == 0;
                float row = i < 9 ? (i / 3) : 0f;
                Vector3 p = i < 9 ? new Vector3(-30.9f + (i % 3) * 0.6f + (float)rng.NextDouble() * 0.1f, 0.495f + (i / 3) * 0.75f, -4.7f)
                                  : new Vector3(-27.5f + (i - 9) * 0.35f, 0.1f, -2f + (float)rng.NextDouble() * 0.4f);
                AddCan(c, p, beans);
            }
            Text(c, "MYSTERY CANS: SLAP THEM", new Vector3(-29.5f, 2.4f, -4.95f), 0.07f, new Color(0.8f, 0.95f, 1f), FaceSouth);

            // cardboard cut-out of the monster, unlocked by surviving a chase
            var stand = new GameObject("Monster Cutout"); stand.transform.SetParent(c, false);
            stand.transform.position = new Vector3(-33.2f, 0f, 0f); stand.transform.rotation = Quaternion.LookRotation(Vector3.left);
            var vis = new GameObject("Cutout Visual"); vis.transform.SetParent(stand.transform, false);
            Material card = A.Cardboard, dark = Tint(A.Cardboard, new Color(0.22f, 0.17f, 0.12f)), white = A.PaintWhite;
            void P(string n, Vector3 local, Vector3 size, Material m, float roll = 0f) { var o = Box(vis.transform, n, stand.transform.TransformPoint(local), size, m, 1f, false); o.transform.rotation = stand.transform.rotation * Quaternion.Euler(0f, 0f, roll); }
            P("Torso", new Vector3(0f, 1.0f, 0f), new Vector3(0.8f, 1.0f, 0.04f), dark);
            P("Head", new Vector3(0f, 1.75f, -0.01f), new Vector3(0.55f, 0.5f, 0.04f), dark);
            P("Arm", new Vector3(-0.55f, 1.0f, 0f), new Vector3(0.22f, 1.1f, 0.04f), dark, 12f);
            P("Arm", new Vector3(0.55f, 1.0f, 0f), new Vector3(0.22f, 1.1f, 0.04f), dark, -12f);
            P("Leg", new Vector3(-0.2f, 0.25f, 0f), new Vector3(0.28f, 0.5f, 0.04f), dark);
            P("Leg", new Vector3(0.2f, 0.25f, 0f), new Vector3(0.28f, 0.5f, 0.04f), dark);
            P("Eye", new Vector3(-0.13f, 1.8f, -0.035f), new Vector3(0.14f, 0.14f, 0.01f), white);
            P("Eye", new Vector3(0.13f, 1.8f, -0.035f), new Vector3(0.14f, 0.14f, 0.01f), white);
            P("Pupil", new Vector3(-0.13f, 1.8f, -0.045f), new Vector3(0.05f, 0.05f, 0.01f), A.Screen);
            P("Pupil", new Vector3(0.13f, 1.8f, -0.045f), new Vector3(0.05f, 0.05f, 0.01f), A.Screen);
            P("Teeth", new Vector3(0f, 1.62f, -0.035f), new Vector3(0.34f, 0.07f, 0.01f), white);
            var hat = Shape(vis.transform, "Party Hat", Shapes.Cone(6), A.ExitPink, stand.transform.TransformPoint(new Vector3(0.05f, 2.2f, -0.02f)), new Vector3(0.28f, 0.42f, 0.28f), new Vector3(0f, 0f, -8f));
            Shape(vis.transform, "Hat Pom", Shapes.Sphere(), A.PaintYellow, stand.transform.TransformPoint(new Vector3(0.09f, 2.42f, -0.02f)), Vector3.one * 0.08f);
            Box(stand.transform, "Stand Foot", stand.transform.TransformPoint(new Vector3(0f, 0.02f, 0.2f)), new Vector3(0.6f, 0.04f, 0.5f), card, 1f, false).transform.rotation = stand.transform.rotation;
            Text(stand.transform, "BOO!", stand.transform.TransformPoint(new Vector3(0f, 1.05f, -0.05f)), 0.12f, new Color(1f, 0.9f, 0.4f), stand.transform.rotation);
            var cs = stand.AddComponent<CutoutStandee>(); cs.visual = vis;
            Text(c, "SURVIVE A CHASE TO UNLOCK THE CUT-OUT", new Vector3(-33.95f, 0.5f, 0f), 0.05f, new Color(0.8f, 0.85f, 0.9f), FaceWest);
        }

        private static void AddCollectible(Transform parent, string id, Vector3 pos, float scale)
        {
            var def = Cosmetics.Find(id);
            var go = new GameObject("Collectible " + id); go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.localScale = Vector3.one * scale;
            var col = go.AddComponent<SphereCollider>(); col.radius = 0.28f; col.isTrigger = false;
            var cc = go.AddComponent<Collectible>(); cc.cosmeticId = id; cc.label = def != null ? def.name : id;
            if (def != null) { var vis = new GameObject("Visual"); vis.transform.SetParent(go.transform, false); def.build(vis.transform); }
            Spot(go.transform, "Collectible Glow", pos + Vector3.up * 0.3f, new Color(1f, 0.9f, 0.5f), 0.7f, 3f);
        }

        private static void AddCan(Transform parent, Vector3 pos, bool beans)
        {
            var can = new GameObject(beans ? "Can (BEANS)" : "Can (CLEAR LIQUID)"); can.transform.SetParent(parent, false); can.transform.position = pos;
            var body = Shape(can.transform, "Can", Shapes.Cylinder(10), Tint(A.Steel, beans ? new Color(0.7f, 0.25f, 0.15f) : new Color(0.85f, 0.9f, 0.95f)), pos, new Vector3(0.1f, 0.14f, 0.1f));
            Shape(can.transform, "Lid", Shapes.Cylinder(10), A.Steel, pos + new Vector3(0f, 0.072f, 0f), new Vector3(0.095f, 0.012f, 0.095f));
            Text(can.transform, beans ? "BEANS?" : "CLEAR\nLIQUID", pos + new Vector3(0f, 0f, -0.052f), 0.018f, beans ? new Color(1f, 0.9f, 0.5f) : new Color(0.2f, 0.3f, 0.5f), Quaternion.identity);
            var bc = can.AddComponent<BoxCollider>(); bc.size = new Vector3(0.1f, 0.14f, 0.1f);
            var rb = can.AddComponent<Rigidbody>(); rb.mass = 0.4f; rb.drag = 0.1f; rb.angularDrag = 0.2f;
            can.AddComponent<CanProp>();
        }
    }
}
