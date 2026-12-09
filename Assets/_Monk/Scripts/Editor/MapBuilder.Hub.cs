using System;
using System.Collections.Generic;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using Monk.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Monk.EditorTools
{
    /// <summary>
    /// The current map ("the hub"), built from boxes and meshes (no imported models). You spawn on grass in a wooden nook with a mirror in front of you.
    /// On your left a stone tunnel leads to the shop (two floors: the equip station, computer, collectibles room, a fashion floor and a mirror room).
    /// Behind you is a big grass field with a shallow circular pit and a climbable tree in its middle, then a fountain, then a cliff with a waterfall and a huge ore cave behind it.
    /// On your right is the gamemode room: blocked off, with a WIP sign.
    /// </summary>
    public static partial class MapBuilder
    {
        // world layout: +Z is the way the spawn faces. The shop sits at x -36..10 (the old safe complex), the nook at x 32.5..43.5, the field behind it (-Z).
        private static readonly Vector3 HubSpawn = new Vector3(38f, 0.05f, -5f);
        private static readonly Vector2 PitCentre = new Vector2(40f, -42f);
        private const float PitRadius = 15f, PitDepth = 1.2f;
        private static readonly Vector2 PoolCentre = new Vector2(40f, -98f);
        private static readonly Vector2 FountainAt = new Vector2(40f, -76f);
        private const float FieldX0 = 14f, FieldX1 = 92f, FieldZ0 = -104f, FieldZ1 = -8f;
        private const float CaveX0 = 16f, CaveX1 = 90f, CaveZ0 = -172f, CaveZ1 = -112f, CaveH = 24f;

        [MenuItem("Monk/Build Hub Map")]
        public static void BuildHubMenu() => BuildHub();

        public static void BuildHub()
        {
            try
            {
                AssetDatabase.Refresh();
                Seed = 11;
                A = ArtKit.Build();
                foreach (var n in new[] { "Overgrown Sub-Level", "Baseplate", "Backrooms", "Forest and Cave", "Hub" }) { var old = GameObject.Find(n); if (old != null) Object.DestroyImmediate(old); }
                _root = new GameObject("Hub").transform;
                Undo.RegisterCreatedObjectUndo(_root.gameObject, "Build Hub Map");
                _allMonsters.Clear();
                _labs = null; _vents = null; _exc = null; _wardrobe = null; _vhs = null; _menuSpawn = null;

                var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(_root, false);
                sunGo.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
                _sun = sunGo.AddComponent<Light>(); _sun.type = LightType.Directional; _sun.intensity = 1.1f; _sun.color = new Color(1f, 0.96f, 0.88f); _sun.shadows = LightShadows.None;
                RenderSettings.sun = _sun;

                Progress("Spawn nook and field", 0.15f);
                var spawn = BuildSpawnNook(_root);
                BuildField(_root);
                Progress("Shop", 0.4f);
                BuildSafeComplex(_root);
                BuildShopUpstairs(_root);
                BuildTunnel(_root);
                Progress("Fountain, waterfall and cave", 0.65f);
                BuildFountain(_root);
                BuildCliffAndCave(_root);
                BuildGamemodeRoom(_root);

                _outpostSpawn = spawn; _atriumSpawn = spawn; _labsSpawn = spawn; _coolingSpawn = spawn; _excSpawn = spawn;

                // zones are tested in order and the first that contains the head wins: small ones first
                MakeZone(_root, "Shop Atmosphere", new Bounds(new Vector3(-2f, 2f, 0f), new Vector3(69f, 16f, 17f)), new Color(0.22f, 0.2f, 0.18f), 0.006f, new Color(0.5f, 0.45f, 0.4f), 0f, null);
                MakeZone(_root, "Cave Atmosphere", new Bounds(new Vector3((CaveX0 + CaveX1) / 2, 12f, (CaveZ0 + CaveZ1) / 2), new Vector3(CaveX1 - CaveX0 + 4f, 40f, CaveZ1 - CaveZ0 + 10f)),
                    new Color(0.05f, 0.05f, 0.07f), 0.012f, new Color(0.26f, 0.24f, 0.28f), 0f, null);
                MakeZone(_root, "Field Atmosphere", new Bounds(new Vector3(53f, 20f, -48f), new Vector3(90f, 70f, 120f)), new Color(0.72f, 0.82f, 0.9f), 0.0035f, new Color(0.55f, 0.6f, 0.55f), 1.1f, A.SkyDay);

                Progress("Player", 0.85f);
                BuildPlayerAndSystems();
                var head = GameObject.Find("Head");
                if (head != null)
                {
                    var cam = head.GetComponent<Camera>();
                    if (cam != null) { cam.clearFlags = CameraClearFlags.Skybox; cam.backgroundColor = new Color(0.72f, 0.82f, 0.9f); }
                    EnablePostProcessing(head);
                }
                RenderSettings.skybox = A.SkyDay;
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.9f); RenderSettings.fogDensity = 0.0035f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.55f);

                new GameObject("Loading Screen").AddComponent<LoadingScreen>().transform.SetParent(_root, false);
                AddPostVolume(_root);
                AddLightProbes(_root);

                Selection.activeGameObject = _root.gameObject;
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log("Hub map built. Save the scene (Ctrl+S).");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        private static readonly Quaternion HubFaceSouth = Quaternion.LookRotation(Vector3.back);

        /// <summary>A framed mirror on a wall. 'toward' is the direction the glass faces (toward the viewer).</summary>
        private static void WallMirror(Transform parent, Vector3 centre, Vector3 toward, float w, float h, float reach = 16f)
        {
            Quaternion rot = Quaternion.LookRotation(-toward);
            Vector3 side = Vector3.Cross(Vector3.up, toward).normalized;
            var back = Box(parent, "Mirror Back", centre - toward * 0.03f, new Vector3(w + 0.3f, h + 0.3f, 0.06f), A.Steel, 1f, false); back.transform.rotation = rot;
            back.GetComponent<MeshFilter>().sharedMesh = MeshKit.Box(Vector3.zero, new Vector3(w + 0.3f, h + 0.3f, 0.06f), 1f);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Mirror"; quad.transform.SetParent(parent, false);
            quad.transform.SetPositionAndRotation(centre + toward * 0.01f, rot);       // a Quad faces -Z: its glass looks toward 'toward'
            quad.transform.localScale = new Vector3(w, h, 1f);
            var mr = quad.GetComponent<MeshRenderer>(); mr.sharedMaterial = A.Mirror; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = quad.AddComponent<MirrorSurface>(); m.surface = mr; m.mirrorMaterial = A.Mirror; m.activeDistance = reach;
            foreach (float s in new[] { -1f, 1f })
            {
                var v = Box(parent, "Mirror Frame", centre + side * s * (w * 0.5f + 0.08f) + toward * 0.03f, new Vector3(0.16f, h + 0.3f, 0.1f), A.Rust, 1f, false); v.transform.rotation = rot;
                v.GetComponent<MeshFilter>().sharedMesh = MeshKit.Box(Vector3.zero, new Vector3(0.16f, h + 0.3f, 0.1f), 1f);
                var u = Box(parent, "Mirror Frame", centre + Vector3.up * s * (h * 0.5f + 0.08f) + toward * 0.03f, new Vector3(w + 0.3f, 0.16f, 0.1f), A.Rust, 1f, false); u.transform.rotation = rot;
                u.GetComponent<MeshFilter>().sharedMesh = MeshKit.Box(Vector3.zero, new Vector3(w + 0.3f, 0.16f, 0.1f), 1f);
            }
        }

        // ------------------------------------------------------------------------------------------ spawn nook

        private static Transform BuildSpawnNook(Transform root)
        {
            var g = Group(root, "Spawn Nook");
            // grass floor under the nook and the gamemode room beside it
            Box(g, "Nook Grass", new Vector3(45.25f, -0.5f, -2f), new Vector3(25.5f, 1f, 12f), A.Meadow, 4f, true, SurfaceKind.Grass, 0.03f);
            // wooden walls: left (with the way into the tunnel), front (the mirror), right; the back is open onto the field
            var wood = new List<(Vector3, Vector3, Quaternion)>();
            WallWithHoles(wood, false, 32.75f, -8f, 2.5f, 0f, 4f, 0.5f, new List<(float, float, float, float)> { (-4f, -2f, 0f, 2.6f) });
            WallWithHoles(wood, false, 43.25f, -8f, 2.5f, 0f, 4f, 0.5f, new List<(float, float, float, float)>());
            WallWithHoles(wood, true, 2.25f, 32.5f, 43.5f, 0f, 4f, 0.5f, new List<(float, float, float, float)>());
            Merged(g, "Nook Walls", wood, A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Nook Roof", new Vector3(38f, 4.25f, -2.75f), new Vector3(11.5f, 0.5f, 10.75f), A.Planks, 2f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Nook Beam", new Vector3(38f, 3.85f, -7.8f), new Vector3(11.5f, 0.3f, 0.4f), A.Beam, 1f, false);
            WallMirror(g, new Vector3(38f, 1.9f, 2f), Vector3.back, 5.4f, 3.2f, 20f);
            Text(g, "MIRROR", new Vector3(38f, 3.85f, 1.97f), 0.22f, new Color(0.9f, 0.85f, 0.7f), Quaternion.LookRotation(Vector3.forward));
            Sign(g, "SHOP", new Vector3(32.98f, 3.3f, -3f), Vector3.right, 0.16f, false, new Color(1f, 0.85f, 0.5f));
            Spot(g, "Nook Light", new Vector3(38f, 3.4f, -3f), new Color(1f, 0.92f, 0.75f), 1.6f, 14f);
            var spawn = new GameObject("Hub Spawn").transform; spawn.SetParent(g, false);
            spawn.SetPositionAndRotation(HubSpawn, Quaternion.identity);
            return spawn;
        }

        // ------------------------------------------------------------------------------------------ stone tunnel

        private static void BuildTunnel(Transform root)
        {
            var g = Group(root, "Stone Tunnel");
            // inner space z -4..-2 (the shop's doorway), x 10..32.5, 2.8 m high; stone all round
            Box(g, "Tunnel Floor", new Vector3(21.25f, -0.5f, -3f), new Vector3(22.5f, 1f, 4f), A.Rock, 3f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Tunnel Ceiling", new Vector3(21.25f, 3.3f, -3f), new Vector3(22.5f, 1f, 4f), A.Rock, 3f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Tunnel Wall", new Vector3(21.25f, 1.4f, -4.5f), new Vector3(22.5f, 2.8f, 1f), A.Rock, 3f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Tunnel Wall", new Vector3(21.25f, 1.4f, -1.5f), new Vector3(22.5f, 2.8f, 1f), A.Rock, 3f, true, SurfaceKind.Concrete, 0.04f);
            for (int i = 0; i < 4; i++)
            {
                float x = 14f + i * 5.5f;
                Box(g, "Lantern", new Vector3(x, 2.5f, -3f), new Vector3(0.25f, 0.25f, 0.25f), A.TungstenBulb, 1f, false);
                Spot(g, "Lantern Light", new Vector3(x, 2.3f, -3f), new Color(1f, 0.7f, 0.38f), 1.2f, 8f);
            }
            Text(g, "TO THE SHOP", new Vector3(31.8f, 2.35f, -3.97f), 0.12f, new Color(1f, 0.85f, 0.5f), HubFaceSouth);
            Text(g, "BACK TO THE FIELD", new Vector3(10.6f, 2.35f, -2.03f), 0.1f, new Color(1f, 0.85f, 0.5f), Quaternion.LookRotation(Vector3.forward));
        }

        // ------------------------------------------------------------------------------------------ the shop's second floor

        /// <summary>The safe complex is the shop's ground floor (equip station, computer, collectibles room). This adds a floor above the main hall: a fashion floor and a mirror room.</summary>
        private static void BuildShopUpstairs(Transform root)
        {
            var sc = root.Find("Safe Complex");
            var g = Group(root, "Shop Upstairs");
            if (sc != null)
            {
                var old = sc.Find("Breakroom Ceiling");
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            const float floorY = 3.7f, upH = 3.7f;
            // the floor, with the stairwell cut in the north-west corner (x -8..-3.2, z 5.4..7)
            Box(g, "Upper Floor", new Vector3(0f, floorY - 0.25f, -0.8f), new Vector3(19f, 0.5f, 12.4f), A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);          // z -7..5.4
            Box(g, "Upper Floor", new Vector3(2.9f, floorY - 0.25f, 6.2f), new Vector3(12.2f, 0.5f, 1.6f), A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);          // x -3.2..9
            Box(g, "Upper Floor", new Vector3(-8.5f, floorY - 0.25f, 6.2f), new Vector3(1f, 0.5f, 1.6f), A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);
            // the underside of the floor reads as the old ceiling
            Box(g, "Lower Ceiling", new Vector3(0f, floorY - 0.55f, -0.8f), new Vector3(19f, 0.1f, 12.4f), A.Ceiling, 4f, false);
            // stairs along the north wall, 12 steps rising toward +X
            for (int i = 0; i < 12; i++)
            {
                float h = (i + 1) * floorY / 13f;
                Box(g, "Step", new Vector3(-8f + 0.4f * i + 0.2f, h * 0.5f, 6.2f), new Vector3(0.4f, h, 1.6f), A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
            }
            Box(g, "Stair Rail", new Vector3(-5.6f, 1.2f, 5.35f), new Vector3(5f, 0.08f, 0.08f), A.Steel, 1f, false);
            Text(g, "UPSTAIRS: FASHION FLOOR AND MIRROR ROOM", new Vector3(-5.6f, 2.6f, 6.95f), 0.08f, Warm, Quaternion.LookRotation(Vector3.forward));
            // outer walls and roof of the upper floor
            float y = floorY + upH * 0.5f;
            Box(g, "Upper Wall", new Vector3(0f, y, 7.25f), new Vector3(20f, upH, 0.5f), A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Upper Wall", new Vector3(0f, y, -7.5f), new Vector3(20f, upH, 1f), A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Upper Wall", new Vector3(9.5f, y, -0.25f), new Vector3(1f, upH, 15.5f), A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Upper Wall", new Vector3(-9.5f, y, -0.25f), new Vector3(1f, upH, 15.5f), A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Shop Roof", new Vector3(0f, floorY + upH + 0.25f, -0.25f), new Vector3(20f, 0.5f, 15.5f), A.Planks, 2f, true, SurfaceKind.Wood, 0.03f);

            // the partition: west half is the fashion floor, east half the mirror room (a doorway at z -1.5..1.5)
            var part = new List<(Vector3, Vector3, Quaternion)>();
            WallWithHoles(part, false, 2f, -7f, 7f, floorY, floorY + upH, 0.4f, new List<(float, float, float, float)> { (-1.5f, 1.5f, floorY, floorY + 2.7f) });
            Merged(g, "Mirror Room Wall", part, A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);
            Text(g, "MIRROR ROOM", new Vector3(1.78f, floorY + 3.2f, 0f), 0.2f, new Color(0.8f, 0.9f, 1f), Quaternion.LookRotation(Vector3.right));
            Text(g, "FASHION FLOOR", new Vector3(2.22f, floorY + 3.2f, 0f), 0.2f, Warm, Quaternion.LookRotation(Vector3.left));

            // mirror room: mirrors on the north, south and east walls, bright cool light
            WallMirror(g, new Vector3(5.5f, floorY + 1.7f, 6.97f), Vector3.back, 5.2f, 2.9f, 12f);
            WallMirror(g, new Vector3(5.5f, floorY + 1.7f, -6.95f), Vector3.forward, 5.2f, 2.9f, 12f);
            WallMirror(g, new Vector3(8.97f, floorY + 1.7f, 0f), Vector3.left, 6.5f, 2.9f, 12f);
            Spot(g, "Mirror Room Light", new Vector3(5.5f, floorY + 3.2f, 0f), new Color(0.85f, 0.92f, 1f), 1.6f, 12f);
            Box(g, "Mirror Room Strip", new Vector3(5.5f, floorY + 3.58f, 0f), new Vector3(0.25f, 0.05f, 8f), A.Fluoro, 1f, false);

            // fashion floor: display plinths with the found cosmetics, benches, soft lights
            Spot(g, "Fashion Light", new Vector3(-4f, floorY + 3.1f, -1f), Warm, 1.5f, 11f);
            Box(g, "Fashion Strip", new Vector3(-4f, floorY + 3.58f, -1f), new Vector3(0.25f, 0.05f, 9f), A.TungstenBulb, 1f, false);
            string[] ids = { "conehat", "googly", "brickphone", "fingercones" };
            for (int i = 0; i < ids.Length; i++)
            {
                Vector3 p = new Vector3(-7.2f + i * 1.5f, floorY, -5.6f);
                Box(g, "Plinth", p + Vector3.up * 0.5f, new Vector3(0.8f, 1f, 0.8f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
                var def = Cosmetics.Find(ids[i]);
                var show = new GameObject("Display " + ids[i]); show.transform.SetParent(g, false); show.transform.position = p + Vector3.up * 1.45f; show.transform.localScale = Vector3.one * 1.6f;
                if (def != null) { var vis = new GameObject("Visual"); vis.transform.SetParent(show.transform, false); def.build(vis.transform); }
            }
            Box(g, "Bench", new Vector3(-4.5f, floorY + 0.25f, 1.5f), new Vector3(3f, 0.5f, 0.8f), A.Plaid, 1f, true, SurfaceKind.Carpet, 0.01f);
            Box(g, "Bench", new Vector3(-4.5f, floorY + 0.25f, -1.5f), new Vector3(3f, 0.5f, 0.8f), A.Plaid, 1f, true, SurfaceKind.Carpet, 0.01f);
            Text(g, "NEW ARRIVALS: PICK THEM UP DOWNSTAIRS", new Vector3(-4.5f, floorY + 2.6f, -6.95f), 0.08f, Warm, HubFaceSouth);
            Text(g, "BIG SHOP", new Vector3(-8.97f, floorY + 2.6f, 0f), 0.2f, Warm, Quaternion.LookRotation(Vector3.left));
        }

        // ------------------------------------------------------------------------------------------ the grass field

        private static float FieldHeight(float x, float z)
        {
            float h = 0f;
            float r = new Vector2(x - PitCentre.x, z - PitCentre.y).magnitude;
            h -= PitDepth * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PitRadius - 3.5f, PitRadius, r)));
            float p = new Vector2(x - PoolCentre.x, z - PoolCentre.y).magnitude;
            h -= 1.0f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 7f, p)));
            return h;
        }

        private static void BuildField(Transform root)
        {
            var g = Group(root, "Grass Field");
            const float cell = 1f;
            int nx = Mathf.RoundToInt((FieldX1 - FieldX0) / cell), nz = Mathf.RoundToInt((FieldZ1 - FieldZ0) / cell);
            var verts = new Vector3[(nx + 1) * (nz + 1)]; var uvs = new Vector2[verts.Length]; var tris = new int[nx * nz * 6];
            for (int iz = 0; iz <= nz; iz++)
                for (int ix = 0; ix <= nx; ix++)
                {
                    float x = FieldX0 + ix * cell, z = FieldZ0 + iz * cell;
                    int i = iz * (nx + 1) + ix;
                    verts[i] = new Vector3(x, FieldHeight(x, z), z); uvs[i] = new Vector2(x, z) / 5f;
                }
            int t = 0;
            for (int iz = 0; iz < nz; iz++)
                for (int ix = 0; ix < nx; ix++)
                {
                    int a = iz * (nx + 1) + ix, b = a + 1, c = a + nx + 1, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b; tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            var mesh = new Mesh { name = "Field", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = tris; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Field Ground"); go.transform.SetParent(g, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = A.Meadow; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            go.AddComponent<MeshCollider>().sharedMesh = mesh; Surface(go, SurfaceKind.Grass, 0.03f);

            // the edge of the field: rock walls
            Box(g, "Edge W", new Vector3(FieldX0 - 1.5f, 7f, (FieldZ0 + FieldZ1) / 2), new Vector3(3f, 16f, FieldZ1 - FieldZ0 + 4f), A.Rock, 6f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Edge E", new Vector3(FieldX1 + 1.5f, 7f, (FieldZ0 + FieldZ1) / 2), new Vector3(3f, 16f, FieldZ1 - FieldZ0 + 4f), A.Rock, 6f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Edge S West", new Vector3((FieldX0 + 32.5f) / 2, 7f, FieldZ1 + 1.5f), new Vector3(32.5f - FieldX0 + 3f, 16f, 3f), A.Rock, 6f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Edge S East", new Vector3((58f + FieldX1) / 2, 7f, FieldZ1 + 1.5f), new Vector3(FieldX1 - 58f + 3f, 16f, 3f), A.Rock, 6f, true, SurfaceKind.Concrete, 0.04f);

            BuildClimbTree(g, new Vector3(PitCentre.x, -PitDepth, PitCentre.y));
            // trees round the edge and a few scattered, for show
            var rng = new System.Random(5);
            for (int i = 0; i < 34; i++)
            {
                float x, z;
                if (i < 24) { bool west = i % 2 == 0; x = west ? FieldX0 + 2f + (float)rng.NextDouble() * 4f : FieldX1 - 2f - (float)rng.NextDouble() * 4f; z = FieldZ1 - 8f - (float)rng.NextDouble() * 85f; }
                else { x = 20f + (float)rng.NextDouble() * 66f; z = -12f - (float)rng.NextDouble() * 12f; }
                if (Vector2.Distance(new Vector2(x, z), PitCentre) < PitRadius + 2f || Vector2.Distance(new Vector2(x, z), FountainAt) < 9f) continue;
                if (x > 28f && x < 48f && z > -26f) continue;
                BuildDecorTree(g, new Vector3(x, FieldHeight(x, z), z), 5f + (float)rng.NextDouble() * 3f);
            }
        }

        private static void BuildDecorTree(Transform parent, Vector3 at, float h)
        {
            Shape(parent, "Trunk", Shapes.Cylinder(7), A.Bark, at + Vector3.up * h * 0.5f, new Vector3(0.7f, h, 0.7f), null, true, SurfaceKind.Wood, 0.03f);
            Shape(parent, "Crown", Shapes.Cone(7), A.Pine, at + Vector3.up * (h + 1.6f), new Vector3(4.2f, h * 0.9f, 4.2f));
        }

        /// <summary>A big tree in the middle of the pit. A trunk with branches spiralling up it, each one solid so you can grab and push off it.</summary>
        private static void BuildClimbTree(Transform parent, Vector3 root)
        {
            var g = Group(parent, "Climbing Tree");
            const float height = 13f;
            Shape(g, "Trunk", Shapes.Cylinder(10), A.Bark, root + Vector3.up * (height * 0.5f - 0.2f), new Vector3(1.6f, height + 0.4f, 1.6f), null, true, SurfaceKind.Wood, 0.03f);
            for (int i = 0; i < 4; i++)         // roots
                RBox(g, "Root", root + Quaternion.Euler(0f, i * 90f + 30f, 0f) * new Vector3(1.4f, 0.25f, 0f), new Vector3(2.6f, 0.5f, 0.6f), Quaternion.Euler(0f, i * 90f + 30f, 0f) * Quaternion.Euler(0f, 0f, -12f), A.Bark, 1f, true, SurfaceKind.Wood, 0.03f);
            int n = 16;
            for (int i = 0; i < n; i++)
            {
                float y = 1.6f + i * 0.62f + (i % 2) * 0.15f;
                float ang = i * 137.5f;
                var dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                float len = 3.2f - i * 0.06f;
                var rot = Quaternion.LookRotation(dir) * Quaternion.Euler(-22f, 0f, 0f);
                RBox(g, "Branch", root + new Vector3(0f, y, 0f) + dir * (0.8f + len * 0.45f), new Vector3(0.4f, 0.4f, len), rot, A.Bark, 1f, true, SurfaceKind.Wood, 0.03f);
            }
            for (int i = 0; i < 6; i++)          // the crown's big limbs
            {
                var dir = Quaternion.Euler(0f, i * 60f + 15f, 0f) * Vector3.forward;
                RBox(g, "Limb", root + new Vector3(0f, height - 1.5f, 0f) + dir * 2.4f, new Vector3(0.6f, 0.6f, 5f), Quaternion.LookRotation(dir) * Quaternion.Euler(-28f, 0f, 0f), A.Bark, 1f, true, SurfaceKind.Wood, 0.03f);
            }
            foreach (var p in new[] { new Vector3(0f, height + 1.5f, 0f), new Vector3(3.5f, height, 1f), new Vector3(-3f, height - 0.5f, 2f), new Vector3(1f, height - 0.3f, -3.5f), new Vector3(-2.5f, height + 0.4f, -2f) })
                Shape(g, "Leaves", Shapes.Sphere(), A.Leaves, root + p, Vector3.one * (p.y > height + 1f ? 7f : 5f));
            Text(g, "CLIMB ME", root + new Vector3(0f, 2.2f, 0.85f), 0.2f, new Color(0.9f, 1f, 0.7f), HubFaceSouth);
        }

        // ------------------------------------------------------------------------------------------ fountain

        private static void BuildFountain(Transform root)
        {
            var g = Group(root, "Fountain");
            var c = new Vector3(FountainAt.x, 0f, FountainAt.y);
            const float R = 5.4f;
            Shape(g, "Basin Floor", Shapes.Cylinder(24), A.Rock, c + Vector3.up * 0.1f, new Vector3(R * 2f, 0.2f, R * 2f), null, true, SurfaceKind.Concrete, 0.04f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f, rad = a * Mathf.Deg2Rad;
                RBox(g, "Basin Wall", c + new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * R + Vector3.up * 0.5f, new Vector3(2.25f, 1f, 0.7f), Quaternion.Euler(0f, a, 0f), A.Rock, 2f, true, SurfaceKind.Concrete, 0.04f);
            }
            Shape(g, "Basin Water", Shapes.Cylinder(24), A.Water, c + Vector3.up * 0.66f, new Vector3(R * 2f - 0.8f, 0.04f, R * 2f - 0.8f));
            Shape(g, "Pillar", Shapes.Cylinder(12), A.Rock, c + Vector3.up * 1.4f, new Vector3(1.4f, 2.4f, 1.4f), null, true, SurfaceKind.Concrete, 0.04f);
            Shape(g, "Upper Bowl", Shapes.Cylinder(16), A.Rock, c + Vector3.up * 2.75f, new Vector3(3.4f, 0.4f, 3.4f), null, true, SurfaceKind.Concrete, 0.04f);
            Shape(g, "Upper Water", Shapes.Cylinder(16), A.Water, c + Vector3.up * 3.0f, new Vector3(3.0f, 0.04f, 3.0f));
            Shape(g, "Spire", Shapes.Cone(8), A.Rock, c + Vector3.up * 4.2f, new Vector3(0.9f, 2.0f, 0.9f));
            for (int i = 0; i < 8; i++)
            {
                float rad = i * 45f * Mathf.Deg2Rad;
                Shape(g, "Jet", Shapes.Cylinder(6), A.Water, c + new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * 1.2f + Vector3.up * 2.0f, new Vector3(0.12f, 1.8f, 0.12f), new Vector3(Mathf.Cos(rad) * 18f, 0f, -Mathf.Sin(rad) * 18f));
            }
            Spot(g, "Fountain Light", c + Vector3.up * 5f, new Color(0.6f, 0.9f, 1f), 1.3f, 14f);
            Text(g, "FOUNTAIN", c + new Vector3(0f, 1.6f, R + 0.45f), 0.3f, new Color(0.7f, 0.9f, 1f), HubFaceSouth);
        }

        // ------------------------------------------------------------------------------------------ cliff, waterfall and the ore cave

        private static void BuildCliffAndCave(Transform root)
        {
            var g = Group(root, "Waterfall Cliff and Cave");
            float cx = (FieldX0 + FieldX1) / 2f;
            // the cliff face with the cave mouth (x 36..44, 10 m high) behind the waterfall
            var cliff = new List<(Vector3, Vector3, Quaternion)>();
            WallWithHoles(cliff, true, -108f, FieldX0 - 3f, FieldX1 + 3f, -1f, 32f, 8f, new List<(float, float, float, float)> { (36f, 44f, -1f, 10f) });
            Merged(g, "Cliff", cliff, A.Rock, 6f, true, SurfaceKind.Concrete, 0.04f);
            // ledges and a river on the top, where the water comes from
            Box(g, "River", new Vector3(40f, 31.6f, -108f), new Vector3(8f, 0.3f, 8.2f), A.Water, 4f, false);
            Box(g, "Waterfall", new Vector3(40f, 15.5f, -103.7f), new Vector3(8f, 32f, 0.3f), A.Water, 4f, false);
            foreach (float x in new[] { 37.2f, 39.1f, 40.8f, 42.7f })
                Box(g, "Waterfall Streak", new Vector3(x, 15.5f, -103.5f), new Vector3(0.35f, 32f, 0.08f), Tint(A.Water, new Color(0.85f, 0.95f, 1f, 0.55f)), 4f, false);
            Shape(g, "Pool Water", Shapes.Cylinder(24), A.Water, new Vector3(PoolCentre.x, -0.3f, PoolCentre.y), new Vector3(12f, 0.04f, 12f));
            Spot(g, "Waterfall Light", new Vector3(40f, 4f, -100f), new Color(0.6f, 0.9f, 1f), 1.4f, 16f);
            Text(g, "THE ORE CAVE", new Vector3(34.5f, 6.5f, -103.9f), 0.5f, new Color(1f, 0.9f, 0.6f), HubFaceSouth);
            Text(g, "GO THROUGH THE WATERFALL", new Vector3(45.5f, 4f, -103.9f), 0.2f, new Color(0.8f, 0.95f, 1f), HubFaceSouth);

            // the cave: a huge hall
            float w = CaveX1 - CaveX0, d = CaveZ1 - CaveZ0;
            Box(g, "Cave Floor", new Vector3(cx, -0.5f, -140f), new Vector3(FieldX1 - FieldX0 + 6f, 1f, 72f), A.Rock, 6f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Cave Wall W", new Vector3(CaveX0 - 2f, 14f, (CaveZ0 + CaveZ1) / 2f - 4f), new Vector3(4f, 30f, d + 12f), A.Rock, 6f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Cave Wall E", new Vector3(CaveX1 + 2f, 14f, (CaveZ0 + CaveZ1) / 2f - 4f), new Vector3(4f, 30f, d + 12f), A.Rock, 6f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Cave Wall Back", new Vector3(cx, 14f, CaveZ0 - 2f), new Vector3(w + 8f, 30f, 4f), A.Rock, 6f, true, SurfaceKind.Concrete, 0.04f);
            Box(g, "Cave Roof", new Vector3(cx, CaveH + 3f, (CaveZ0 + CaveZ1) / 2f - 4f), new Vector3(w + 8f, 6f, d + 12f), A.Rock, 6f, true, SurfaceKind.Concrete, 0.04f);

            var rng = new System.Random(21);
            // terraces up the side walls to climb on
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? CaveX0 : CaveX1, dir = s == 0 ? 1f : -1f;
                for (int step = 0; step < 4; step++)
                    Box(g, "Terrace", new Vector3(sx + dir * (4f - step * 0.9f), 1.8f * (step + 1) * 0.5f + step * 0.0f, CaveZ0 + 20f + s * 14f), new Vector3(8f - step * 1.8f, 1.8f * (step + 1), 18f), A.Rock, 4f, true, SurfaceKind.Concrete, 0.04f);
            }
            // columns, stalagmites and stalactites
            for (int i = 0; i < 16; i++)
            {
                float x = CaveX0 + 6f + (float)rng.NextDouble() * (w - 12f), z = CaveZ0 + 6f + (float)rng.NextDouble() * (d - 14f);
                if (Mathf.Abs(x - 40f) < 7f && z > CaveZ1 - 14f) continue;
                float h = 4f + (float)rng.NextDouble() * 10f, r = 1.4f + (float)rng.NextDouble() * 1.6f;
                Shape(g, "Stalagmite", Shapes.Cone(7), A.Rock, new Vector3(x, h * 0.5f, z), new Vector3(r * 2f, h, r * 2f), null, true, SurfaceKind.Concrete, 0.04f);
                float x2 = CaveX0 + 4f + (float)rng.NextDouble() * (w - 8f), z2 = CaveZ0 + 4f + (float)rng.NextDouble() * (d - 8f);
                Shape(g, "Stalactite", Shapes.Cone(7), A.Rock, new Vector3(x2, CaveH - 2.5f, z2), new Vector3(1.8f, 5f, 1.8f), new Vector3(180f, 0f, 0f), true, SurfaceKind.Concrete, 0.04f);
            }
            for (int i = 0; i < 4; i++)
                Shape(g, "Column", Shapes.Cylinder(8), A.Rock, new Vector3(CaveX0 + 14f + i * 19f, CaveH * 0.5f, CaveZ0 + 36f), new Vector3(3.6f, CaveH, 3.6f), null, true, SurfaceKind.Concrete, 0.04f);

            // ores: eight kinds along the back wall, more on the side walls and the terraces
            var ores = new List<(string name, Material mat, Color glow, bool lit)>
            {
                ("IRON", Tint(A.Rust, new Color(0.75f, 0.5f, 0.38f)), new Color(0.9f, 0.6f, 0.4f), false),
                ("COPPER", Tint(A.Metal, new Color(0.95f, 0.5f, 0.28f)), new Color(1f, 0.55f, 0.3f), false),
                ("GOLD", A.Gold, new Color(1f, 0.85f, 0.3f), true),
                ("EMERALD", Mats.Emissive(new Color(0.1f, 0.9f, 0.35f), 1.6f), new Color(0.2f, 1f, 0.45f), true),
                ("RUBY", Mats.Emissive(new Color(1f, 0.1f, 0.15f), 1.6f), new Color(1f, 0.2f, 0.25f), true),
                ("SAPPHIRE", A.CrystalCyan, new Color(0.3f, 0.7f, 1f), true),
                ("AMETHYST", A.CrystalMagenta, new Color(0.85f, 0.35f, 1f), true),
                ("DIAMOND", A.Diamond, new Color(0.8f, 0.95f, 1f), true),
            };
            for (int i = 0; i < ores.Count; i++)
            {
                float x = CaveX0 + 7f + i * ((w - 14f) / (ores.Count - 1));
                Ore(g, ores[i], new Vector3(x, 5.5f, CaveZ0), Vector3.forward, rng, 1.4f, true);
                Ore(g, ores[i], new Vector3(x, 1.2f, CaveZ0), Vector3.forward, rng, 0.9f, false);
            }
            for (int i = 0; i < ores.Count; i++)
            {
                float z = CaveZ0 + 8f + i * 6.4f;
                Ore(g, ores[(i + 3) % ores.Count], new Vector3(CaveX0 + 0.2f, 2f + (i % 3) * 3f, z), Vector3.right, rng, 1.1f, false);
                Ore(g, ores[(i + 5) % ores.Count], new Vector3(CaveX1 - 0.2f, 2f + (i % 3) * 3f, z + 2f), Vector3.left, rng, 1.1f, false);
            }
            // the cave's lights
            Color[] tints = { new Color(0.5f, 0.7f, 1f), new Color(1f, 0.7f, 0.4f), new Color(0.8f, 0.5f, 1f) };
            for (int i = 0; i < 12; i++)
            {
                float x = CaveX0 + 10f + (i % 4) * 19f, z = CaveZ1 - 8f - (i / 4) * 21f;
                Spot(g, "Cave Light", new Vector3(x, 7f, z), tints[i % 3], 1.5f, 24f);
            }
            Spot(g, "Mouth Light", new Vector3(40f, 6f, -114f), new Color(0.7f, 0.9f, 1f), 1.6f, 22f);
        }

        /// <summary>A cluster of ore crystals growing from a wall (or the floor), with a small label.</summary>
        private static void Ore(Transform parent, (string name, Material mat, Color glow, bool lit) ore, Vector3 at, Vector3 facing, System.Random rng, float scale, bool label)
        {
            var g = Group(parent, "Ore " + ore.name);
            Shape(g, "Ore Boulder", Shapes.Sphere(), A.Rock, at + facing * 0.2f, new Vector3(2.2f, 1.6f, 2.2f) * scale, null, true, SurfaceKind.Concrete, 0.04f);
            Vector3 side = Vector3.Cross(Vector3.up, facing).normalized;
            for (int i = 0; i < 6; i++)
            {
                Vector3 jitter = side * ((float)rng.NextDouble() - 0.5f) * 1.8f * scale + Vector3.up * ((float)rng.NextDouble() - 0.4f) * 1.2f * scale;
                Vector3 dir = (facing + side * ((float)rng.NextDouble() - 0.5f) * 0.9f + Vector3.up * ((float)rng.NextDouble() - 0.3f) * 0.9f).normalized;
                float len = (0.9f + (float)rng.NextDouble() * 1.0f) * scale, wd = (0.3f + (float)rng.NextDouble() * 0.2f) * scale;
                RBox(g, "Crystal", at + facing * 0.8f * scale + jitter + dir * len * 0.4f, new Vector3(wd, wd, len), Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0f, 0f, (float)rng.NextDouble() * 90f), ore.mat, 1f, true, SurfaceKind.Concrete, 0.04f);
            }
            if (ore.lit) Spot(g, "Ore Glow", at + facing * 1.6f, ore.glow, 0.8f, 7f);
            if (label) Text(g, ore.name, at + Vector3.up * 2.2f * scale + facing * 0.9f, 0.3f, ore.glow, Quaternion.LookRotation(-facing));
        }

        // ------------------------------------------------------------------------------------------ gamemode room (blocked)

        private static void BuildGamemodeRoom(Transform root)
        {
            var g = Group(root, "Gamemode Room");
            // a solid building on the right of the spawn; its door, on the field side, is boarded up
            Box(g, "Gamemode Building", new Vector3(50.75f, 3.5f, -2f), new Vector3(14.5f, 7f, 12f), A.WoodPanel, 2f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Gamemode Roof", new Vector3(50.75f, 7.25f, -2f), new Vector3(15.5f, 0.5f, 13f), A.RoofBrown, 3f, true, SurfaceKind.Wood, 0.03f);
            float fz = -8.05f;
            Box(g, "Gamemode Door", new Vector3(50.75f, 1.6f, fz - 0.05f), new Vector3(3.4f, 3.2f, 0.2f), A.DoorWood, 1f, true, SurfaceKind.Wood, 0.03f);
            Box(g, "Door Frame", new Vector3(50.75f, 3.3f, fz - 0.08f), new Vector3(4f, 0.3f, 0.3f), A.Beam, 1f, false);
            foreach (float x in new[] { 48.9f, 52.6f }) Box(g, "Door Frame", new Vector3(x, 1.65f, fz - 0.08f), new Vector3(0.3f, 3.3f, 0.3f), A.Beam, 1f, false);
            foreach (var (y, roll) in new[] { (0.7f, 14f), (1.6f, -10f), (2.5f, 8f) })
                RBox(g, "Board", new Vector3(50.75f, y, fz - 0.28f), new Vector3(4.2f, 0.4f, 0.1f), Quaternion.Euler(0f, 0f, roll), A.Planks, 1f, true, SurfaceKind.Wood, 0.03f);
            foreach (var roll in new[] { 52f, -52f })
                RBox(g, "Hazard Tape", new Vector3(50.75f, 1.6f, fz - 0.4f), new Vector3(5.2f, 0.28f, 0.06f), Quaternion.Euler(0f, 0f, roll), A.Hazard, 1f, false);
            Sign(g, "WIP", new Vector3(50.75f, 4.9f, fz - 0.1f), Vector3.back, 0.7f, true, new Color(1f, 0.8f, 0.2f));
            Sign(g, "GAMEMODES", new Vector3(50.75f, 6.2f, fz - 0.1f), Vector3.back, 0.32f, false, new Color(0.9f, 0.95f, 1f));
            Text(g, "COMING SOON", new Vector3(50.75f, 3.8f, fz - 0.35f), 0.16f, new Color(1f, 0.9f, 0.5f), Quaternion.LookRotation(Vector3.forward));
            Spot(g, "WIP Light", new Vector3(50.75f, 3.5f, fz - 2f), new Color(1f, 0.85f, 0.4f), 1.3f, 9f);
        }
    }
}
