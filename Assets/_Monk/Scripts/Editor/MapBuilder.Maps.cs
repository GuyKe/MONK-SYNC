using System;
using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        // ------------------------------------------------------------------------------------------ registry and shared helpers

        private static readonly Elevator[] _mapElevs = new Elevator[10];
        private static readonly Transform[] _mapStands = new Transform[10];
        private static readonly Camera[] _mapCams = new Camera[10];
        private static readonly string[] MapTitles = { "THE COURTYARD", "HOTEL HALL", "THE RED HOUSE", "NIGHT HILL", "PICKET HILLS", "STAIRWELL", "FOGGY CITY", "BLUEBELL CORRIDOR", "THE MONOLITH", "TUBE WORLD" };

        private static Camera MakeCam(Transform g, Vector3 pos, Vector3 target, float fov)
        {
            var go = new GameObject("Security Camera"); go.transform.SetParent(g, false);
            go.transform.position = pos; go.transform.rotation = Quaternion.LookRotation(target - pos);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.2f; cam.farClipPlane = 400f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.6f, 0.7f, 0.75f); cam.enabled = false;
            return cam;
        }

        /// <summary>Elevator, climate zone and TV camera for one picture map.</summary>
        private static void RegisterMap(int level, Transform g, Vector3 doorCenter, Vector3 into, bool free, Bounds zb, Color fog, float dens, Color amb, float sun, Material sky, Vector3 camPos, Vector3 camTarget)
        {
            string title = MapTitles[level];
            var e = BuildElevator(g, "Elevator (" + title + ")", doorCenter, into, title, out var stand, free);
            e.twin = _elevA; e.destination = _elevB.destination;
            _mapElevs[level] = e; _mapStands[level] = StandMarker(e.transform, stand);
            var zo = new GameObject(title + " Atmosphere"); zo.transform.SetParent(g, false);
            var z = zo.AddComponent<ZoneAtmosphere>();
            z.zone = Zone.Outpost; z.bounds = zb; z.fog = fog; z.fogDensity = dens; z.ambient = amb; z.sun = sun; z.sky = sky != null; z.skybox = sky; z.loop = null; z.loopVolume = 0f;
            _mapCams[level] = MakeCam(g, camPos, camTarget, 75f);
            Text(g, title, e.transform.TransformPoint(new Vector3(0f, 3.5f, 0.2f)), 0.4f, new Color(1f, 0.9f, 0.6f), Quaternion.LookRotation(-into));
        }

        private static void AddWrap(Transform g, Vector3 centre, Vector3 axis, float limit, float shift, float radius)
        {
            var w = g.gameObject.AddComponent<EndlessWrap>();
            w.centre = centre; w.axis = axis; w.limit = limit; w.shift = shift; w.activeRadius = radius;
        }

        /// <summary>A grid mesh whose height comes from h(x, z) (coordinates relative to o): hills with a collider.</summary>
        private static GameObject TerrainMesh(Transform parent, string name, Vector3 o, float x0, float x1, float z0, float z1, float cell, Func<float, float, float> h, Material mat, float tile)
        {
            int nx = Mathf.CeilToInt((x1 - x0) / cell), nz = Mathf.CeilToInt((z1 - z0) / cell);
            var v = new Vector3[(nx + 1) * (nz + 1)]; var uv = new Vector2[v.Length];
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
                {
                    float x = x0 + i * cell, z = z0 + j * cell;
                    v[j * (nx + 1) + i] = new Vector3(x, h(x, z), z); uv[j * (nx + 1) + i] = new Vector2(x / tile, z / tile);
                }
            var t = new int[nx * nz * 6]; int k = 0;
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + (nx + 1), d = c + 1;
                    t[k++] = a; t[k++] = c; t[k++] = d; t[k++] = a; t[k++] = d; t[k++] = b;
                }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, uv = uv, triangles = t };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = o;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            go.AddComponent<MeshCollider>().sharedMesh = mesh; Surface(go, SurfaceKind.Grass, 0.03f);
            return go;
        }

        /// <summary>A flat ribbon that follows the terrain (a path or road).</summary>
        private static void Ribbon(Transform parent, string name, Vector3 o, float xCentre, float half, float z0, float z1, float step, Func<float, float, float> h, float lift, Material mat, float tile)
        {
            int n = Mathf.CeilToInt((z1 - z0) / step);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float z = z0 + i * step;
                v.Add(new Vector3(xCentre - half, h(xCentre - half, z) + lift, z)); uv.Add(new Vector2(0f, z / tile));
                v.Add(new Vector3(xCentre + half, h(xCentre + half, z) + lift, z)); uv.Add(new Vector2(1f, z / tile));
                if (i < n) { int a = i * 2; t.Add(a); t.Add(a + 2); t.Add(a + 3); t.Add(a); t.Add(a + 3); t.Add(a + 1); }
            }
            var mesh = new Mesh { name = name, vertices = v.ToArray(), uv = uv.ToArray(), triangles = t.ToArray() };
            mesh.RecalculateNormals();
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = o;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        }

        private static void Boxes(Transform parent, string name, List<(Vector3, Vector3, Quaternion)> list, Material mat, bool collider = false) =>
            Merged(parent, name, list, mat, 1f, collider, SurfaceKind.Wood, 0.03f);

        /// <summary>A gabled house: body, a 45-degree roof (a rotated beam), a door and a window on the front (-Z side of the yaw).</summary>
        private static void House(List<(Vector3, Vector3, Quaternion)> walls, List<(Vector3, Vector3, Quaternion)> roofs, List<(Vector3, Vector3, Quaternion)> dark, Vector3 pos, float yaw, float w, float d, float h)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 P(float x, float y, float z) => pos + q * new Vector3(x, y, z);
            walls.Add((P(0f, h * 0.5f, 0f), new Vector3(w, h, d), q));
            float s = (w + 0.6f) / 1.4142f;
            roofs.Add((P(0f, h, 0f), new Vector3(s, s, d + 0.5f), q * Quaternion.Euler(0f, 0f, 45f)));
            dark.Add((P(-w * 0.2f, 1.0f, -d * 0.5f - 0.02f), new Vector3(0.9f, 2f, 0.06f), q));
            dark.Add((P(w * 0.22f, h * 0.55f, -d * 0.5f - 0.02f), new Vector3(1f, 1f, 0.06f), q));
            if (h > 4.5f) dark.Add((P(-w * 0.2f, h * 0.78f, -d * 0.5f - 0.02f), new Vector3(1f, 0.9f, 0.06f), q));
        }

        /// <summary>A picket fence along a curve p(t): pickets plus two rails, following the ground.</summary>
        private static void Fence(List<(Vector3, Vector3, Quaternion)> list, Func<float, Vector3> p, float t0, float t1, float step, float height)
        {
            Vector3 prev = p(t0);
            for (float t = t0 + step; t <= t1 + 0.001f; t += step)
            {
                Vector3 cur = p(t), dir = cur - prev; float len = dir.magnitude;
                if (len < 0.01f) { prev = cur; continue; }
                var rot = Quaternion.LookRotation(dir.normalized);
                list.Add((cur + Vector3.up * height * 0.5f, new Vector3(0.16f, height, 0.04f), rot));
                list.Add((Vector3.Lerp(prev, cur, 0.5f) + Vector3.up * height * 0.3f, new Vector3(0.04f, 0.07f, len), rot));
                list.Add((Vector3.Lerp(prev, cur, 0.5f) + Vector3.up * height * 0.75f, new Vector3(0.04f, 0.07f, len), rot));
                prev = cur;
            }
        }

        private static void CloudPuffs(Transform g, Vector3 centre, float radius, int count, int seed, float y0, float y1)
        {
            var rng = new System.Random(seed);
            var parts = new List<(Mesh, Matrix4x4)>();
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * 6.283f, r = radius * (0.5f + 0.5f * (float)rng.NextDouble());
                Vector3 p = centre + new Vector3(Mathf.Cos(a) * r, y0 + (float)rng.NextDouble() * (y1 - y0), Mathf.Sin(a) * r);
                for (int k = 0; k < 4; k++)
                    parts.Add((Shapes.Sphere(), Matrix4x4.TRS(p + new Vector3(k * 22f - 30f, (float)rng.NextDouble() * 6f, (float)rng.NextDouble() * 14f), Quaternion.identity, new Vector3(50f + k * 8f, 16f, 32f))));
            }
            MergeMeshes(g, "Clouds", parts, A.CloudPuff);
        }

        // ------------------------------------------------------------------------------------------ all picture maps

        private static void BuildPictureMaps(Transform root)
        {
            _mapElevs[0] = _elevB; _mapStands[0] = _elevB.destination;
            var o = new Vector3[10];
            for (int i = 1; i < 10; i++) o[i] = new Vector3(600f + ((i - 1) % 3) * 600f, 0f, ((i - 1) / 3) * 600f - 600f);
            BuildHotelHall(Group(root, "Map: Hotel Hall"), o[1]);
            BuildHillMap(Group(root, "Map: The Red House"), o[2], 2);
            BuildHillMap(Group(root, "Map: Night Hill"), o[3], 3);
            BuildPicketHills(Group(root, "Map: Picket Hills"), o[4]);
            BuildStairwell(Group(root, "Map: Stairwell"), o[5]);
            BuildFoggyCity(Group(root, "Map: Foggy City"), o[6]);
            BuildBluebellCorridor(Group(root, "Map: Bluebell Corridor"), o[7]);
            BuildMonolith(Group(root, "Map: The Monolith"), o[8]);
            BuildTubeWorld(Group(root, "Map: Tube World"), o[9]);
            // the breakroom elevator goes wherever the selected tape says
            _elevA.mapTwins = _mapElevs;
            _elevA.mapDests = _mapStands;
        }

        // ------------------------------------------------------------------------------------------ 1. hotel hall (endless)

        private static void BuildHotelHall(Transform g, Vector3 o)
        {
            Vector3 W(float x, float y, float z) => o + new Vector3(x, y, z);
            const float L = 146f;
            Box(g, "Hall Floor", W(0f, -0.5f, 0f), new Vector3(4f, 1f, L), Tint(A.Planks, new Color(0.4f, 0.3f, 0.25f)), 2f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Hall Runner", W(0f, 0.012f, 0f), new Vector3(2.2f, 0.024f, L), A.HallCarpet, 2.2f, true, SurfaceKind.Carpet, 0.01f);
            var walls = new List<(Vector3, Vector3, Quaternion)>();
            walls.Add((W(-2.5f, 1.9f, 0f), new Vector3(1f, 3.8f, L), Quaternion.identity));
            WallWithRects(walls, false, o.x + 2.5f, o.z - L / 2, o.z + L / 2, 3.8f, 1f, new List<WRect> { new WRect { a = o.z - 1f, b = o.z + 1f, y0 = 0f, y1 = 2.6f } });
            Merged(g, "Hall Walls", walls, A.HallPaper, 2f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Hall Ceiling", W(0f, 4.05f, 0f), new Vector3(6f, 0.5f, L), A.CreamPaint, 3f, true, SurfaceKind.Concrete, 0.05f);
            // wainscot, chair rail, skirting, crown moulding
            var cream = new List<(Vector3, Vector3, Quaternion)>(); var gold = new List<(Vector3, Vector3, Quaternion)>();
            cream.Add((W(-1.97f, 0.55f, 0f), new Vector3(0.06f, 1.1f, L), Quaternion.identity));
            cream.Add((W(1.97f, 0.55f, -37f), new Vector3(0.06f, 1.1f, 72f), Quaternion.identity));
            cream.Add((W(1.97f, 0.55f, 37f), new Vector3(0.06f, 1.1f, 72f), Quaternion.identity));
            foreach (float sx in new[] { -1.96f, 1.96f }) { gold.Add((W(sx, 1.12f, 0f), new Vector3(0.1f, 0.07f, L), Quaternion.identity)); gold.Add((W(sx, 3.7f, 0f), new Vector3(0.14f, 0.12f, L), Quaternion.identity)); gold.Add((W(sx, 0.08f, 0f), new Vector3(0.1f, 0.16f, L), Quaternion.identity)); }
            Merged(g, "Wainscot", cream, A.CreamPaint, 1f, false);
            Merged(g, "Gold Trim", gold, A.Gold, 1f, false);
            // doors, paintings, lamps: everything repeats every 12 m so the hall can loop
            var doors = new List<(Vector3, Vector3, Quaternion)>(); var frames = new List<(Vector3, Vector3, Quaternion)>(); var knobs = new List<(Vector3, Vector3, Quaternion)>();
            var pics = new List<(Vector3, Vector3, Quaternion)>(); var sconces = new List<(Vector3, Vector3, Quaternion)>();
            for (int k = -12; k < 12; k++)
            {
                float z = 3f + 6f * k;
                foreach (float sx in new[] { -1f, 1f })
                {
                    doors.Add((W(sx * 1.93f, 1.15f, z), new Vector3(0.1f, 2.3f, 1f), Quaternion.identity));
                    frames.Add((W(sx * 1.95f, 1.2f, z), new Vector3(0.08f, 2.4f, 1.2f), Quaternion.identity));
                    knobs.Add((W(sx * 1.86f, 1.05f, z + 0.4f), new Vector3(0.08f, 0.08f, 0.08f), Quaternion.identity));
                }
            }
            for (int k = -6; k <= 6; k++)
            {
                float z = 12f * k;
                pics.Add((W(-1.95f, 1.9f, z + 9f), new Vector3(0.05f, 1f, 0.7f), Quaternion.identity));
                sconces.Add((W(-1.9f, 2.2f, z + 6f), new Vector3(0.12f, 0.2f, 0.12f), Quaternion.identity));
                sconces.Add((W(1.9f, 2.2f, z + 6f), new Vector3(0.12f, 0.2f, 0.12f), Quaternion.identity));
                var lamp = Spot(g, "Hall Light", W(0f, 3.0f, z), new Color(1f, 0.78f, 0.45f), 1.6f, 10f);
                Shape(g, "Ceiling Lamp", Shapes.Sphere(), Tint(A.Gold, new Color(0.25f, 0.18f, 0.1f)), W(0f, 3.45f, z), new Vector3(0.7f, 0.25f, 0.7f));
                Shape(g, "Lamp Glow", Shapes.Sphere(), A.TungstenBulb, W(0f, 3.38f, z), new Vector3(0.5f, 0.12f, 0.5f));
            }
            Merged(g, "Door Frames", frames, A.CreamPaint, 1f, false);
            Merged(g, "Doors", doors, A.DoorWood, 1f, false);
            Merged(g, "Door Knobs", knobs, A.Gold, 1f, false);
            Merged(g, "Paintings", pics, A.WoodPanel, 1f, false);
            Merged(g, "Sconces", sconces, A.TungstenBulb, 1f, false);
            RegisterMap(1, g, W(2f, 0f, 0f), Vector3.right, false, new Bounds(W(0f, 2f, 0f), new Vector3(14f, 8f, L + 10f)),
                new Color(0.34f, 0.24f, 0.14f), 0.022f, new Color(0.6f, 0.46f, 0.3f), 0f, null, W(0f, 3.2f, -70f), W(0f, 1.2f, 40f));
            AddWrap(g, o, Vector3.forward, 36f, 48f, 12f);
            Text(g, "ROOM 3:33", W(1.9f, 2.45f, 3f), 0.08f, new Color(1f, 0.85f, 0.4f), Quaternion.LookRotation(Vector3.right));
        }

        // ------------------------------------------------------------------------------------------ 2 and 3. the hill maps

        private static void BuildHillMap(Transform g, Vector3 o, int level)
        {
            Vector3 W(float x, float y, float z) => o + new Vector3(x, y, z);
            bool night = level == 3;
            float Hh = night ? 34f : 22f, Ln = night ? 90f : 100f;
            Func<float, float, float> H = (x, z) => { float s = Mathf.Clamp01(z / Ln); return Hh * s * s * (3f - 2f * s); };
            var grass = night ? Tint(A.FieldGrass, new Color(0.5f, 0.55f, 0.3f)) : A.FieldGrass;
            TerrainMesh(g, "Hill", o, -170f, 170f, -60f, 230f, 4f, H, grass, 8f);
            var white = new List<(Vector3, Vector3, Quaternion)>(); var walls = new List<(Vector3, Vector3, Quaternion)>(); var roofs = new List<(Vector3, Vector3, Quaternion)>(); var dark = new List<(Vector3, Vector3, Quaternion)>();
            if (!night)
            {
                Ribbon(g, "Path", o, 0f, 1.1f, 0f, Ln + 30f, 2f, H, 0.03f, Tint(A.Paving, new Color(0.9f, 0.88f, 0.8f)), 4f);
                foreach (float side in new[] { -1.9f, 1.9f }) { float sx = side; Fence(white, t => W(sx, H(sx, t), t), 0f, Ln + 30f, 0.8f, 1.1f); }
                House(walls, roofs, dark, W(0f, H(0f, Ln + 32f), Ln + 32f), 0f, 6f, 8f, 4.5f);
                Merged(g, "Fence", white, A.PaintWhite, 1f, false);
                Merged(g, "House", walls, A.WhiteHouse, 1f, false); Merged(g, "Roof", roofs, A.RoofRed, 1f, false); Merged(g, "House Details", dark, A.Screen, 1f, false);
                CloudPuffs(g, W(0f, 0f, 100f), 380f, 6, 4, 140f, 200f);
            }
            else
            {
                Ribbon(g, "Road", o, 0f, 3.4f, 0f, Ln + 30f, 2f, H, 0.03f, A.Asphalt, 6f);
                Ribbon(g, "Road Line", o, 0f, 0.07f, 0f, Ln + 30f, 2f, H, 0.05f, A.PaintYellow, 6f);
                for (int i = 0; i < 8; i++)
                {
                    float x = -49f + 14f * i;
                    House(walls, roofs, dark, W(x, H(x, Ln + 18f) - 0.3f, Ln + 18f), 0f, 8f, 7f, 6f);
                }
                Merged(g, "Houses", walls, Tint(A.WhiteHouse, new Color(0.42f, 0.46f, 0.42f)), 1f, false); Merged(g, "Roofs", roofs, A.RoofDark, 1f, false);
                Merged(g, "House Windows", dark, A.WindowBlue, 1f, false);
            }
            RegisterMap(level, g, W(0f, 0f, -12f), Vector3.back, true, new Bounds(W(0f, 40f, 80f), new Vector3(380f, 140f, 340f)),
                night ? new Color(0.02f, 0.03f, 0.025f) : new Color(0.72f, 0.82f, 0.92f), night ? 0.012f : 0.0014f, night ? new Color(0.2f, 0.24f, 0.2f) : new Color(0.7f, 0.74f, 0.72f),
                night ? 0f : 1.1f, night ? A.SkyNight : A.SkyDay, W(-6f, 3f, -28f), W(0f, Hh * 0.7f, Ln * 0.9f));
        }

        // ------------------------------------------------------------------------------------------ 4. picket hills

        private static void BuildPicketHills(Transform g, Vector3 o)
        {
            Vector3 W(float x, float y, float z) => o + new Vector3(x, y, z);
            Func<float, float, float> H = (x, z) =>
            {
                float r = Mathf.Sqrt(x * x + z * z), flat = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((r - 22f) / 45f));
                return flat * (12f + 10f * Mathf.Sin(x / 37f) * Mathf.Cos(z / 29f) + 7f * Mathf.Sin((x + z) / 23f) + 4f * Mathf.Sin(x / 13f) * Mathf.Sin(z / 17f));
            };
            TerrainMesh(g, "Rolling Hills", o, -220f, 220f, -220f, 220f, 5f, H, A.FieldGrass, 8f);
            var fence = new List<(Vector3, Vector3, Quaternion)>();
            // a tall garden fence round the arrival point, a gate-gap to the south, then long runs over the hills
            Fence(fence, t => { float a = t * Mathf.Deg2Rad; var p = new Vector3(Mathf.Sin(a) * 11f, 0f, Mathf.Cos(a) * 11f); return W(p.x, H(p.x, p.z), p.z); }, 20f, 340f, 12f * 0.2f, 1.6f);
            Fence(fence, t => { float z = 40f + 12f * Mathf.Sin(t / 30f); return W(t, H(t, z), z); }, -200f, 200f, 0.8f, 1.2f);
            Fence(fence, t => { float x = -70f + 10f * Mathf.Sin(t / 25f); return W(x, H(x, t), t); }, -200f, 200f, 0.8f, 1.2f);
            Fence(fence, t => { float x = 60f + t * 0.5f, z = -60f + t; return W(x, H(x, z), z); }, -100f, 220f, 0.8f, 1.2f);
            Merged(g, "Picket Fences", fence, A.PaintWhite, 1f, false);
            var walls = new List<(Vector3, Vector3, Quaternion)>(); var roofs = new List<(Vector3, Vector3, Quaternion)>(); var dark = new List<(Vector3, Vector3, Quaternion)>();
            var rng = new System.Random(14);
            for (int i = 0; i < 26; i++)
            {
                float x = -190f + (float)rng.NextDouble() * 380f, z = -190f + (float)rng.NextDouble() * 380f;
                if (Mathf.Sqrt(x * x + z * z) < 45f) continue;
                House(walls, roofs, dark, W(x, H(x, z) - 0.3f, z), (float)rng.NextDouble() * 360f, 5f + (float)rng.NextDouble() * 3f, 7f + (float)rng.NextDouble() * 3f, 4f);
            }
            Merged(g, "Houses", walls, A.WhiteHouse, 1f, false); Merged(g, "Roofs", roofs, A.RoofBrown, 1f, false); Merged(g, "House Details", dark, A.Screen, 1f, false);
            // a lamp post at the gate
            Box(g, "Lamp Post", W(4f, 1.6f, -9f), new Vector3(0.12f, 3.2f, 0.12f), A.Steel, 1f, false);
            Box(g, "Lamp Head", W(4f, 3.3f, -9f), new Vector3(0.5f, 0.2f, 0.5f), A.TungstenBulb, 1f, false);
            CloudPuffs(g, o, 420f, 9, 8, 110f, 190f);
            RegisterMap(4, g, W(0f, 0f, -6f), Vector3.back, true, new Bounds(W(0f, 30f, 0f), new Vector3(480f, 160f, 480f)),
                new Color(0.78f, 0.82f, 0.76f), 0.0025f, new Color(0.72f, 0.74f, 0.64f), 1.0f, A.SkyDay, W(0f, 5f, -40f), W(0f, 14f, 90f));
        }
    }
}
