using System.Collections.Generic;
using Monk.Audio;
using Monk.Cosmetics;
using Monk.Gameplay;
using Monk.Hub;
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
            const float chunk = 45f, step = 2.5f;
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

        private static void BuildWaterTower()
        {
            Vector3 c = new Vector3(SuburbLayout.TowerPos.x, SuburbLayout.TowerBaseY, SuburbLayout.TowerPos.z);
            Transform metal = Group("Metal");
            const float legH = 13f, off = 2.4f;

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

        // ------------------------------------------------------------- CCTV cameras

        private struct CctvRig { public Camera cam; public Light light; public string title; }

        private static CctvRig MakeCctv(string title, Vector3 pos, Vector3 lookAt)
        {
            Vector3 dir = (lookAt - pos).normalized;
            var body = Part("CctvBody", Group("Decor"), pos, new Vector3(0.22f, 0.2f, 0.42f), M.Rack, 1f, false);
            body.transform.rotation = Quaternion.LookRotation(dir);
            var lens = Cylinder("CctvLens", pos + dir * 0.24f, new Vector3(0.1f, 0.03f, 0.1f), M.LedRed);
            lens.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90f, 0f, 0f);

            var go = new GameObject("CCTV " + title);
            go.transform.SetParent(Group("Decor"), false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.enabled = false;
            var lightGo = new GameObject("AssistLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.4f, 1.2f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 18f;
            light.intensity = 1.4f;
            light.color = new Color(1f, 0.92f, 0.7f);
            light.shadows = LightShadows.None;
            light.enabled = false;
            return new CctvRig { cam = cam, light = light, title = title };
        }

        private static List<CctvRig> BuildWorldCctv()
        {
            var rigs = new List<CctvRig>();
            var hubO = SuburbLayout.HubOrigin;
            var tower = SuburbLayout.TowerPos;
            Vector3 towerTop = new Vector3(tower.x, SuburbLayout.TowerBaseY + 14.5f, tower.z + 3f);

            rigs.Add(MakeCctv("CAM 01  WATER TOWER", towerTop, new Vector3(hubO.x + 20f, 4f, hubO.z - 20f)));
            rigs.Add(MakeCctv("CAM 02  ARRIVALS", new Vector3(hubO.x + 31f, 4.8f, hubO.z - 2f), new Vector3(hubO.x + 30f, 0.5f, hubO.z - 40f)));

            string[] names = { "CAM 03  MAPLE ST", "CAM 04  ELM ST", "CAM 05  OAK ST" };
            int step = Mathf.Max(1, SuburbLayout.Houses.Count / 3);
            for (int i = 0; i < 3 && i * step < SuburbLayout.Houses.Count; i++)
            {
                var h = SuburbLayout.Houses[i * step];
                Pt eaves = h.ToWorld(2f, 5.4f), look = h.ToWorld(0f, 22f);
                rigs.Add(MakeCctv(names[i], new Vector3(eaves.x, h.baseY + 6.0f, eaves.z), new Vector3(look.x, GroundY(look.x, look.z) + 1f, look.z)));
            }

            var main = SuburbLayout.Paths[0].points;
            var pp = main[Mathf.Min(main.Count - 1, 34)];
            var pn = main[Mathf.Min(main.Count - 1, 38)];
            rigs.Add(MakeCctv("CAM 06  HILL PATH", new Vector3(pp.x, GroundY(pp.x, pp.z) + 3.2f, pp.z), new Vector3(pn.x, GroundY(pn.x, pn.z) + 1f, pn.z)));
            return rigs;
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
            Vector3 start = _spawnPads[0].position;
            var loco = GymBuilder.BuildPlayer(_root, new Vector3(start.x, start.y + 0.1f, start.z), M);

            var health = loco.gameObject.AddComponent<PlayerHealth>();
            health.locomotion = loco;
            health.startCheckpoint = start + Vector3.up * 1.3f;
            // Safety net: if anything ever lets you out of the world you are sent back to the hub.
            health.limitToArea = true;
            health.playArea = new Bounds(new Vector3(0f, 60f, 0f), new Vector3(SuburbLayout.Half * 2f + 8f, 260f, SuburbLayout.Half * 2f + 8f));

            loco.gameObject.AddComponent<HandInteractor>().locomotion = loco;
            loco.gameObject.AddComponent<HandImpactAudio>().locomotion = loco;
            var spawn = loco.gameObject.AddComponent<RandomSpawn>();
            spawn.locomotion = loco;
            spawn.health = health;

            var needs = loco.gameObject.AddComponent<PlayerNeeds>();
            needs.health = health;
            var wrist = loco.gameObject.AddComponent<WristStatus>();
            wrist.locomotion = loco;
            wrist.needs = needs;
            wrist.health = health;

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

            // Wire the wardrobe to the player's avatar.
            var cosmetics = loco.GetComponent<AvatarCosmetics>();
            foreach (var b in _cosButtons) b.cosmetics = cosmetics;
            if (_wardrobe != null) _wardrobe.cosmetics = cosmetics;
            return loco;
        }
    }
}
