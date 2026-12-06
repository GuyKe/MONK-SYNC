using Monk.Locomotion;
using System.Collections.Generic;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private static Transform _hubSpawn;
        private static Light _sun;
        private static WardrobeStation _wardrobe;
        private static Vector3 _hubC;

        private static Vector3 Radial(float angleDeg, float r, float y = 0f) => _hubC + new Vector3(Mathf.Cos(angleDeg * Mathf.Deg2Rad) * r, y, Mathf.Sin(angleDeg * Mathf.Deg2Rad) * r);
        private static Quaternion Outward(float angleDeg) => Quaternion.LookRotation(new Vector3(Mathf.Cos(angleDeg * Mathf.Deg2Rad), 0f, Mathf.Sin(angleDeg * Mathf.Deg2Rad)));

        /// <summary>The Canopy Sanctuary: a sunlit hollowed-out redwood stump, catwalks, the stations and a parkour warm-up course.</summary>
        private static void BuildHub()
        {
            var root = Group(_root, "Canopy Sanctuary");
            _hubC = new Vector3(_intakeWorld.x, _hubY, _intakeWorld.z + 7f);
            const float R = 11.5f;

            // floor: a disc of planks built from strips, with the square hole for the drop-chute at (0, -7)
            var floor = new List<(Vector3, Vector3, Quaternion)>();
            for (float zc = -R + 0.5f; zc < R; zc += 1f)
            {
                float hw = Mathf.Sqrt(Mathf.Max(0f, R * R - zc * zc));
                if (Mathf.Abs(zc - (-7f)) < 2f)
                {
                    float left = (-hw + -2f) * 0.5f, right = (2f + hw) * 0.5f;
                    if (hw > 2f)
                    {
                        floor.Add((_hubC + new Vector3(left, -0.3f, zc), new Vector3(hw - 2f, 0.6f, 1f), Quaternion.identity));
                        floor.Add((_hubC + new Vector3(right, -0.3f, zc), new Vector3(hw - 2f, 0.6f, 1f), Quaternion.identity));
                    }
                }
                else floor.Add((_hubC + new Vector3(0f, -0.3f, zc), new Vector3(hw * 2f, 0.6f, 1f), Quaternion.identity));
            }
            Merged(root, "Stump Floor", floor, A.Planks, 2f, true, SurfaceKind.Wood, 0.03f);
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })    // a raised hazard rim around the chute
                Box(root, "Chute Rim", _hubC + new Vector3(dx * 2.1f, 0.1f, -7f + dz * 2.1f), dx != 0 ? new Vector3(0.2f, 0.2f, 4.4f) : new Vector3(4.4f, 0.2f, 0.2f), A.Hazard, 1f, true, SurfaceKind.Metal, 0.05f);
            Text(root, "DROP CHUTE\nto the Research Base", _hubC + new Vector3(0f, 2.4f, -9.5f), 0.05f, new Color(1f, 0.85f, 0.2f));

            // the stump: a ring of bark slabs with two doorways (east and west)
            var bark = new List<(Vector3, Vector3, Quaternion)>();
            const int slabs = 22;
            for (int i = 0; i < slabs; i++)
            {
                float ang = i * 360f / slabs;
                if (Mathf.Abs(Mathf.DeltaAngle(ang, 0f)) < 9f || Mathf.Abs(Mathf.DeltaAngle(ang, 180f)) < 9f) continue;
                Vector3 p = Radial(ang, 12.5f, 7.5f);
                bark.Add((p, new Vector3(1.8f, 15f, 4f), Outward(ang)));
            }
            foreach (float a in new[] { 0f, 180f }) bark.Add((Radial(a, 12.5f, 13.5f), new Vector3(1.8f, 3f, 6f), Outward(a)));   // lintel over each doorway
            Merged(root, "Redwood Stump", bark, A.Bark, 3f, true, SurfaceKind.Wood, 0.04f);

            // catwalk ring, rails, and lanterns
            var walk = new List<(Vector3, Vector3, Quaternion)>(); var rail = new List<(Vector3, Vector3, Quaternion)>();
            const int seg = 28;
            for (int i = 0; i < seg; i++)
            {
                float ang = i * 360f / seg;
                walk.Add((Radial(ang, 16f, -0.15f), new Vector3(3.4f, 0.3f, 4.2f), Outward(ang)));
                rail.Add((Radial(ang, 17.6f, 0.55f), new Vector3(0.1f, 0.1f, 4.4f), Outward(ang)));
                rail.Add((Radial(ang, 17.6f, 1.05f), new Vector3(0.1f, 0.1f, 4.4f), Outward(ang)));
                rail.Add((Radial(ang, 17.6f, 0.5f), new Vector3(0.12f, 1.1f, 0.12f), Outward(ang)));
            }
            Merged(root, "Catwalk", walk, A.Planks, 2f, true, SurfaceKind.Wood, 0.03f);
            Merged(root, "Rails", rail, A.Beam, 2f, true, SurfaceKind.Wood, 0.03f);

            // the parkour warm-up course: platforms, ropes, a wall to run, and a finish pad, arcing out of the east doorway
            BuildCourse(root);

            // canopy: leaves, branches and the fog sea far below
            var rng = new System.Random(Seed + 5);
            var leafParts = new List<(Mesh, Matrix4x4)>();
            var sph = Shapes.Sphere(8, 6);
            for (int i = 0; i < 70; i++)
            {
                float ang = (float)rng.NextDouble() * 360f, r = 22f + (float)rng.NextDouble() * 40f, s = 4f + (float)rng.NextDouble() * 8f;
                leafParts.Add((sph, Matrix4x4.TRS(Radial(ang, r, -8f + (float)rng.NextDouble() * 34f), Quaternion.identity, new Vector3(s, s * 0.7f, s))));
            }
            MergeMeshes(root, "Canopy Leaves", leafParts, A.Leaves);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f + 20f;
                Box(root, "Branch", Radial(ang, 24f, 6f), new Vector3(10f, 1.2f, 1.2f), A.Bark, 2f, false).transform.rotation = Outward(ang) * Quaternion.Euler(0f, 90f, 0f);
            }
            Shape(root, "Fog Sea", Shapes.Cylinder(24), A.Cloud, _hubC + Vector3.down * 28f, new Vector3(260f, 0.2f, 260f));

            // sun and sky
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(root, false);
            sunGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional; _sun.intensity = 1.25f; _sun.color = new Color(1f, 0.93f, 0.78f); _sun.shadows = LightShadows.None;
            RenderSettings.sun = _sun;
            var sky = new Material(Shader.Find("Skybox/Procedural") ?? Shader.Find("Standard"));
            RenderSettings.skybox = sky;

            BuildStations(root);

            var sp = new GameObject("Hub Spawn").transform;
            sp.SetParent(root, false);
            sp.position = _hubC + new Vector3(0f, 0.05f, 2f);
            _hubSpawn = sp;

            AddZone(root, "Hub Atmosphere", Zone.Hub, new Bounds(_hubC + new Vector3(0f, 30f, 0f), new Vector3(130f, 72f, 130f)),
                new Color(0.62f, 0.78f, 0.7f), 0.004f, new Color(0.55f, 0.62f, 0.56f), 1.25f, true, Sfx.Wind(), 0.3f);
        }

        private static void BuildCourse(Transform root)
        {
            var g = Group(root, "Warm-up Course");
            // a bridge out of the east doorway to the first platform, then an arc of 11 elements
            float ang = 0f;
            Box(g, "Bridge", Radial(0f, 24f, -0.2f), new Vector3(14f, 0.3f, 2.2f), A.Planks, 2f, true, SurfaceKind.Wood, 0.03f);
            Vector3 last = Radial(0f, 31f);
            for (int i = 0; i < 11; i++)
            {
                ang = (i + 1) * 13f;
                float r = 33f + i * 1.3f;
                float y = (i % 4 == 3 ? 2.2f : 0f) * ((i / 4) + 1) * 0.5f;
                Vector3 p = Radial(ang, r, y - 0.2f);
                switch (i % 4)
                {
                    case 0: Box(g, "Platform", p, new Vector3(4.5f, 0.5f, 4.5f), A.Planks, 2f, true, SurfaceKind.Wood, 0.03f); break;
                    case 1:
                        Box(g, "Narrow Beam", p, new Vector3(1.0f, 0.4f, 6f), A.Beam, 2f, true, SurfaceKind.Wood, 0.03f).transform.rotation = Outward(ang);
                        break;
                    case 2:
                        Box(g, "Platform", p, new Vector3(3.5f, 0.5f, 3.5f), A.Planks, 2f, true, SurfaceKind.Wood, 0.03f);
                        Shape(g, "Rope", Shapes.Cylinder(6), A.Rope, p + new Vector3(0f, 6f, 0f) + Outward(ang) * new Vector3(0f, 0f, 4f), new Vector3(0.14f, 12f, 0.14f), null, true, SurfaceKind.Wood, 0.01f);
                        break;
                    default:
                        Box(g, "Platform", p, new Vector3(4f, 0.5f, 4f), A.Planks, 2f, true, SurfaceKind.Wood, 0.03f);
                        var wall = Box(g, "Run Wall", p + Outward(ang) * new Vector3(4.2f, 5f, 0f), new Vector3(0.5f, 9f, 8f), A.Bark, 2f, true, SurfaceKind.Wood, 0.03f);
                        wall.transform.rotation = Outward(ang);
                        break;
                }
                last = p;
            }
            // finish pad, and a return bridge to the catwalk
            Vector3 fin = Radial(150f, 46f, 1f);
            Box(g, "Finish Platform", fin, new Vector3(6f, 0.6f, 6f), A.Planks, 2f, true, SurfaceKind.Wood, 0.03f);
            var btn = Box(g, "Finish Pad", fin + Vector3.up * 0.7f, new Vector3(1.2f, 0.25f, 1.2f), A.Keycard, 1f).AddComponent<ActionButton>();
            Text(g, "FINISH", fin + Vector3.up * 2f, 0.1f, new Color(0.3f, 1f, 0.5f));
            g.gameObject.AddComponent<CourseFinish>().button = btn;
            Box(g, "Return Bridge", Radial(150f, 32f, 0.8f), new Vector3(2.2f, 0.3f, 24f), A.Planks, 2f, true, SurfaceKind.Wood, 0.03f).transform.rotation = Outward(150f);
        }

        private static void BuildStations(Transform root)
        {
            var g = Group(root, "Stations");
            float baseY = 0f;
            Vector3 ScreenAt(float a) => Radial(a, 10.5f, 1.85f);

            // ---- wardrobe (50°) and mirror (95°)
            {
                float a = 50f; var f = Outward(a);
                Box(g, "Wardrobe Screen", Radial(a, 10.9f, 1.85f), new Vector3(0.12f, 1.6f, 3.0f), A.Screen, 1f, false).transform.rotation = f;
                var scr = Text(g, "", Radial(a, 10.4f, 1.95f), 0.026f, new Color(0.5f, 1f, 0.7f), f);
                var st = g.gameObject.AddComponent<WardrobeStation>();
                var tangent = f * Vector3.right;
                st.screen = scr;
                st.padCategory = MakePad(g, "CATEGORY", Radial(a, 10.3f, 0.75f) - tangent * 1.1f, f, new Vector2(0.9f, 0.3f));
                st.padPrev = MakePad(g, "<", Radial(a, 10.3f, 0.75f) - tangent * 0.2f, f, new Vector2(0.5f, 0.3f));
                st.padNext = MakePad(g, ">", Radial(a, 10.3f, 0.75f) + tangent * 0.5f, f, new Vector2(0.5f, 0.3f));
                st.padBuy = MakePad(g, "BUY / EQUIP", Radial(a, 10.3f, 0.75f) + tangent * 1.4f, f, new Vector2(1.0f, 0.3f));
                _wardrobe = st;
                Text(g, "WARDROBE", Radial(a, 10.4f, 3.2f), 0.06f, new Color(1f, 0.85f, 0.3f), f);
            }
            {
                float a = 95f; var f = Outward(a);
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.name = "Mirror";
                quad.transform.SetParent(g, false);
                quad.transform.SetPositionAndRotation(Radial(a, 10.75f, 1.75f), f);        // a Quad faces -Z: into the room
                quad.transform.localScale = new Vector3(3.2f, 2.6f, 1f);
                var mr = quad.GetComponent<MeshRenderer>();
                mr.sharedMaterial = A.Mirror;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var m = quad.AddComponent<MirrorSurface>();
                m.surface = mr; m.mirrorMaterial = A.Mirror; m.activeDistance = 14f;
                var t = f * Vector3.right;
                Box(g, "Mirror Frame", Radial(a, 10.8f, 3.1f), new Vector3(3.5f, 0.15f, 0.12f), A.Metal, 1f, false).transform.rotation = f;
                Box(g, "Mirror Frame", Radial(a, 10.8f, 0.4f), new Vector3(3.5f, 0.15f, 0.12f), A.Metal, 1f, false).transform.rotation = f;
                Text(g, "MIRROR", Radial(a, 10.4f, 3.4f), 0.05f, new Color(1f, 0.85f, 0.3f), f);
            }
            // ---- fur colour terminal (135°)
            {
                float a = 135f; var f = Outward(a); var tangent = f * Vector3.right;
                Box(g, "Fur Screen", Radial(a, 10.9f, 1.8f), new Vector3(0.12f, 1.3f, 2.2f), A.Screen, 1f, false).transform.rotation = f;
                var term = g.gameObject.AddComponent<FurTerminal>();
                term.screen = Text(g, "", Radial(a, 10.4f, 1.85f), 0.028f, new Color(0.9f, 0.8f, 0.5f), f);
                term.padPrev = MakePad(g, "<", Radial(a, 10.3f, 0.75f) - tangent * 0.5f, f, new Vector2(0.5f, 0.3f));
                term.padNext = MakePad(g, ">", Radial(a, 10.3f, 0.75f) + tangent * 0.5f, f, new Vector2(0.5f, 0.3f));
                Text(g, "FUR COLOUR", Radial(a, 10.4f, 3.0f), 0.05f, new Color(1f, 0.85f, 0.3f), f);
            }
            // ---- daily quest board (225°)
            {
                float a = 225f; var f = Outward(a); var tangent = f * Vector3.right;
                Box(g, "Quest Board", Radial(a, 10.9f, 1.9f), new Vector3(0.12f, 2.0f, 3.8f), A.Beam, 1f, false).transform.rotation = f;
                var board = g.gameObject.AddComponent<QuestBoard>();
                board.screen = Text(g, "", Radial(a, 10.4f, 2.1f), 0.022f, new Color(0.95f, 0.9f, 0.7f), f);
                for (int i = 0; i < 4; i++)
                    board.claim[i] = MakePad(g, "CLAIM " + (i + 1), Radial(a, 10.3f, 0.75f) + tangent * (-1.5f + i), f, new Vector2(0.9f, 0.3f));
                Text(g, "DAILY QUESTS", Radial(a, 10.4f, 3.3f), 0.05f, new Color(1f, 0.85f, 0.3f), f);
            }
            // ---- lobby computer (290°)
            {
                float a = 290f; var f = Outward(a); var tangent = f * Vector3.right;
                Box(g, "Computer Screen", Radial(a, 10.9f, 1.9f), new Vector3(0.12f, 1.9f, 3.9f), A.Screen, 1f, false).transform.rotation = f;
                var pc = g.gameObject.AddComponent<LobbyComputer>();
                pc.screen = Text(g, "", Radial(a, 10.4f, 2.0f), 0.021f, new Color(0.5f, 1f, 0.8f), f);
                float y1 = 0.95f, y2 = 0.55f;
                pc.padMode = MakePad(g, "MODE >", Radial(a, 10.3f, y1) - tangent * 1.25f, f, new Vector2(0.9f, 0.3f));
                pc.padZone = MakePad(g, "ZONE >", Radial(a, 10.3f, y1) - tangent * 0.25f, f, new Vector2(0.9f, 0.3f));
                pc.padStart = MakePad(g, "START", Radial(a, 10.3f, y1) + tangent * 0.8f, f, new Vector2(0.9f, 0.3f), new Color(0.4f, 0.85f, 0.45f));
                pc.padLoot = MakePad(g, "DEPLOY", Radial(a, 10.3f, y1) + tangent * 1.8f, f, new Vector2(0.9f, 0.3f), new Color(0.9f, 0.6f, 0.3f));
                pc.padTurn = MakePad(g, "TURN >", Radial(a, 10.3f, y2) - tangent * 1.25f, f, new Vector2(0.9f, 0.3f), new Color(0.7f, 0.75f, 0.8f));
                pc.padBoundary = MakePad(g, "BOUNDARY", Radial(a, 10.3f, y2) - tangent * 0.25f, f, new Vector2(0.9f, 0.3f), new Color(0.7f, 0.75f, 0.8f));
                pc.padMic = MakePad(g, "MIC >", Radial(a, 10.3f, y2) + tangent * 0.8f, f, new Vector2(0.9f, 0.3f), new Color(0.7f, 0.75f, 0.8f));
                Text(g, "LOBBY", Radial(a, 10.4f, 3.3f), 0.06f, new Color(1f, 0.85f, 0.3f), f);
            }
        }
    }
}
