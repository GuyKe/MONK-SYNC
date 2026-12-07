using System;
using System.Collections.Generic;
using System.Reflection;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using Monk.Monsters;
using Monk.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        /// <summary>Stalkers are switched off for now (set true to bring the two courtyard patrols back).</summary>
        private const bool SpawnStalkers = false;

        private static VhsDeck _vhs;
        private static Elevator _elevA, _elevB;
        private static Vector3 _standA, _standB;

        /// <summary>
        /// The current map: the Backrooms. A warm, humming maintenance breakroom (the safe room) with a gym, a window onto the courtyard,
        /// a collectibles room, and an elevator out to an endless pale courtyard patrolled by two stalkers.
        /// </summary>
        [MenuItem("Monk/Build Backrooms")]
        public static void BuildBackrooms()
        {
            try
            {
                Seed = 7;
                A = ArtKit.Build();
                foreach (var n in new[] { "Overgrown Sub-Level", "Baseplate", "Backrooms" }) { var old = GameObject.Find(n); if (old != null) Object.DestroyImmediate(old); }
                _root = new GameObject("Backrooms").transform;
                Undo.RegisterCreatedObjectUndo(_root.gameObject, "Build Backrooms");
                _allMonsters.Clear();
                _labs = null; _vents = null; _exc = null; _wardrobe = null; _vhs = null;

                var sunGo = new GameObject("Sun (off)"); sunGo.transform.SetParent(_root, false);
                sunGo.transform.rotation = Quaternion.Euler(70f, 20f, 0f);
                _sun = sunGo.AddComponent<Light>(); _sun.type = LightType.Directional; _sun.intensity = 0f; _sun.shadows = LightShadows.None;

                Progress("Safe room", 0.2f);
                BuildSafeComplex(_root);
                Progress("Courtyard", 0.5f);
                BuildCourtyard(_root);
                Progress("Elevators", 0.7f);
                BuildElevators(_root);
                BuildPictureMaps(_root);
                if (_vhs != null) _vhs.feedCams = _mapCams;
                BuildMainMenu(_root, new Vector3(200f, 0f, 0f));

                var sp = new GameObject("Spawn").transform; sp.SetParent(_root, false); sp.position = new Vector3(0f, 0.05f, -1.5f);
                _outpostSpawn = sp; _atriumSpawn = sp; _labsSpawn = sp; _coolingSpawn = sp; _excSpawn = sp;
                foreach (var pbn in _root.GetComponentsInChildren<PlayButton>(true)) if (pbn.destination == null) pbn.destination = sp;

                // atmosphere: warm yellow-grey haze in the safe complex, pale cyan-grey in the courtyard
                AddZone(_root, "Safe Room Atmosphere", Zone.Outpost, new Bounds(new Vector3(-12f, 3f, 0f), new Vector3(52f, 10f, 18f)),
                    new Color(0.42f, 0.38f, 0.27f), 0.022f, new Color(0.36f, 0.3f, 0.22f), 0f, false, Sfx.RoomTone(), 0.4f);
                AddZone(_root, "Courtyard Atmosphere", Zone.Atrium, new Bounds(new Vector3(2f, 7f, 38f), new Vector3(70f, 16f, 62f)),
                    new Color(0.66f, 0.76f, 0.78f), 0.011f, new Color(0.64f, 0.7f, 0.72f), 0f, false, null, 0f);

                BuildPlayerAndSystems();

                var head = GameObject.Find("Head");
                if (head != null)
                {
                    var gmr = head.GetComponentInParent<GameManager>();
                    if (gmr != null) gmr.menuSpawn = _menuSpawn;
                    head.AddComponent<VhsFilter>().head = head.transform;
                    var cam = head.GetComponent<Camera>();
                    if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.66f, 0.76f, 0.78f); }
                    EnablePostProcessing(head);
                }
                RenderSettings.skybox = null;
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.42f, 0.38f, 0.27f); RenderSettings.fogDensity = 0.022f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.36f, 0.3f, 0.22f);

                AddPostVolume(_root);
                AddLightProbes(_root);

                Selection.activeGameObject = _root.gameObject;
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log("Backrooms built. Save the scene (Ctrl+S). Optional: Monk > Bake Lighting.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ------------------------------------------------------------------------------------------ the courtyard

        private static void BuildCourtyard(Transform root)
        {
            var g = Group(root, "Courtyard");
            // floor: grass with paved diagonals, a paved ring and a central medallion
            Box(g, "Courtyard Ground", new Vector3(0f, -0.5f, 38.25f), new Vector3(62f, 1f, 62f), A.GrassCourt, 4f, true, SurfaceKind.Grass, 0.03f);
            RBox(g, "Diagonal Path", new Vector3(0f, 0.03f, 38f), new Vector3(4f, 0.06f, 84f), Quaternion.Euler(0f, 45f, 0f), A.Paving, 3f, true, SurfaceKind.Concrete, 0.04f);
            RBox(g, "Diagonal Path", new Vector3(0f, 0.03f, 38f), new Vector3(4f, 0.06f, 84f), Quaternion.Euler(0f, -45f, 0f), A.Paving, 3f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Path To Elevator", new Vector3(22f, 0.03f, 38f), new Vector3(16f, 0.06f, 2.6f), A.Paving, 3f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Ring Path", new Vector3(0f, 0.03f, 9.6f), new Vector3(58f, 0.06f, 3f), A.Paving, 3f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Ring Path", new Vector3(0f, 0.03f, 66.4f), new Vector3(58f, 0.06f, 3f), A.Paving, 3f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Ring Path", new Vector3(-28.4f, 0.03f, 38f), new Vector3(3f, 0.06f, 58f), A.Paving, 3f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Ring Path", new Vector3(28.4f, 0.03f, 38f), new Vector3(3f, 0.06f, 58f), A.Paving, 3f, true, SurfaceKind.Concrete, 0.04f);
            Shape(g, "Medallion", Shapes.Cylinder(24), A.Paving, new Vector3(0f, 0.045f, 38f), new Vector3(14f, 0.09f, 14f), null, true, SurfaceKind.Concrete, 0.04f);
            Shape(g, "Medallion Ring", Shapes.Cylinder(24), Tint(A.Paving, new Color(0.62f, 0.64f, 0.66f)), new Vector3(0f, 0.1f, 38f), new Vector3(9.5f, 0.1f, 9.5f), null, false);
            Shape(g, "Medallion Core", Shapes.Cylinder(24), A.PaintWhite, new Vector3(0f, 0.16f, 38f), new Vector3(3.4f, 0.1f, 3.4f), null, false);
            for (int i = 0; i < 4; i++) RBox(g, "Medallion Spoke", new Vector3(0f, 0.135f, 38f), new Vector3(0.35f, 0.04f, 13f), Quaternion.Euler(0f, 45f + i * 45f, 0f), A.PaintWhite, 1f, false);

            // walls, ceiling
            Box(g, "Courtyard Ceiling", new Vector3(0f, 14.25f, 38.25f), new Vector3(62f, 0.5f, 62f), A.Ceiling, 6f, true, SurfaceKind.Concrete, 0.05f);

            CourtyardWindows(g);

            // benches, planters and tall pillars: cover, and something to climb
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                RBox(g, "Bench", new Vector3(Mathf.Cos(a) * 9f, 0.25f, 38f + Mathf.Sin(a) * 9f), new Vector3(3.2f, 0.5f, 0.8f), Quaternion.Euler(0f, 90f - i * 90f, 0f), A.Concrete, 2f, true, SurfaceKind.Concrete, 0.05f);
            }
            foreach (var p in new[] { new Vector2(-15f, 23f), new Vector2(15f, 23f), new Vector2(-15f, 53f), new Vector2(15f, 53f) })
                Box(g, "Pillar", new Vector3(p.x, 7f, p.y), new Vector3(1.6f, 14f, 1.6f), A.Plaster, 3f, true, SurfaceKind.Concrete, 0.05f);
            foreach (var p in new[] { new Vector2(-24f, 15f), new Vector2(24f, 15f), new Vector2(-24f, 62f), new Vector2(24f, 62f) })
                Box(g, "Planter", new Vector3(p.x, 0.5f, p.y), new Vector3(3.4f, 1f, 3.4f), A.Concrete, 2f, true, SurfaceKind.Concrete, 0.05f);

            // the brick phone waits on the north-east planter
            AddCollectible(g, "brickphone", new Vector3(24f, 1.55f, 62f), 1.6f);

            // a signal: the security camera that feeds the TV in the safe room
            var camGo = new GameObject("Security Camera"); camGo.transform.SetParent(g, false);
            camGo.transform.position = new Vector3(-28.5f, 12.2f, 10.5f);
            camGo.transform.rotation = Quaternion.LookRotation(new Vector3(2f, 0.5f, 38f) - camGo.transform.position);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 80f; cam.nearClipPlane = 0.2f; cam.farClipPlane = 120f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.6f, 0.7f, 0.72f); cam.enabled = false;
            Box(g, "Camera Housing", camGo.transform.position + new Vector3(0f, 0.3f, 0f), new Vector3(0.4f, 0.3f, 0.6f), A.Steel, 1f, false);
            _mapCams[0] = cam;

            // stalkers
            var blocked = new List<Rect>();
            foreach (var p in new[] { new Vector2(-15f, 23f), new Vector2(15f, 23f), new Vector2(-15f, 53f), new Vector2(15f, 53f), new Vector2(-24f, 15f), new Vector2(24f, 15f), new Vector2(-24f, 62f), new Vector2(24f, 62f) })
                blocked.Add(new Rect(p.x - 2.4f, p.y - 2.4f, 4.8f, 4.8f));
            blocked.Add(new Rect(31f, 37f, 6f, 2f));
            var nav = MakeHallNav(g, "Courtyard Nav", new Vector3(-30f, 0f, 8f), 30, 30, 2f, blocked);
            var wps = new[] { new Vector3(-22f, 0f, 20f), new Vector3(22f, 0f, 20f), new Vector3(22f, 0f, 58f), new Vector3(-22f, 0f, 58f), new Vector3(0f, 0f, 38f), new Vector3(-8f, 0f, 14f) };
            if (SpawnStalkers)
            {
                NewMonster(g, nav, new Vector3(-22f, 0f, 20f), wps);
                NewMonster(g, nav, new Vector3(22f, 0f, 58f), new[] { wps[2], wps[3], wps[0], wps[1], wps[4] });
            }
        }

        private struct WRect { public float a, b, y0, y1; }

        /// <summary>A wall as boxes with any number of rectangular openings (several can share a column, one above another).</summary>
        private static void WallWithRects(List<(Vector3, Vector3, Quaternion)> list, bool alongX, float fixedC, float from, float to, float yTop, float thick, List<WRect> holes)
        {
            var cuts = new SortedSet<float> { from, to };
            foreach (var h in holes) { cuts.Add(Mathf.Clamp(h.a, from, to)); cuts.Add(Mathf.Clamp(h.b, from, to)); }
            var pts = new List<float>(cuts);
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                float a = pts[i], b = pts[i + 1], mid = (a + b) * 0.5f, len = b - a;
                if (len < 0.01f) continue;
                var ys = new List<WRect>();
                foreach (var h in holes) if (mid > h.a && mid < h.b) ys.Add(h);
                ys.Sort((x, y) => x.y0.CompareTo(y.y0));
                float cur = 0f;
                void Add(float ya, float yb)
                {
                    if (yb - ya < 0.01f) return;
                    Vector3 c = alongX ? new Vector3(mid, (ya + yb) * 0.5f, fixedC) : new Vector3(fixedC, (ya + yb) * 0.5f, mid);
                    Vector3 sz = alongX ? new Vector3(len, yb - ya, thick) : new Vector3(thick, yb - ya, len);
                    list.Add((c, sz, Quaternion.identity));
                }
                foreach (var h in ys) { Add(cur, h.y0); cur = Mathf.Max(cur, h.y1); }
                Add(cur, yTop);
            }
        }

        /// <summary>
        /// The courtyard walls with their windows. Most windows are real openings you can climb into: a niche that runs back through the wall
        /// (and a little beyond) with a glowing back panel. Windows that would open onto the safe complex stay as flat panes.
        /// </summary>
        private static void CourtyardWindows(Transform g)
        {
            var shell = new List<(Vector3, Vector3, Quaternion)>();                 // walls and niche shells (solid)
            var dark = new List<(Vector3, Vector3, Quaternion)>(); var warm = new List<(Vector3, Vector3, Quaternion)>(); var blue = new List<(Vector3, Vector3, Quaternion)>();
            var rng = new System.Random(77);
            float[] rows = { 2.8f, 5.8f, 8.8f, 11.8f };
            const float Half = 0.7f, Deep = 1.5f;
            // o: wall plane (inner face) coordinate, n: into the courtyard, tan: along the wall, thick/centre set the wall box
            var defs = new (bool alongX, float inner, float n, float centre, float thick, float from, float to, float tFrom, float tTo, int id)[]
            {
                (true, 8f, 1f, 7.75f, 0.5f, -31f, 31f, -28.5f, 28.5f, 0),      // south (shared with the buildings)
                (true, 68f, -1f, 68.5f, 1f, -31f, 31f, -28.5f, 28.5f, 1),      // north
                (false, -30f, 1f, -30.5f, 1f, 7.5f, 69f, 10.5f, 66f, 2),       // west
                (false, 30f, -1f, 30.5f, 1f, 7.5f, 69f, 10.5f, 66f, 3),        // east
            };
            var glow = new List<(Vector3 pos, bool warmCol)>();
            foreach (var d in defs)
            {
                var holes = new List<WRect>();
                if (d.id == 0) holes.Add(new WRect { a = -7f, b = -2f, y0 = 0.9f, y1 = 2.7f });                // the observation window
                if (d.id == 3) holes.Add(new WRect { a = 37f, b = 39f, y0 = 0f, y1 = 2.6f });                    // the elevator
                for (float t = d.tFrom; t <= d.tTo + 0.01f; t += 3f)
                    foreach (float y in rows)
                    {
                        if (d.id == 0 && y < 4f && t > -8f && t < -1f) continue;
                        if (d.id == 3 && Mathf.Abs(t - 38f) < 4.6f) continue;
                        double r = rng.NextDouble();
                        var list = r < 0.1 ? warm : r < 0.2 ? blue : dark;
                        bool enter = d.id != 0 || t > 12f;
                        Vector3 Pos(float tt, float yy, float depth) =>      // depth: along the wall inwards (positive = into the wall and beyond)
                            d.alongX ? new Vector3(tt, yy, d.inner - d.n * depth) : new Vector3(d.inner - d.n * depth, yy, tt);
                        if (!enter)
                        {
                            Vector3 sz = d.alongX ? new Vector3(1.1f, 1.1f, 0.06f) : new Vector3(0.06f, 1.1f, 1.1f);
                            list.Add((Pos(t, y, -0.025f), sz, Quaternion.identity));
                            continue;
                        }
                        holes.Add(new WRect { a = t - Half, b = t + Half, y0 = y - Half, y1 = y + Half });
                        float wallDepth = d.thick + (d.centre - d.inner) * d.n * 0f;      // depth of the wall itself from the inner face
                        float start = d.id == 0 ? 0.5f : 1f;
                        // niche: floor, ceiling, two sides and a back beyond the wall's outer face
                        Vector3 Sz(float w, float h, float dp) => d.alongX ? new Vector3(w, h, dp) : new Vector3(dp, h, w);
                        float mid = start + Deep * 0.5f;
                        shell.Add((Pos(t, y - Half - 0.1f, mid), Sz(2f * Half + 0.4f, 0.2f, Deep), Quaternion.identity));
                        shell.Add((Pos(t, y + Half + 0.1f, mid), Sz(2f * Half + 0.4f, 0.2f, Deep), Quaternion.identity));
                        foreach (float sdt in new[] { -1f, 1f }) shell.Add((Pos(t + sdt * (Half + 0.1f), y, mid), Sz(0.2f, 2f * Half + 0.4f, Deep), Quaternion.identity));
                        shell.Add((Pos(t, y, start + Deep + 0.1f), Sz(2f * Half + 0.4f, 2f * Half + 0.4f, 0.2f), Quaternion.identity));
                        list.Add((Pos(t, y, start + Deep - 0.01f), Sz(2f * Half, 2f * Half, 0.02f), Quaternion.identity));
                        if (list != dark) glow.Add((Pos(t, y, -1.2f), list == warm));
                    }
                WallWithRects(shell, d.alongX, d.centre, d.from, d.to, 14f, d.thick, holes);
            }
            Merged(g, "Courtyard Walls and Window Niches", shell, A.Plaster, 3f, true, SurfaceKind.Concrete, 0.05f);
            Merged(g, "Windows (dark)", dark, A.WindowDark, 1f, false);
            Merged(g, "Windows (warm)", warm, A.WindowWarm, 1f, false);
            Merged(g, "Windows (blue)", blue, A.WindowBlue, 1f, false);
            for (int i = 0; i < glow.Count; i += 2) Spot(g, "Window Glow", glow[i].pos, glow[i].warmCol ? new Color(1f, 0.7f, 0.4f) : new Color(0.45f, 0.65f, 1f), 0.8f, 7f);
        }

        // ------------------------------------------------------------------------------------------ elevators

        private static void BuildElevators(Transform root)
        {
            var g = Group(root, "Elevators");
            // A: east wall of the breakroom (inner face x = 9, z = -3); B: east wall of the courtyard (x = 30, z = 38). Both cars point +X.
            _elevA = BuildElevator(g, "Elevator (Safe Room)", new Vector3(9f, 0f, -3f), Vector3.right, "BREAKROOM", out _standA);
            _elevB = BuildElevator(g, "Elevator (Courtyard)", new Vector3(30f, 0f, 38f), Vector3.right, "COURTYARD", out _standB);
            _elevA.twin = _elevB; _elevB.twin = _elevA;
            _elevA.destination = StandMarker(_elevB.transform, _standB);
            _elevB.destination = StandMarker(_elevA.transform, _standA);
            Sign(g, "ELEVATOR\nTO THE COURTYARD", new Vector3(9f, 3.0f, -3f), Vector3.left, 0.1f, true, new Color(0.35f, 1f, 0.55f));
            Sign(g, "ELEVATOR\nBACK TO THE BREAKROOM", new Vector3(30f, 3.2f, 38f), Vector3.left, 0.16f, true, new Color(1f, 0.8f, 0.4f));
        }

        private static Transform StandMarker(Transform parent, Vector3 world)
        {
            var t = new GameObject("Stand Here").transform; t.SetParent(parent, false); t.position = world; return t;
        }

        private static Elevator BuildElevator(Transform parent, string name, Vector3 doorCenter, Vector3 into, string floorName, out Vector3 stand, bool freestanding = false)
        {
            Quaternion rot = Quaternion.LookRotation(into);
            Vector3 W(float x, float y, float z) => doorCenter + rot * new Vector3(x, y, z);
            var root = new GameObject(name); root.transform.SetParent(parent, false); root.transform.SetPositionAndRotation(doorCenter, rot);
            void Part(string n, Vector3 c, Vector3 s, Material m, bool col = true) => RBox(root.transform, n, W(c.x, c.y, c.z), s, rot, m, 1.5f, col, SurfaceKind.Metal, 0.05f);
            Part("Car Left", new Vector3(-1.8f, 1.6f, 2.9f), new Vector3(1f, 3.2f, 3.8f), A.MetalPanel);
            Part("Car Right", new Vector3(1.8f, 1.6f, 2.9f), new Vector3(1f, 3.2f, 3.8f), A.MetalPanel);
            Part("Car Back", new Vector3(0f, 1.6f, 4.3f), new Vector3(4.6f, 3.2f, 1f), A.MetalPanel);
            Part("Car Roof", new Vector3(0f, 2.9f, 2.9f), new Vector3(4.6f, 0.6f, 3.8f), A.MetalPanel);
            Part("Car Floor", new Vector3(0f, -0.5f, 2.9f), new Vector3(4.6f, 1f, 3.8f), A.Steel);
            Part("Car Strip", new Vector3(0f, 2.57f, 2.4f), new Vector3(1.4f, 0.04f, 0.3f), A.Fluoro, false);
            Part("Handrail", new Vector3(-1.26f, 0.95f, 2.9f), new Vector3(0.06f, 0.06f, 2.4f), A.Gold, false);
            Part("Handrail", new Vector3(1.26f, 0.95f, 2.9f), new Vector3(0.06f, 0.06f, 2.4f), A.Gold, false);
            if (freestanding)
            {
                // no wall to sit in: frame the doorway ourselves
                Part("Jamb Left", new Vector3(-1.55f, 1.6f, 0.5f), new Vector3(1.1f, 3.2f, 1f), A.MetalPanel);
                Part("Jamb Right", new Vector3(1.55f, 1.6f, 0.5f), new Vector3(1.1f, 3.2f, 1f), A.MetalPanel);
                Part("Lintel", new Vector3(0f, 2.9f, 0.5f), new Vector3(2f, 0.6f, 1f), A.MetalPanel);
                Part("Lintel Light", new Vector3(0f, 2.62f, -0.02f), new Vector3(1.6f, 0.1f, 0.04f), A.Fluoro, false);
            }
            Spot(root.transform, "Car Light", W(0f, 2.2f, 2.4f), new Color(0.95f, 0.95f, 0.85f), 1.2f, 6f);

            var l = RBox(root.transform, "Door Left", W(-1.55f, 1.25f, 0.1f), new Vector3(1.05f, 2.5f, 0.1f), rot, A.Steel, 1.5f, true, SurfaceKind.Metal, 0.05f);
            var r = RBox(root.transform, "Door Right", W(1.55f, 1.25f, 0.1f), new Vector3(1.05f, 2.5f, 0.1f), rot, A.Steel, 1.5f, true, SurfaceKind.Metal, 0.05f);
            RBox(l.transform, "Door Edge", l.transform.position + rot * new Vector3(0.5f, 0f, 0f), new Vector3(0.05f, 2.5f, 0.12f), rot, A.Hazard, 1f, false);
            RBox(r.transform, "Door Edge", r.transform.position + rot * new Vector3(-0.5f, 0f, 0f), new Vector3(0.05f, 2.5f, 0.12f), rot, A.Hazard, 1f, false);

            // panel inside: one big button and the floor sign
            Vector3 back = W(0f, 1.3f, 3.77f);
            var pad = MakePad(root.transform, "GO", back, -into, new Vector2(0.9f, 0.5f), new Color(0.85f, 0.8f, 0.45f));
            var sign = Text(root.transform, floorName, W(0f, 2.3f, 1.1f), 0.12f, new Color(1f, 0.55f, 0.2f), Quaternion.LookRotation(-into));
            Text(root.transform, "SLAP  GO", W(0f, 1.75f, 3.77f), 0.07f, new Color(0.9f, 0.9f, 0.7f), Quaternion.LookRotation(-into));

            var e = root.AddComponent<Elevator>();
            e.doorL = l.transform; e.doorR = r.transform; e.openOffset = 1.05f; e.ridePad = pad; e.sign = sign;
            stand = W(0f, 0.05f, 2.4f);
            return e;
        }

        // ------------------------------------------------------------------------------------------ look and feel

        private static void EnablePostProcessing(GameObject head)
        {
            try
            {
                var t = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
                if (t == null) return;
                var d = head.GetComponent(t) ?? head.AddComponent(t);
                t.GetProperty("renderPostProcessing")?.SetValue(d, true);
            }
            catch (Exception ex) { Debug.LogWarning("Post-processing flag not set: " + ex.Message); }
        }

        /// <summary>A restrained global volume: mild grading, a little bloom, a light vignette (done by reflection so it never breaks the build on other pipelines).</summary>
        private static void AddPostVolume(Transform root)
        {
            try
            {
                var volT = Type.GetType("UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
                var profT = Type.GetType("UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
                var bloomT = Type.GetType("UnityEngine.Rendering.Universal.Bloom, Unity.RenderPipelines.Universal.Runtime");
                var vigT = Type.GetType("UnityEngine.Rendering.Universal.Vignette, Unity.RenderPipelines.Universal.Runtime");
                var colT = Type.GetType("UnityEngine.Rendering.Universal.ColorAdjustments, Unity.RenderPipelines.Universal.Runtime");
                if (volT == null || profT == null) { Debug.LogWarning("Not a URP project: post-processing volume skipped."); return; }
                var go = new GameObject("Post Processing"); go.transform.SetParent(root, false);
                var vol = go.AddComponent(volT);
                volT.GetProperty("isGlobal").SetValue(vol, true);
                var profile = ScriptableObject.CreateInstance(profT);
                string path = ArtKit.Dir + "/BackroomsVolume.asset";
                AssetDatabase.CreateAsset(profile, path);
                object Add(Type c)
                {
                    var comp = profT.GetMethod("Add", new[] { typeof(Type), typeof(bool) }).Invoke(profile, new object[] { c, true });
                    AssetDatabase.AddObjectToAsset((Object)comp, profile);
                    return comp;
                }
                void P(object comp, string field, object val)
                {
                    var f = comp.GetType().GetField(field); if (f == null) return;
                    var p = f.GetValue(comp);
                    p.GetType().GetProperty("value").SetValue(p, val);
                    p.GetType().GetProperty("overrideState").SetValue(p, true);
                }
                if (bloomT != null) { var b = Add(bloomT); P(b, "intensity", 0.35f); P(b, "threshold", 1.0f); P(b, "scatter", 0.6f); }
                if (vigT != null) { var v = Add(vigT); P(v, "intensity", 0.22f); P(v, "smoothness", 0.5f); }
                if (colT != null) { var c = Add(colT); P(c, "saturation", -12f); P(c, "contrast", 8f); P(c, "colorFilter", new Color(1f, 0.97f, 0.9f)); }
                EditorUtility.SetDirty(profile);
                volT.GetProperty("sharedProfile").SetValue(vol, profile);
                AssetDatabase.SaveAssets();
            }
            catch (Exception ex) { Debug.LogWarning("Post-processing volume skipped: " + ex.Message); }
        }

        private static void AddLightProbes(Transform root)
        {
            var go = new GameObject("Light Probes"); go.transform.SetParent(root, false);
            var lpg = go.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();
            for (float x = -32f; x <= 10f; x += 5f) for (float z = -6f; z <= 6f; z += 6f) { pts.Add(new Vector3(x, 1.3f, z)); pts.Add(new Vector3(x, 3.0f, z)); }
            for (float x = -24f; x <= 24f; x += 12f) for (float z = 14f; z <= 62f; z += 12f) { pts.Add(new Vector3(x, 1.3f, z)); pts.Add(new Vector3(x, 6f, z)); }
            lpg.probePositions = pts.ToArray();
        }

        [MenuItem("Monk/Bake Lighting")]
        public static void BakeLighting()
        {
            var root = GameObject.Find("Backrooms");
            if (root == null) { Debug.LogWarning("Build the Backrooms first (Monk > Build Backrooms)."); return; }
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.GetComponent<Rigidbody>() != null || mf.GetComponentInParent<Rigidbody>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(mf.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                if (mf.sharedMesh != null && mf.sharedMesh.uv2.Length == 0 && !AssetDatabase.Contains(mf.sharedMesh)) Unwrapping.GenerateSecondaryUVSet(mf.sharedMesh);
            }
            foreach (var l in root.GetComponentsInChildren<Light>()) if (l.type != LightType.Directional && l.GetComponent<LampFlicker>() == null) l.lightmapBakeType = LightmapBakeType.Mixed;
            Lightmapping.BakeAsync();
        }
    }
}
