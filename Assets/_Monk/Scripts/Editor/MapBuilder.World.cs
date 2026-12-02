using System.Collections.Generic;
using Monk.Audio;
using Monk.Cosmetics;
using Monk.Gameplay;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private static float GroundY(float x, float z) => SuburbLayout.HeightAt(x, z);

        // ------------------------------------------------------------------ terrain

        /// <summary>The rolling hills: a grid of mesh chunks with smooth analytic normals and mesh colliders.</summary>
        private static void BuildTerrain()
        {
            const float chunk = 50f, step = 2.5f;
            int segs = Mathf.RoundToInt(chunk / step);
            int count = Mathf.RoundToInt(2f * SuburbLayout.Half / chunk);
            var group = Group("Terrain");

            for (int cz = 0; cz < count; cz++)
                for (int cx = 0; cx < count; cx++)
                {
                    float x0 = -SuburbLayout.Half + cx * chunk, z0 = -SuburbLayout.Half + cz * chunk;
                    int n = segs + 1;
                    var verts = new Vector3[n * n];
                    var norms = new Vector3[n * n];
                    var uvs = new Vector2[n * n];
                    for (int j = 0; j < n; j++)
                        for (int i = 0; i < n; i++)
                        {
                            float x = x0 + i * step, z = z0 + j * step;
                            int k = j * n + i;
                            verts[k] = new Vector3(x, GroundY(x, z), z);
                            const float e = 0.6f;
                            float dx = (GroundY(x + e, z) - GroundY(x - e, z)) / (2f * e);
                            float dz = (GroundY(x, z + e) - GroundY(x, z - e)) / (2f * e);
                            norms[k] = new Vector3(-dx, 1f, -dz).normalized;
                            uvs[k] = new Vector2(x, z) / 7f;
                        }
                    var tris = new int[segs * segs * 6];
                    int t = 0;
                    for (int j = 0; j < segs; j++)
                        for (int i = 0; i < segs; i++)
                        {
                            int v00 = j * n + i, v10 = v00 + 1, v01 = v00 + n, v11 = v01 + 1;
                            tris[t++] = v00; tris[t++] = v01; tris[t++] = v11;
                            tris[t++] = v00; tris[t++] = v11; tris[t++] = v10;
                        }
                    var mesh = new Mesh { name = $"Terrain {cx},{cz}", vertices = verts, normals = norms, uv = uvs, triangles = tris };
                    mesh.RecalculateBounds();

                    var go = new GameObject($"Terrain {cx},{cz}");
                    go.transform.SetParent(group, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = M.Grass;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                }
        }

        // -------------------------------------------------------------------- paths

        private static List<Pt> Resample(List<Pt> pts, float spacing)
        {
            var result = new List<Pt> { pts[0] };
            for (int i = 1; i < pts.Count; i++)
            {
                Pt a = pts[i - 1], b = pts[i];
                float len = Pt.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.CeilToInt(len / spacing));
                for (int s = 1; s <= steps; s++) result.Add(a + (b - a) * (s / (float)steps));
            }
            return result;
        }

        /// <summary>Dirt paths: ribbons draped over the hills, from the airlock up to the water tower and to each front door.</summary>
        private static void BuildPaths()
        {
            var decor = Group("Decor");
            int index = 0;
            foreach (var path in SuburbLayout.Paths)
            {
                var pts = Resample(path.points, 1.6f);
                int n = pts.Count;
                var verts = new Vector3[n * 2];
                var norms = new Vector3[n * 2];
                var uvs = new Vector2[n * 2];
                float run = 0f;
                for (int i = 0; i < n; i++)
                {
                    Pt prev = pts[Mathf.Max(0, i - 1)], next = pts[Mathf.Min(n - 1, i + 1)];
                    Pt d = next - prev;
                    float len = Mathf.Max(0.001f, d.Length);
                    float nx = -d.z / len, nz = d.x / len;
                    float hw = path.width * 0.5f * (1f + 0.12f * Mathf.Sin(i * 1.7f + index));   // slightly irregular edges
                    float lx = pts[i].x + nx * hw, lz = pts[i].z + nz * hw, rx = pts[i].x - nx * hw, rz = pts[i].z - nz * hw;
                    verts[i * 2] = new Vector3(lx, GroundY(lx, lz) + 0.1f, lz);
                    verts[i * 2 + 1] = new Vector3(rx, GroundY(rx, rz) + 0.1f, rz);
                    norms[i * 2] = norms[i * 2 + 1] = Vector3.up;
                    if (i > 0) run += Pt.Distance(pts[i - 1], pts[i]);
                    uvs[i * 2] = new Vector2(0f, run / 2.5f);
                    uvs[i * 2 + 1] = new Vector2(1f, run / 2.5f);
                }
                var tris = new List<int>();
                for (int i = 0; i < n - 1; i++)
                {
                    int a = i * 2, b = a + 1, c = a + 2, dd = a + 3;
                    // a=left(i) b=right(i) c=left(i+1) dd=right(i+1); wind so the surface faces up
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(dd);
                }
                var mesh = new Mesh { name = "Path" };
                mesh.vertices = verts; mesh.normals = norms; mesh.uv = uvs; mesh.triangles = tris.ToArray();
                mesh.RecalculateBounds();
                var go = new GameObject(index == 0 ? "Main Path" : "Path " + index);
                go.transform.SetParent(decor, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = M.Dirt;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                index++;
            }
        }

        // -------------------------------------------------------------------- fences

        /// <summary>White picket fences, each house's yard merged into one mesh that follows the ground.</summary>
        private static void BuildFences()
        {
            var group = Group("Fences");
            var all = SuburbLayout.Fences;
            for (int start = 0; start < all.Count; start += 4)
            {
                var boxes = new List<(Vector3, Vector3, Quaternion)>();
                for (int s = start; s < Mathf.Min(start + 4, all.Count); s++)
                {
                    Pt a = all[s].a, b = all[s].b;
                    float len = Pt.Distance(a, b);
                    if (len < 0.2f) continue;
                    Pt dir = (b - a) * (1f / len);
                    float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    Quaternion q = Quaternion.Euler(0f, yaw, 0f);

                    int pickets = Mathf.Max(2, Mathf.RoundToInt(len / 0.26f));
                    for (int i = 0; i <= pickets; i++)
                    {
                        Pt p = a + (b - a) * (i / (float)pickets);
                        boxes.Add((new Vector3(p.x, GroundY(p.x, p.z) + 0.5f, p.z), new Vector3(0.08f, 1.05f, 0.025f), q));
                    }
                    int posts = Mathf.Max(1, Mathf.CeilToInt(len / 2.4f));
                    for (int i = 0; i <= posts; i++)
                    {
                        Pt p = a + (b - a) * (i / (float)posts);
                        boxes.Add((new Vector3(p.x, GroundY(p.x, p.z) + 0.6f, p.z), new Vector3(0.12f, 1.25f, 0.12f), q));
                    }
                    foreach (float h in new[] { 0.32f, 0.78f })
                    {
                        Vector3 va = new Vector3(a.x, GroundY(a.x, a.z) + h, a.z), vb = new Vector3(b.x, GroundY(b.x, b.z) + h, b.z);
                        Vector3 d3 = vb - va;
                        boxes.Add(((va + vb) * 0.5f + dir.x * 0f * Vector3.right, new Vector3(d3.magnitude, 0.07f, 0.04f), Quaternion.FromToRotation(Vector3.right, d3.normalized)));
                    }
                }
                if (boxes.Count == 0) continue;
                var mesh = MeshKit.Merge(boxes, 1f);
                var go = new GameObject("Picket Fence");
                go.transform.SetParent(group, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = M.Trim;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        // -------------------------------------------------------------- water tower

        private static void BuildWaterTowers()
        {
            foreach (var t in SuburbLayout.Towers)
            {
                var metal = Group("Metal"); var decor = Group("Decor");
                int m0 = metal.childCount, d0 = decor.childCount;
                BuildWaterTower(t);

                // Gather the tower's parts under one root so a 'glitched' tower can be sunk, tilted or flipped as a whole.
                var root = new GameObject("Water Tower").transform;
                root.SetParent(_root, false);
                root.position = new Vector3(t.pos.x, t.baseY, t.pos.z);
                var parts = new List<Transform>();
                for (int i = m0; i < metal.childCount; i++) parts.Add(metal.GetChild(i));
                for (int i = d0; i < decor.childCount; i++) parts.Add(decor.GetChild(i));
                foreach (var p in parts) p.SetParent(root, true);
                var sp = root.gameObject.AddComponent<SurfaceProperties>();
                sp.kind = SurfaceKind.Metal; sp.slipPercentage = 0.08f;

                if (t.floating)
                {
                    root.position += Vector3.up * 60f;
                    root.rotation = Quaternion.Euler(180f, 0f, 0f);
                    foreach (var c in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);   // look but don't touch
                }
                else if (t.sink > 0f)
                {
                    root.position += Vector3.down * t.sink;
                    root.rotation = Quaternion.Euler(t.tiltX, 0f, t.tiltZ);
                }
            }
        }

        private static void BuildWaterTower(WaterTowerPlot plot)
        {
            Vector3 c = new Vector3(plot.pos.x, plot.baseY, plot.pos.z);
            Transform metal = Group("Metal");
            float legH = 13f * plot.scale, off = 2.4f * plot.scale;

            foreach (float sx in new[] { -off, off })
                foreach (float sz in new[] { -off, off })
                    Part("TowerLeg", metal, c + new Vector3(sx, (legH - 1f) * 0.5f, sz), new Vector3(0.3f, legH + 1f, 0.3f), M.TowerWhite, 1f);

            for (int level = 0; level < 3; level++)
            {
                float y0 = 0.5f + level * 4.2f, y1 = y0 + 4.2f;
                Vector3[] corners =
                {
                    new Vector3(-off, 0f, -off), new Vector3(off, 0f, -off), new Vector3(off, 0f, off), new Vector3(-off, 0f, off),
                };
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = corners[i], q = corners[(i + 1) % 4];
                    Pipe(c + p + Vector3.up * y0, c + q + Vector3.up * y1, 0.045f);
                    Pipe(c + q + Vector3.up * y0, c + p + Vector3.up * y1, 0.045f);
                    Vector3 mid = (p + q) * 0.5f;
                    bool alongX = Mathf.Abs(p.z - q.z) < 0.01f;
                    Part("TowerRing", metal, c + mid + Vector3.up * y1, alongX ? new Vector3(2f * off, 0.16f, 0.16f) : new Vector3(0.16f, 0.16f, 2f * off), M.TowerWhite, 1f, false);
                }
            }

            float top = legH;
            Part("TowerDeck", metal, c + new Vector3(0f, top + 0.1f, 0f), new Vector3(7.4f, 0.2f, 7.4f), M.Metal, 1f);
            Cylinder("TowerTank", c + new Vector3(0f, top + 0.2f + 2.4f, 0f), new Vector3(5.4f, 2.4f, 5.4f), M.TowerWhite, true, metal);
            Cylinder("TankBand", c + new Vector3(0f, top + 0.2f + 2.4f, 0f), new Vector3(5.45f, 0.14f, 5.45f), M.Metal, false, metal);
            Cylinder("TowerRoof", c + new Vector3(0f, top + 4.85f, 0f), new Vector3(4.6f, 0.3f, 4.6f), M.TowerWhite, true, metal);
            Cylinder("TowerRoof", c + new Vector3(0f, top + 5.2f, 0f), new Vector3(3.2f, 0.3f, 3.2f), M.TowerWhite, true, metal);
            Cylinder("TowerRoof", c + new Vector3(0f, top + 5.55f, 0f), new Vector3(1.6f, 0.3f, 1.6f), M.TowerWhite, true, metal);
            Cylinder("TowerFinial", c + new Vector3(0f, top + 6.1f, 0f), new Vector3(0.1f, 0.5f, 0.1f), M.Metal, false, metal);

            // A ladder up one side, and a beacon.
            float lz = -off - 0.5f;
            foreach (float sx in new[] { -0.28f, 0.28f })
                Part("LadderRail", metal, c + new Vector3(sx, (top + 0.4f) * 0.5f, lz), new Vector3(0.06f, top + 0.4f, 0.06f), M.Metal, 1f);
            for (float y = 0.5f; y < top; y += 0.42f)
                Part("LadderRung", metal, c + new Vector3(0f, y, lz), new Vector3(0.56f, 0.04f, 0.04f), M.Metal, 1f);

            var beacon = new GameObject("TowerBeacon");
            beacon.transform.SetParent(Group("Decor"), false);
            beacon.transform.position = c + new Vector3(0f, top + 6.4f, 0f);
            var l = beacon.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 22f;
            l.color = new Color(1f, 0.2f, 0.12f);
            l.shadows = LightShadows.None;
            l.enabled = false;
            var nl = beacon.AddComponent<NightLight>();
            nl.lamp = l;
            nl.intensity = 1.8f;
            Cylinder("BeaconBulb", beacon.transform.position, new Vector3(0.25f, 0.18f, 0.25f), M.LampRed);
        }

        // ------------------------------------------------------------------ lamps

        private static void BuildLamps()
        {
            foreach (var p in SuburbLayout.Lamps)
            {
                float y = GroundY(p.x, p.z);
                var root = new GameObject("Street Lamp");
                root.transform.SetParent(Group("Decor"), false);
                root.transform.position = new Vector3(p.x, y, p.z);
                Part("LampPost", Group("Metal"), new Vector3(p.x, y + 1.9f, p.z), new Vector3(0.14f, 3.8f, 0.14f), M.Metal, 1f);
                Part("LampArm", Group("Metal"), new Vector3(p.x + 0.35f, y + 3.75f, p.z), new Vector3(0.8f, 0.08f, 0.08f), M.Metal, 1f, false);
                Part("LampHead", Group("Decor"), new Vector3(p.x + 0.7f, y + 3.65f, p.z), new Vector3(0.45f, 0.14f, 0.3f), M.LedWhite, 1f, false);

                var lightGo = new GameObject("Light");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.position = new Vector3(p.x + 0.7f, y + 3.4f, p.z);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 16f;
                l.color = new Color(1f, 0.85f, 0.55f);
                l.shadows = LightShadows.None;
                l.enabled = false;
                var nl = lightGo.AddComponent<NightLight>();
                nl.lamp = l;
                nl.intensity = 1.6f;
            }
        }

        // ------------------------------------------------------- sky and day/night

        private static void BuildSkyAndDayNight(ArmLocomotion loco)
        {
            var go = new GameObject("Day Night Cycle");
            go.transform.SetParent(_root, false);

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(go.transform, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.None;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.1f;

            var stars = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(stars.GetComponent<Collider>());
            stars.name = "Star Dome";
            stars.transform.SetParent(go.transform, false);
            stars.transform.localScale = Vector3.one * 1900f;
            var sr = stars.GetComponent<MeshRenderer>();
            sr.sharedMaterial = M.Stars;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;
            stars.SetActive(true);

            var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(moon.GetComponent<Collider>());
            moon.name = "Moon";
            moon.transform.SetParent(go.transform, false);
            moon.transform.localScale = Vector3.one * 55f;
            var mr = moon.GetComponent<MeshRenderer>();
            mr.sharedMaterial = M.Moon;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var cycle = go.AddComponent<DayNightCycle>();
            cycle.sun = sun;
            cycle.skyMaterial = M.Sky;
            cycle.starDome = sr;
            cycle.starMaterial = M.Stars;
            cycle.moon = moon.transform;
            cycle.windowGlow = M.WindowGlass;

            var lights = new GameObject("Night Lights");
            lights.transform.SetParent(go.transform, false);
            var manager = lights.AddComponent<NightLightManager>();
            manager.target = loco.head;
            manager.maxLit = 6;

            // Preview settings (the cycle drives these at runtime).
            RenderSettings.skybox = M.Sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.8f, 0.88f, 0.96f);
            RenderSettings.fogDensity = 0.0032f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.69f, 0.79f);

            var cam = loco.head.GetComponent<Camera>();
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.farClipPlane = 1200f;
            }
        }

        private static void BuildAudio(ArmLocomotion loco)
        {
            var go = new GameObject("Outdoor Ambience");
            go.transform.SetParent(_root, false);
            go.AddComponent<OutdoorAmbience>();
        }

        // ------------------------------------------------- player, spawn and gameplay

        private static ArmLocomotion BuildPlayerAndGameplay()
        {
            Vector3 start = _menuStart;   // you start in the main-menu box
            var loco = GymBuilder.BuildPlayer(_root, new Vector3(start.x, start.y + 0.1f, start.z), M);

            var health = loco.gameObject.AddComponent<PlayerHealth>();
            health.locomotion = loco;
            health.startCheckpoint = start + Vector3.up * 1.3f;
            // Safety net: if anything ever lets you out of the world you are sent back to your last checkpoint.
            health.limitToArea = true;
            _villageBounds = new Bounds(new Vector3(0f, 60f, 0f), new Vector3(SuburbLayout.Half * 2f + 8f, 260f, SuburbLayout.Half * 2f + 8f));
            health.playArea = _menuBounds;

            loco.gameObject.AddComponent<HandInteractor>().locomotion = loco;
            var spawn = loco.gameObject.AddComponent<RandomSpawn>();
            spawn.locomotion = loco;
            spawn.health = health;

            var cosmetics = loco.GetComponent<AvatarCosmetics>();
            var loading = loco.gameObject.AddComponent<LoadingScreen>();
            loading.cam = loco.head.GetComponent<Camera>();
            loading.cosmetics = cosmetics;
            loading.spawn = spawn;

            var gun = loco.gameObject.AddComponent<Gun>();
            gun.avatar = loco.GetComponent<UpperBodyAvatar>();
            gun.metal = M.Metal;

            var gameSettings = loco.gameObject.AddComponent<GameSettings>();
            gameSettings.locomotion = loco;
            _gameSettings = gameSettings;

            var needs = loco.gameObject.AddComponent<PlayerNeeds>();
            needs.health = health;

            // Sleeping fades the screen through a black quad just in front of the eyes.
            var fadeQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(fadeQuad.GetComponent<Collider>());
            fadeQuad.name = "ScreenFade";
            fadeQuad.transform.SetParent(loco.head, false);
            fadeQuad.transform.localPosition = new Vector3(0f, 0f, 0.22f);
            fadeQuad.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            // a Quad faces -Z, which is already towards the eyes
            var fr = fadeQuad.GetComponent<MeshRenderer>();
            fr.sharedMaterial = M.FadeBlack;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var fader = loco.gameObject.AddComponent<ScreenFader>();
            fader.quad = fr;

            return loco;
        }

        // ------------------------------------------------- spawn points and culling

        private static Transform _villageArrival;
        private static Bounds _villageBounds;

        /// <summary>Where you land in the village after falling out of Level 0: the living room of the safe house.</summary>
        private static void BuildSpawnPoints()
        {
            var sp = SuburbLayout.Spawns[0];
            var go = new GameObject("Village Arrival");
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(new Vector3(sp.pos.x, GroundY(sp.pos.x, sp.pos.z) + 0.05f + sp.lift, sp.pos.z), Quaternion.Euler(0f, sp.yaw, 0f));
            _villageArrival = go.transform;
        }

        /// <summary>Far houses are switched off so the headset only draws the ones around you.</summary>
        private static void BuildHouseCulling(ArmLocomotion loco, List<Transform> houses)
        {
            var go = new GameObject("House Culling");
            go.transform.SetParent(_root, false);
            var cv = go.AddComponent<ChunkVisibility>();
            cv.target = loco.head;
            cv.radius = 130f;
            cv.hysteresis = 15f;
            cv.blockSize = 30f;
            cv.blocks = new GameObject[houses.Count];
            cv.centers = new Vector3[houses.Count];
            for (int i = 0; i < houses.Count; i++)
            {
                cv.blocks[i] = houses[i].gameObject;
                cv.centers[i] = houses[i].position;
            }
        }

        // ------------------------------------------------- monsters and the way out

        private static void BuildMonsters(ArmLocomotion loco)
        {
            var health = loco.GetComponent<PlayerHealth>();
            var safe = SuburbLayout.Houses[SuburbLayout.SafeHouse];
            var safeC = new Vector3(safe.pos.x, safe.baseY, safe.pos.z);
            var rng = new System.Random(SuburbLayout.Seed ^ 0x3011);
            var group = new GameObject("Monsters").transform;
            group.SetParent(_root, false);
            for (int i = 0; i < 2; i++)
            {
                Pt p = new Pt(0f, 0f);
                for (int k = 0; k < 100; k++)
                {
                    p = RandomOpenPoint(rng, 20f, SuburbLayout.Half - 80f);
                    if (Pt.Distance(p, safe.pos) > 110f) break;
                }
                var go = new GameObject("Tall One " + (i + 1));
                go.transform.SetParent(group, false);
                go.transform.position = new Vector3(p.x, GroundY(p.x, p.z), p.z);
                var m = go.AddComponent<Monster>();
                m.template = M.Suit;
                m.player = health;
                m.safeCenter = safeC;
                m.roamRadius = SuburbLayout.Half - 80f;
            }
        }

        private static void BuildGameFlow(ArmLocomotion loco)
        {
            var go = new GameObject("Game Flow");
            go.transform.SetParent(_root, false);
            var flow = go.AddComponent<GameFlow>();
            flow.locomotion = loco;
            flow.health = loco.GetComponent<PlayerHealth>();
            flow.cam = loco.head.GetComponent<Camera>();
            flow.poolSpawn = _poolSpawn;
            flow.poolBounds = _poolBounds;
            flow.villageArrival = _villageArrival;
            flow.villageBounds = _villageBounds;
            flow.level0Bounds = _l0Bounds;
            flow.menuBounds = _menuBounds;
            flow.lobbyBounds = _lobbyBounds;
            flow.menuSpawn = _menuSpawn;
            flow.lobbySpawn = _lobbySpawn;
            flow.level0Spawns = _l0SpawnObjects.ToArray();
            flow.level0Objects = new[] { _bacteriaGroup.gameObject };
            flow.freezeMaterial = new Material(M.FadeBlack) { color = Color.white };
            flow.blackMaterial = new Material(M.FadeBlack) { color = Color.black };
            var hide = new List<GameObject>();
            foreach (var n in new[] { "Day Night Cycle", "Outdoor Ambience", "Monsters" })
            {
                var t = _root.Find(n);
                if (t != null) hide.Add(t.gameObject);
            }
            flow.hideInPool = hide.ToArray();
        }
    }
}
