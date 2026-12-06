using System.Collections.Generic;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.World;
using UnityEditor;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private static Transform _outpostSpawn;
        private static Light _sun;
        private static WardrobeStation _wardrobe;
        private const float OutY = 40f;
        private static readonly Vector3 OutC = new Vector3(-80f, OutY, 0f);

        /// <summary>
        /// Zone 1: Outpost Zero, the safe lobby: a reinforced concrete bunker in a hollowed-out cliffside with sunlight through
        /// broken skylights and heavy blast grates. The lobby terminal, locker and mirror wall, loot recycler and cash-out chute,
        /// the MONK.MAC computer, warm-up parkour beams, a heavy blast door and the steep slippery drop-slide into the facility.
        /// </summary>
        private static void BuildOutpost()
        {
            var root = Group(_root, "Zone 1 - Outpost Zero");
            var rng = new System.Random(Seed + 1);
            float x0 = -100f, x1 = -60f, z0 = -20f, z1 = 20f, top = OutY + 10f;
            Rect shaftHole = new Rect(-82.3f, 9.7f, 4.6f, 4.6f);           // the vertical return shaft (climb 40 m)

            // floor, ceiling with skylights, walls with the main entrance (south) and the blast door (east)
            var shell = new List<(Vector3, Vector3, Quaternion)>();
            SlabWithHole(shell, -80f, 0f, 40f, 40f, OutY - 0.5f, 1f, shaftHole);
            Rect[] sky = { new Rect(-92f, -12f, 5f, 5f), new Rect(-92f, 8f, 5f, 5f), new Rect(-72f, 8f, 5f, 5f), new Rect(-78f, -14f, 5f, 5f) };
            var ceil = new List<(Vector3, Vector3, Quaternion)>();
            SlabWithHoles(ceil, -80f, 0f, 40f, 40f, top + 0.5f, 1f, new List<Rect>(sky));      // four broken skylights
            Merged(root, "Bunker Ceiling", ceil, A.ConcreteDark, 3f, true, SurfaceKind.Concrete, 0.05f);
            WallWithHoles(shell, true, z1 + 0.5f, x0, x1, OutY, top, 1f, new List<(float, float, float, float)>());
            WallWithHoles(shell, true, z0 - 0.5f, x0, x1, OutY, top, 1f, new List<(float, float, float, float)> { (-84f, -76f, OutY, OutY + 6f) });   // main entrance onto the cliff ledge
            WallWithHoles(shell, false, x0 - 0.5f, z0, z1, OutY, top, 1f, new List<(float, float, float, float)>());
            WallWithHoles(shell, false, x1 + 0.5f, z0, z1, OutY, top, 1f, new List<(float, float, float, float)> { (-3.2f, 3.2f, OutY, OutY + 5.2f) });  // blast door
            Merged(root, "Bunker Shell", shell, A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            for (int i = 0; i < 4; i++)    // heavy blast grates over the broken skylights, and the sunlight coming through
            {
                var r = sky[i];
                Box(root, "Blast Grate", new Vector3(r.center.x, top - 0.15f, r.center.y), new Vector3(r.width + 0.4f, 0.3f, 0.5f), A.Steel, 1f, false);
                Box(root, "Blast Grate", new Vector3(r.center.x, top - 0.15f, r.center.y), new Vector3(0.5f, 0.3f, r.height + 0.4f), A.Steel, 1f, false);
                Box(root, "Light Beam", new Vector3(r.center.x, OutY + 5f, r.center.y), new Vector3(r.width * 0.9f, 10f, r.height * 0.9f), A.LightBeam, 1f, false);
            }

            // the cliffside: rock above and around, and the sunlit ledge outside the entrance
            Box(root, "Cliff Rock", new Vector3(-80f, top + 6f, 0f), new Vector3(48f, 10f, 50f), A.Rock, 4f, false);
            Box(root, "Cliff Rock", new Vector3(-108f, OutY + 12f, 0f), new Vector3(12f, 40f, 60f), A.Rock, 4f, false);
            Box(root, "Cliff Rock", new Vector3(-80f, OutY + 12f, 28f), new Vector3(50f, 40f, 12f), A.Rock, 4f, false);
            Box(root, "Cliff Ledge", new Vector3(-80f, OutY - 0.5f, -30f), new Vector3(30f, 1f, 20f), A.Rock, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(root, "Ledge Rail", new Vector3(-80f, OutY + 0.6f, -39.7f), new Vector3(30f, 0.1f, 0.1f), A.Rust, 1f, true, SurfaceKind.Metal, 0.05f);
            for (int i = 0; i <= 6; i++) Box(root, "Ledge Post", new Vector3(-95f + i * 5f, OutY + 0.5f, -39.7f), new Vector3(0.12f, 1f, 0.12f), A.Rust, 1f, true, SurfaceKind.Metal, 0.05f);
            Shape(root, "Far Cliff", Shapes.Cone(7), A.Rock, new Vector3(-80f, OutY - 28f, -110f), new Vector3(90f, 80f, 90f));
            Shape(root, "Fog Sea", Shapes.Cylinder(24), A.Cloud, new Vector3(-80f, OutY - 40f, -40f), new Vector3(300f, 0.2f, 300f));

            // sun and sky
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(root, false);
            sunGo.transform.rotation = Quaternion.Euler(52f, 40f, 0f);
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional; _sun.intensity = 1f; _sun.color = new Color(1f, 0.92f, 0.75f); _sun.shadows = LightShadows.None;
            RenderSettings.sun = _sun;
            RenderSettings.skybox = new Material(Shader.Find("Skybox/Procedural") ?? Shader.Find("Standard"));

            // warm-up parkour: slanted concrete pillars and parallel walls near the exit
            var warm = Group(root, "Warm-up Beams");
            foreach (var (px, pz, lean) in new[] { (-67f, -14f, 14f), (-71f, -6f, -16f), (-67f, 6f, 12f), (-71f, 14f, -14f) })
                RBox(warm, "Slanted Pillar", new Vector3(px, OutY + 4.3f, pz), new Vector3(1.4f, 9f, 1.4f), Quaternion.Euler(lean, 0f, lean * 0.6f), A.Concrete, 2f, true, SurfaceKind.Concrete, 0.03f);
            Box(warm, "Parallel Wall", new Vector3(-90f, OutY + 4f, -12f), new Vector3(8f, 8f, 0.6f), A.Concrete, 2f, true, SurfaceKind.Concrete, 0.01f);
            Box(warm, "Parallel Wall", new Vector3(-90f, OutY + 4f, -8.2f), new Vector3(8f, 8f, 0.6f), A.Concrete, 2f, true, SurfaceKind.Concrete, 0.01f);
            Box(warm, "Warm-up Beam", new Vector3(-86f, OutY + 6f, -2f), new Vector3(10f, 0.5f, 0.8f), A.Steel, 2f, true, SurfaceKind.Metal, 0.05f);
            Sign(warm, "WARM-UP\nBEAMS", new Vector3(-95f, OutY + 2.6f, -19.4f), Vector3.forward, 0.2f, false, new Color(1f, 0.8f, 0.2f));

            BuildOutpostStations(root);
            BuildDropSlide(root);
            BuildReturnPaths(root);

            Sign(root, "OUTPOST ZERO", new Vector3(-80f, OutY + 8f, 19.4f), Vector3.back, 0.4f, true);
            Sign(root, "SLIDE TO FACILITY >", new Vector3(-61f, OutY + 6.4f, 0f), Vector3.left, 0.18f, true);
            Sign(root, "EXIT  <", new Vector3(-80f, OutY + 6.8f, -19.4f), Vector3.forward, 0.22f, true);

            var sp = new GameObject("Outpost Spawn").transform; sp.SetParent(root, false); sp.position = OutC + new Vector3(0f, 0.05f, 2f);
            _outpostSpawn = sp;
            AddZone(root, "Outpost Atmosphere", Zone.Outpost, new Bounds(new Vector3(-80f, OutY + 8f, -12f), new Vector3(46f, 26f, 70f)),
                new Color(0.7f, 0.75f, 0.66f), 0.003f, new Color(0.42f, 0.42f, 0.38f), 1f, true, Sfx.Wind(), 0.18f);
        }

        private static void BuildOutpostStations(Transform root)
        {
            var g = Group(root, "Stations");
            // ---- the lobby terminal (north wall): physical push-buttons
            {
                Vector3 f = Vector3.back; float z = 19.3f;
                Box(g, "Terminal Console", new Vector3(-68f, OutY + 0.5f, 18.8f), new Vector3(7f, 1f, 1.2f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
                Box(g, "Terminal Screen", new Vector3(-68f, OutY + 2.1f, z), new Vector3(6.4f, 2f, 0.15f), A.Screen, 1f, false);
                var t = g.gameObject.AddComponent<LobbyTerminal>();
                t.screen = Text(g, "", new Vector3(-68f, OutY + 2.2f, z - 0.1f), 0.17f, new Color(0.45f, 1f, 0.7f), Quaternion.identity);
                float y = OutY + 1.05f;
                t.padMode = MakePad(g, "MODE", new Vector3(-70.2f, y, 18.4f), Vector3.up + Vector3.back * 0.2f, new Vector2(1.2f, 0.5f));
                t.padZone = MakePad(g, "ZONE", new Vector3(-68.8f, y, 18.4f), Vector3.up + Vector3.back * 0.2f, new Vector2(1.2f, 0.5f));
                t.padPrivacy = MakePad(g, "PUBLIC/PRIVATE", new Vector3(-67.2f, y, 18.4f), Vector3.up + Vector3.back * 0.2f, new Vector2(1.6f, 0.5f));
                t.padStart = MakePad(g, "START", new Vector3(-65.4f, y, 18.4f), Vector3.up + Vector3.back * 0.2f, new Vector2(1.2f, 0.5f), new Color(0.4f, 0.85f, 0.45f));
                Sign(g, "LOBBY TERMINAL", new Vector3(-68f, OutY + 4.2f, z), Vector3.back, 0.18f, true);
            }
            // ---- the locker and mirror wall (west wall)
            {
                float x = -99.3f; Vector3 f = Vector3.right;
                for (int i = 0; i < 8; i++)
                    Box(g, "Locker", new Vector3(x + 0.3f, OutY + 1.2f, -17f + i * 1.0f), new Vector3(0.6f, 2.4f, 0.95f), i % 2 == 0 ? A.Steel : A.Rust, 1f, true, SurfaceKind.Metal, 0.05f);
                Box(g, "Locker Screen", new Vector3(x + 0.1f, OutY + 2.0f, -6f), new Vector3(0.15f, 1.8f, 3.2f), A.Screen, 1f, false);
                var st = g.gameObject.AddComponent<WardrobeStation>();
                st.screen = Text(g, "", new Vector3(x + 0.22f, OutY + 2.05f, -6f), 0.1f, new Color(0.5f, 1f, 0.7f), Quaternion.LookRotation(Vector3.right * -1f));
                Vector3 side = Vector3.forward;
                st.padCategory = MakePad(g, "CATEGORY", new Vector3(x + 0.35f, OutY + 0.95f, -7.5f), f, new Vector2(0.9f, 0.3f));
                st.padPrev = MakePad(g, "<", new Vector3(x + 0.35f, OutY + 0.95f, -6.4f), f, new Vector2(0.4f, 0.3f));
                st.padNext = MakePad(g, ">", new Vector3(x + 0.35f, OutY + 0.95f, -5.8f), f, new Vector2(0.4f, 0.3f));
                st.padBuy = MakePad(g, "BUY / EQUIP", new Vector3(x + 0.35f, OutY + 0.95f, -4.6f), f, new Vector2(1.0f, 0.3f));
                _wardrobe = st;
                // fur colour
                Box(g, "Fur Screen", new Vector3(x + 0.1f, OutY + 2.0f, 2.5f), new Vector3(0.15f, 1.1f, 2.2f), A.Screen, 1f, false);
                var fur = g.gameObject.AddComponent<FurTerminal>();
                fur.screen = Text(g, "", new Vector3(x + 0.22f, OutY + 2.0f, 2.5f), 0.1f, new Color(0.95f, 0.8f, 0.5f), Quaternion.LookRotation(Vector3.right * -1f));
                fur.padPrev = MakePad(g, "<", new Vector3(x + 0.35f, OutY + 0.95f, 2.1f), f, new Vector2(0.4f, 0.3f));
                fur.padNext = MakePad(g, ">", new Vector3(x + 0.35f, OutY + 0.95f, 2.9f), f, new Vector2(0.4f, 0.3f));
                // the mirror
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.name = "Mirror";
                quad.transform.SetParent(g, false);
                quad.transform.SetPositionAndRotation(new Vector3(x + 0.12f, OutY + 1.6f, 9.5f), Quaternion.LookRotation(Vector3.right * -1f));   // a Quad faces -Z: out into the room
                quad.transform.localScale = new Vector3(3.6f, 2.8f, 1f);
                var mr = quad.GetComponent<MeshRenderer>();
                mr.sharedMaterial = A.Mirror; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var m = quad.AddComponent<MirrorSurface>(); m.surface = mr; m.mirrorMaterial = A.Mirror; m.activeDistance = 14f;
                Box(g, "Mirror Frame", new Vector3(x + 0.18f, OutY + 3.1f, 9.5f), new Vector3(0.1f, 0.14f, 3.9f), A.Steel, 1f, false);
                Box(g, "Mirror Frame", new Vector3(x + 0.18f, OutY + 0.1f, 9.5f), new Vector3(0.1f, 0.14f, 3.9f), A.Steel, 1f, false);
                Sign(g, "LOCKERS", new Vector3(x + 0.1f, OutY + 3.9f, -6f), Vector3.right, 0.2f, true);
                Sign(g, "MIRROR", new Vector3(x + 0.1f, OutY + 4.0f, 9.5f), Vector3.right, 0.16f, true);
            }
            // ---- the loot recycler and cash-out chute at the main entrance
            {
                Vector3 rc = new Vector3(-90f, OutY, -17f);
                var body = Box(g, "Loot Recycler", rc + Vector3.up * 1.0f, new Vector3(2.4f, 2f, 1.8f), A.Rust, 2f, true, SurfaceKind.Metal, 0.05f);
                body.AddComponent<Recycler>();
                RBox(g, "Cash-out Chute", rc + new Vector3(0f, 2.3f, 1.4f), new Vector3(1.8f, 0.15f, 2.4f), Quaternion.Euler(-30f, 0f, 0f), A.Steel, 1f, true, SurfaceKind.Metal, 0.12f);
                Box(g, "Chute Wall", rc + new Vector3(-0.95f, 2.5f, 1.4f), new Vector3(0.1f, 0.8f, 2.4f), A.Steel, 1f, false);
                Box(g, "Chute Wall", rc + new Vector3(0.95f, 2.5f, 1.4f), new Vector3(0.1f, 0.8f, 2.4f), A.Steel, 1f, false);
                Box(g, "Intake Light", rc + new Vector3(0f, 1.1f, 0.92f), new Vector3(1.3f, 0.5f, 0.05f), A.Keycard, 1f, false);
                Sign(g, "LOOT RECYCLER\nTOSS IT IN", rc + new Vector3(0f, 3.4f, 0.9f), Vector3.back * -1f, 0.17f, true);
                Sign(g, "CASH OUT  v", rc + new Vector3(0f, 2.9f, 0.9f) + Vector3.forward * 0f, Vector3.forward, 0.01f, true);
            }
            BuildComputerDesk(g, new Vector3(-64.5f, OutY, 12f));
        }

        /// <summary>The MONK.MAC computer on a desk with a stool, a power button, and a mouse and mat to its right.</summary>
        private static void BuildComputerDesk(Transform parent, Vector3 p)
        {
            var g = Group(parent, "MONK.MAC Desk");
            // the desk faces west (-x): the user sits on the west side and looks east at the monitor
            Quaternion toScreen = Quaternion.LookRotation(Vector3.right);
            Box(g, "Desk Top", p + new Vector3(0f, 0.78f, 0f), new Vector3(1.4f, 0.06f, 2.4f), A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
            foreach (var (x, z) in new[] { (-0.6f, -1.1f), (0.6f, -1.1f), (-0.6f, 1.1f), (0.6f, 1.1f) })
                Box(g, "Desk Leg", p + new Vector3(x, 0.38f, z), new Vector3(0.07f, 0.76f, 0.07f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            // the stool
            Vector3 sp = p + new Vector3(-1.5f, 0f, 0f);
            Shape(g, "Stool Seat", Shapes.Cylinder(10), A.Fabric, sp + Vector3.up * 0.62f, new Vector3(0.42f, 0.07f, 0.42f), null, true, SurfaceKind.Wood, 0.03f);
            Shape(g, "Stool Post", Shapes.Cylinder(8), A.Steel, sp + Vector3.up * 0.3f, new Vector3(0.07f, 0.6f, 0.07f), null, true, SurfaceKind.Metal, 0.05f);
            Shape(g, "Stool Base", Shapes.Cylinder(8), A.Steel, sp + Vector3.up * 0.03f, new Vector3(0.5f, 0.06f, 0.5f), null, true, SurfaceKind.Metal, 0.05f);
            // the monitor: a beige CRT box
            Vector3 mp = p + new Vector3(0.25f, 0.81f, 0f);
            Material beige = Tint(A.Plastic, new Color(0.82f, 0.78f, 0.68f));
            Box(g, "Monitor Body", mp + new Vector3(0f, 0.32f, 0f), new Vector3(0.5f, 0.52f, 0.5f), beige, 1f, true, SurfaceKind.Wood, 0.05f);
            Box(g, "Monitor Back", mp + new Vector3(0.3f, 0.32f, 0f), new Vector3(0.28f, 0.4f, 0.4f), beige, 1f, false);
            Box(g, "Monitor Foot", mp + new Vector3(0f, 0.03f, 0f), new Vector3(0.42f, 0.06f, 0.4f), beige, 1f, false);
            Box(g, "Bezel", mp + new Vector3(-0.255f, 0.33f, 0f), new Vector3(0.02f, 0.44f, 0.46f), Tint(A.Plastic, new Color(0.25f, 0.25f, 0.25f)), 1f, false);
            var screenRoot = new GameObject("Screen").transform;
            screenRoot.SetParent(g, false);
            screenRoot.position = mp + new Vector3(-0.267f, 0.33f, 0f);
            screenRoot.rotation = Quaternion.LookRotation(Vector3.right);      // the screen faces -x: the viewer is on the -x side looking +x
            screenRoot.localScale = Vector3.one;
            // power button and LED on the front, bottom right
            var powerGo = Box(g, "Power Button", mp + new Vector3(-0.27f, 0.1f, -0.17f), new Vector3(0.025f, 0.05f, 0.05f), Tint(A.Plastic, new Color(0.6f, 0.58f, 0.52f)), 1f);
            powerGo.transform.rotation = toScreen;
            var pad = powerGo.AddComponent<Pad>();
            var led = Box(g, "Power LED", mp + new Vector3(-0.268f, 0.1f, -0.1f), new Vector3(0.02f, 0.02f, 0.02f), A.PanelOff, 1f, false);
            Text(g, "POWER", mp + new Vector3(-0.275f, 0.045f, -0.17f), 0.012f, new Color(0.3f, 0.3f, 0.3f), toScreen);
            // keyboard
            Box(g, "Keyboard", p + new Vector3(-0.35f, 0.83f, 0f), new Vector3(0.18f, 0.025f, 0.46f), beige, 1f, false);
            for (int r = 0; r < 3; r++) Box(g, "Keys", p + new Vector3(-0.38f + r * 0.045f, 0.848f, 0f), new Vector3(0.03f, 0.012f, 0.4f), Tint(A.Plastic, new Color(0.6f, 0.58f, 0.52f)), 1f, false);
            // mouse mat and mouse, to the right of the keyboard (from the user's seat: toward -z... the user faces +x so right is -z... but a seated user's right is +z here)
            Vector3 padC = p + new Vector3(-0.35f, 0.815f, 0.75f);
            Box(g, "Mouse Mat", padC, new Vector3(0.24f, 0.01f, 0.2f), Tint(A.Screen, new Color(0.15f, 0.2f, 0.28f)), 1f, false);
            var mouseGo = Box(g, "Mouse", padC + Vector3.up * 0.02f, new Vector3(0.07f, 0.035f, 0.11f), beige, 1f);
            var mouse = mouseGo.AddComponent<MouseProp>();
            var forward = new GameObject("Desk Forward").transform; forward.SetParent(g, false); forward.position = padC; forward.rotation = Quaternion.LookRotation(Vector3.right);
            mouse.deskForward = forward;
            var btn = Box(g, "Mouse Button", padC + new Vector3(0.02f, 0.045f, 0f), new Vector3(0.05f, 0.012f, 0.07f), Tint(A.Plastic, new Color(0.7f, 0.68f, 0.6f)), 1f);
            btn.transform.SetParent(mouseGo.transform, true);
            var mb = btn.AddComponent<MouseButton>();
            // the scroll wheel, between the buttons
            var wheelGo = Shape(mouseGo.transform, "Mouse Wheel", Shapes.Cylinder(8), Tint(A.Plastic, new Color(0.25f, 0.25f, 0.28f)), padC + new Vector3(0.0f, 0.052f, 0.03f), new Vector3(0.016f, 0.03f, 0.016f), new Vector3(90f, 0f, 0f));
            wheelGo.AddComponent<BoxCollider>().size = new Vector3(1.6f, 1f, 1.6f);
            var wheel = wheelGo.AddComponent<MouseWheel>();
            var comp = g.gameObject.AddComponent<RetroComputer>();
            // MonkTok: the bundled videos, played in a random order
            var tokAudio = g.gameObject.AddComponent<AudioSource>();
            tokAudio.spatialBlend = 1f; tokAudio.minDistance = 1f; tokAudio.maxDistance = 14f; tokAudio.rolloffMode = AudioRolloffMode.Linear; tokAudio.playOnAwake = false; tokAudio.dopplerLevel = 0f;
            var tok = g.gameObject.AddComponent<MonkTokPlayer>();
            var guids = AssetDatabase.FindAssets("t:VideoClip", new[] { "Assets/_Monk/Videos" });
            var list = new List<UnityEngine.Video.VideoClip>();
            foreach (var guid in guids) { var vc = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(AssetDatabase.GUIDToAssetPath(guid)); if (vc != null) list.Add(vc); }
            tok.clips = list.ToArray();
            tok.audioSource = tokAudio;
            comp.monkTok = tok;
            wheel.computer = comp;
            comp.screenRoot = screenRoot; comp.powerPad = pad; comp.mouse = mouse; comp.powerLed = led.GetComponent<Renderer>();
            mouse.computer = comp; mb.computer = comp;
            // so you can see it from the lobby
            Sign(g, "MONK.MAC", p + new Vector3(0.6f, 2.2f, 0f), Vector3.left, 0.14f, true);
        }

        /// <summary>The heavy motorized blast door and the steep, slippery drop-slide down into the atrium (one way).</summary>
        private static void BuildDropSlide(Transform root)
        {
            var g = Group(root, "Drop Slide");
            Vector3 start = new Vector3(-60f, OutY, 0f), end = new Vector3(-22f, SlideY + 0.25f, 0f);
            Vector3 dir = (end - start); float len = dir.magnitude; dir.Normalize();
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 mid = (start + end) / 2;
            // the blast door
            var door = Box(g, "Blast Door", new Vector3(-60.4f, OutY + 2.6f, 0f), new Vector3(0.9f, 5.2f, 6.4f), A.Hazard, 2f, true, SurfaceKind.Metal, 0.05f).AddComponent<SlidingDoor>();
            door.openOffset = new Vector3(0f, 5.4f, 0f); door.seconds = 2.5f;
            var bd = g.gameObject.AddComponent<BlastDoorControl>();
            bd.door = door;
            bd.button = MakeButton(g, "Blast Door Button", new Vector3(-61f, OutY + 1.3f, 4.2f), new Vector3(0.25f, 0.35f, 0.35f), A.CrystalAmber);
            Text(g, "BLAST DOOR\nTOUCH TO OPEN", new Vector3(-61.2f, OutY + 2.3f, 4.2f), 0.09f, new Color(1f, 0.75f, 0.2f), Quaternion.LookRotation(Vector3.right * -1f));
            // the slide: a steep, slippery tube (floor, two walls, roof)
            var slime = RBox(g, "Slide Floor", mid, new Vector3(4f, 0.4f, len + 2f), rot, A.Slime, 2f, true, SurfaceKind.SlipperySlime, 0.92f);
            RBox(g, "Slide Wall", mid + rot * new Vector3(-2.1f, 1.4f, 0f), new Vector3(0.3f, 3f, len + 2f), rot, A.Steel, 2f, true, SurfaceKind.Metal, 0.05f);
            RBox(g, "Slide Wall", mid + rot * new Vector3(2.1f, 1.4f, 0f), new Vector3(0.3f, 3f, len + 2f), rot, A.Steel, 2f, true, SurfaceKind.Metal, 0.05f);
            RBox(g, "Slide Roof", mid + rot * new Vector3(0f, 3.1f, 0f), new Vector3(4.6f, 0.3f, len + 2f), rot, A.Steel, 2f, true, SurfaceKind.Metal, 0.05f);
            for (float t = 4f; t < len; t += 6f)    // painted chevrons so you can see how it drops
                RBox(g, "Slide Chevron", start + dir * t + Vector3.up * 0.25f, new Vector3(3f, 0.02f, 0.3f), rot, A.PaintYellow, 1f, false);
            // so the zone follows you down the slide
            AddZone(g, "Slide Atmosphere", Zone.Atrium, new Bounds(new Vector3(-41f, OutY - 7f, 0f), new Vector3(40f, 40f, 8f)),
                new Color(0.08f, 0.1f, 0.08f), 0.015f, new Color(0.2f, 0.2f, 0.2f), 0f, false, Sfx.Whoosh(), 0.1f);
        }

        /// <summary>Back up from the atrium: a vertical shaft (climb) reached through a service tunnel; the side lift is in the atrium.</summary>
        private static void BuildReturnPaths(Transform root)
        {
            var g = Group(root, "Return Shaft");
            // service tunnel along the south side of z = 12 from the atrium's west wall to the shaft
            var tunnel = new List<(Vector3, Vector3, Quaternion)>();
            tunnel.Add((new Vector3(-51f, -0.5f, 12f), new Vector3(58f, 1f, 6f), Quaternion.identity));
            tunnel.Add((new Vector3(-51f, 5.0f, 12f), new Vector3(58f, 1f, 6f), Quaternion.identity));
            tunnel.Add((new Vector3(-51f, 2.25f, 9.5f), new Vector3(58f, 4.5f, 1f), Quaternion.identity));
            tunnel.Add((new Vector3(-51f, 2.25f, 14.5f), new Vector3(58f, 4.5f, 1f), Quaternion.identity));
            tunnel.Add((new Vector3(-80.5f, 2.25f, 12f), new Vector3(1f, 4.5f, 6f), Quaternion.identity));
            Merged(g, "Service Tunnel", tunnel, A.ConcreteDark, 3f, true, SurfaceKind.Concrete, 0.05f);
            for (float x = -30f; x > -80f; x -= 10f)
                Box(g, "Tunnel Light", new Vector3(x, 4.6f, 12f), new Vector3(2f, 0.08f, 0.3f), A.PanelOn, 1f, false);
            // the shaft up to the outpost floor
            Vector3 c = new Vector3(-80f, 0f, 12f);
            float len = OutY, mid = OutY / 2;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                Box(g, "Shaft Wall", c + new Vector3(dx * 2.45f, mid, dz * 2.45f), dx != 0 ? new Vector3(0.3f, len, 5.2f) : new Vector3(5.2f, len, 0.3f), A.ConcreteDark, 3f, true, SurfaceKind.Concrete, 0.1f);
            for (float y = 1.5f; y < OutY - 0.5f; y += 1.6f)
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    Box(g, "Rung", c + new Vector3(dx * 2.05f, y, dz * 2.05f), dx != 0 ? new Vector3(0.2f, 0.1f, 1.8f) : new Vector3(1.8f, 0.1f, 0.2f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            Sign(g, "SERVICE SHAFT\nTO OUTPOST ZERO ^", new Vector3(-30f, 3.2f, 9.9f), Vector3.forward, 0.14f, true);
            AddZone(g, "Shaft Atmosphere", Zone.Atrium, new Bounds(new Vector3(-80f, OutY / 2 - 1f, 12f), new Vector3(8f, OutY - 4f, 8f)),
                new Color(0.06f, 0.07f, 0.06f), 0.02f, new Color(0.18f, 0.18f, 0.18f), 0f, false, Sfx.Drip(), 0.15f);
            AddZone(g, "Tunnel Atmosphere", Zone.Atrium, new Bounds(new Vector3(-51f, 2.5f, 12f), new Vector3(60f, 7f, 8f)),
                new Color(0.06f, 0.07f, 0.06f), 0.02f, new Color(0.18f, 0.18f, 0.18f), 0f, false, Sfx.Drip(), 0.15f);
        }
    }
}
