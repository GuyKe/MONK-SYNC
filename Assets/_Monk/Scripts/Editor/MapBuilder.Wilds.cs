using System;
using System.Collections.Generic;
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
    /// The current map: a forest and a cave (two imported models, Assets/_Monk/Art/Maps/Forest and Cave), joined by an elevator, with the break room
    /// (computer, equip screen, collectibles room) on the far side of another elevator. There is no main menu: the game starts in the forest behind a loading screen.
    /// </summary>
    public static partial class MapBuilder
    {
        private const string WildDir = "Assets/_Monk/Art/Maps";
        private static readonly Vector3 ForestCentre = new Vector3(0f, 0f, 150f);
        private static readonly Vector3 CaveCentre = new Vector3(0f, 0f, 330f);
        private const float CaveSpan = 100f;       // the cave's longest side, metres (its file has no sensible real-world scale)

        [MenuItem("Monk/Build Forest and Cave")]
        public static void BuildForestCaveMenu() => BuildForestCave();

        public static void BuildForestCave()
        {
            bool backfaces = Physics.queriesHitBackfaces;
            try
            {
                AssetDatabase.Refresh();
                Seed = 7;
                A = ArtKit.Build();
                foreach (var n in new[] { "Overgrown Sub-Level", "Baseplate", "Backrooms", "Forest and Cave" }) { var old = GameObject.Find(n); if (old != null) Object.DestroyImmediate(old); }
                _root = new GameObject("Forest and Cave").transform;
                Undo.RegisterCreatedObjectUndo(_root.gameObject, "Build Forest and Cave");
                _allMonsters.Clear();
                _labs = null; _vents = null; _exc = null; _wardrobe = null; _vhs = null; _menuSpawn = null;

                var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(_root, false);
                sunGo.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
                _sun = sunGo.AddComponent<Light>(); _sun.type = LightType.Directional; _sun.intensity = 1.1f; _sun.color = new Color(1f, 0.96f, 0.88f); _sun.shadows = LightShadows.None;
                RenderSettings.sun = _sun;

                Progress("Forest", 0.3f);
                var forestSpawn = BuildForest(_root, out Transform tunnelOut, out TunnelPortal tunnelIn, out Bounds forestBounds);

                Progress("Cave", 0.55f);
                BuildCave(_root, tunnelIn, tunnelOut, forestSpawn, out Bounds caveBounds);

                // no main menu, no break room: the game starts on top of the forest
                _outpostSpawn = forestSpawn; _atriumSpawn = forestSpawn; _labsSpawn = forestSpawn; _coolingSpawn = forestSpawn; _excSpawn = forestSpawn;

                MakeZone(_root, "Forest Atmosphere", forestBounds, new Color(0.72f, 0.82f, 0.9f), 0.0035f, new Color(0.55f, 0.6f, 0.55f), 1.1f, A.SkyDay);
                MakeZone(_root, "Cave Atmosphere", caveBounds, new Color(0.05f, 0.05f, 0.06f), 0.022f, new Color(0.22f, 0.2f, 0.2f), 0f, null);

                Progress("Player", 0.8f);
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
                Debug.Log("Forest and cave built. Save the scene (Ctrl+S).");
            }
            finally { Physics.queriesHitBackfaces = backfaces; EditorUtility.ClearProgressBar(); }
        }

        private static void MakeZone(Transform parent, string name, Bounds b, Color fog, float density, Color ambient, float sun, Material sky)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var z = go.AddComponent<ZoneAtmosphere>();
            z.zone = Zone.Outpost; z.bounds = b; z.fog = fog; z.fogDensity = density; z.ambient = ambient; z.sun = sun; z.sky = sky != null; z.skybox = sky; z.loop = null; z.loopVolume = 0f;
        }

        private static Bounds BoundsOf(GameObject go)
        {
            Bounds b = default; bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static GameObject InstantiateModel(Transform parent, string path, string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("Model not found: " + path); return null; }
            var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject ?? Object.Instantiate(prefab, parent);
            inst.name = name;
            return inst;
        }

        /// <summary>Gives every mesh in the model a collider and a surface type, and switches off its shadows.</summary>
        private static void MakeSolid(GameObject model, SurfaceKind kind, float slip)
        {
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var go = mf.gameObject;
                var mc = go.GetComponent<MeshCollider>() ?? go.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                Surface(go, kind, slip);
                var r = go.GetComponent<Renderer>();
                if (r != null) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            }
        }

        // ------------------------------------------------------------------------------------------ the forest

        private static Transform BuildForest(Transform root, out Transform tunnelOut, out TunnelPortal tunnelIn, out Bounds zone)
        {
            var g = Group(root, "Forest");
            var grass = ArtKit.WildMat("ForestGrass", WildDir + "/Forest/grass.jpg", Color.white, 0.04f, new Vector2(10f, 10f));
            var rock = ArtKit.WildMat("ForestRock", WildDir + "/Forest/rock.jpg", Color.white, 0.05f, new Vector2(6f, 3f));
            var model = InstantiateModel(g, WildDir + "/Forest/forest.fbx", "Forest Model");
            Vector3 c = ForestCentre;
            if (model != null)
            {
                var b = BoundsOf(model);
                float span = Mathf.Max(b.size.x, b.size.z);
                if (span < 20f || span > 400f) { model.transform.localScale *= 80f / Mathf.Max(0.001f, span); b = BoundsOf(model); }      // an unexpected unit: fit it to 80 m
                // the ground plane is the mesh with the most vertices; its lowest point is put at y = 0
                Renderer ground = null; int most = -1;
                foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && mf.sharedMesh.vertexCount > most) { most = mf.sharedMesh.vertexCount; ground = mf.GetComponent<Renderer>(); }
                float baseY = ground != null ? ground.bounds.min.y : b.min.y;
                model.transform.position += new Vector3(c.x - b.center.x, -baseY, c.z - b.center.z);
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = mats[i] != null && mats[i].name.Contains("002") ? rock : grass;
                    r.sharedMaterials = mats;
                }
                MakeSolid(model, SurfaceKind.Grass, 0.03f);
            }
            else Box(g, "Forest Ground (placeholder)", c + new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f), grass, 6f, true, SurfaceKind.Grass, 0.03f);
            Physics.SyncTransforms();

            float GroundY(float x, float z)
            {
                var hits = Physics.RaycastAll(new Vector3(x, 300f, z), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore);
                float best = float.NegativeInfinity;
                foreach (var h in hits) best = Mathf.Max(best, h.point.y);
                return float.IsNegativeInfinity(best) ? 0f : best;
            }
            float Highest(Vector3 centre, Vector3 into, float depth)
            {
                float y = float.NegativeInfinity;
                for (float d = 0f; d <= depth; d += 1f)
                    for (float s = -2.4f; s <= 2.4f; s += 2.4f)
                    {
                        Vector3 p = centre + into * d + Vector3.Cross(Vector3.up, into) * s;
                        y = Mathf.Max(y, GroundY(p.x, p.z));
                    }
                return y;
            }

            // the top layer: the forest is a grass pit ringed by a high grassy rim. Everything standing on an up-facing surface is collected, and
            // the start is a flat patch on the highest of them (the rim), nearest the middle of the forest.
            Bounds fb = model != null ? BoundsOf(model) : new Bounds(c, new Vector3(60f, 4f, 60f));
            var tops = new List<Vector3>(); float topY = float.NegativeInfinity;
            for (float x = fb.min.x + 1f; x < fb.max.x - 1f; x += 2f)
                for (float z = fb.min.z + 1f; z < fb.max.z - 1f; z += 2f)
                    foreach (var h in Physics.RaycastAll(new Vector3(x, fb.max.y + 5f, z), Vector3.down, fb.size.y + 12f, ~0, QueryTriggerInteraction.Ignore))
                        if (h.normal.y > 0.85f) { tops.Add(h.point); topY = Mathf.Max(topY, h.point.y); }
            float NearGround(Vector3 p)
            {
                return Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out var gh, 10f, ~0, QueryTriggerInteraction.Ignore) ? gh.point.y : float.NaN;
            }
            bool FlatPatch(Vector3 p, float r, float tol)
            {
                foreach (var o in new[] { new Vector2(r, 0f), new Vector2(-r, 0f), new Vector2(0f, r), new Vector2(0f, -r) })
                {
                    float y = NearGround(p + new Vector3(o.x, 0f, o.y));
                    if (float.IsNaN(y) || Mathf.Abs(y - p.y) > tol) return false;
                }
                return !Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.7f, 0.35f, ~0, QueryTriggerInteraction.Ignore);
            }
            var rim = new List<Vector3>();
            foreach (var p in tops) if (p.y > topY - 2.5f && FlatPatch(p, 1f, 0.3f)) rim.Add(p);
            if (rim.Count == 0) foreach (var p in tops) if (p.y > topY - 2.5f) rim.Add(p);
            Vector3 start = new Vector3(c.x, 0f, c.z - 10f);
            if (rim.Count > 0)
            {
                start = rim[0];
                foreach (var p in rim) if ((p - c).sqrMagnitude < (start - c).sqrMagnitude) start = p;
            }
            else Debug.LogWarning("No surface found in the forest model: check that it imported with colliders.");
            var spawn = new GameObject("Forest Spawn").transform; spawn.SetParent(g, false);
            spawn.position = start + Vector3.up * 0.05f;

            // the tunnel: on the top layer too, 12 to 30 m from the start, on the flattest ground there, running outward from the middle of the forest
            float w = 4.4f, h = 3.2f, len = 12f, t = 1.2f;
            Vector3 mouth = start; float bestSpread = float.MaxValue; Vector3 dir = Vector3.forward; float floorY = start.y;
            foreach (var p in rim)
            {
                float dist = (new Vector3(p.x, 0f, p.z) - new Vector3(start.x, 0f, start.z)).magnitude;
                if (dist < 12f || dist > 30f) continue;
                Vector3 d = new Vector3(p.x - c.x, 0f, p.z - c.z); if (d.sqrMagnitude < 1f) continue; d.Normalize();
                float lo = float.MaxValue, hi = float.MinValue; bool ok = true;
                for (float f = 0f; f <= len && ok; f += 2f)
                    for (float sd = -(w * 0.5f + t); sd <= w * 0.5f + t + 0.01f; sd += 2.2f)
                    {
                        float y = NearGround(p + d * f + Vector3.Cross(Vector3.up, d) * sd);
                        if (float.IsNaN(y)) { ok = false; break; }
                        lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                    }
                if (ok && hi - lo < bestSpread) { bestSpread = hi - lo; mouth = p; dir = d; floorY = hi; }
            }
            if (bestSpread == float.MaxValue) { mouth = start + new Vector3(0f, 0f, 14f); dir = Vector3.forward; floorY = mouth.y; Debug.LogWarning("No flat ground found for the tunnel: it is placed near the start and may be buried. Check the forest model."); }
            var rot = Quaternion.LookRotation(dir);
            Vector3 W(float x, float y, float z) => new Vector3(mouth.x, floorY, mouth.z) + rot * new Vector3(x, y, z);
            var tg = Group(g, "Cave Tunnel");
            void Part(string n, Vector3 centre, Vector3 size) => RBox(tg, n, W(centre.x, centre.y, centre.z), size, rot, rock, 2f, true, SurfaceKind.Concrete, 0.04f);
            Part("Tunnel Floor", new Vector3(0f, -0.5f, len * 0.5f), new Vector3(w + 2f * t, 1f, len));
            foreach (float sx in new[] { -1f, 1f })
                Part("Tunnel Wall", new Vector3(sx * (w * 0.5f + t * 0.5f), h * 0.5f + 0.4f, len * 0.5f), new Vector3(t, h + 1.2f, len));
            Part("Tunnel Roof", new Vector3(0f, h + 0.5f, len * 0.5f), new Vector3(w + 2f * t, 1f, len));
            Part("Tunnel Back", new Vector3(0f, h * 0.5f + 0.4f, len + t * 0.5f), new Vector3(w + 2f * t, h + 1.2f, t));
            Part("Mouth Lintel", new Vector3(0f, h + 1.1f, -0.4f), new Vector3(w + 3.2f * t, 1.4f, 1.6f));
            for (float z = 2f; z < len - 1f; z += 4.5f)
            {
                Spot(tg, "Tunnel Lamp", W(0f, h - 0.4f, z), new Color(1f, 0.72f, 0.4f), 1.4f, 7f);
                RBox(tg, "Tunnel Bulb", W(0f, h - 0.25f, z), new Vector3(0.2f, 0.12f, 0.2f), rot, A.TungstenBulb, 1f, false);
            }
            Text(tg, "THE CAVES", W(0f, h + 1.1f, -1.22f), 0.5f, new Color(1f, 0.85f, 0.55f), Quaternion.LookRotation(-dir));
            var end = new GameObject("Tunnel End"); end.transform.SetParent(tg, false);
            end.transform.SetPositionAndRotation(W(0f, 1.4f, len - 1f), rot);
            tunnelIn = end.AddComponent<TunnelPortal>(); tunnelIn.size = new Vector3(w, 2.8f, 2f); tunnelIn.message = "THE CAVES";
            tunnelOut = new GameObject("Tunnel Mouth Exit").transform; tunnelOut.SetParent(tg, false);
            tunnelOut.position = W(0f, 0.05f, -3f);

            zone = fb; zone.Expand(new Vector3(30f, 30f, 30f));
            return spawn;
        }

        // ------------------------------------------------------------------------------------------ the cave

        private static void BuildCave(Transform root, TunnelPortal fromForest, Transform tunnelOut, Transform forestSpawn, out Bounds zone)
        {
            var g = Group(root, "Cave");
            var dirt = ArtKit.WildMat("CaveDirt", WildDir + "/Cave/dirt.jpg", new Color(0.8f, 0.75f, 0.7f), 0.03f, new Vector2(3f, 3f));
            var model = InstantiateModel(g, WildDir + "/Cave/cave.fbx", "Cave Model");
            Vector3 arrival = CaveCentre + new Vector3(0f, 2f, 0f);
            var floors = new List<Vector3>();
            zone = new Bounds(CaveCentre, new Vector3(CaveSpan, 80f, CaveSpan));
            if (model != null)
            {
                var b = BoundsOf(model);
                float span = Mathf.Max(b.size.x, b.size.z);
                model.transform.localScale *= CaveSpan / Mathf.Max(0.001f, span);
                b = BoundsOf(model);
                model.transform.position += new Vector3(CaveCentre.x - b.center.x, 0f, CaveCentre.z - b.center.z);
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = dirt;
                    r.sharedMaterials = mats;
                }
                MakeSolid(model, SurfaceKind.Concrete, 0.04f);
                Physics.SyncTransforms();
                b = BoundsOf(model);

                // find somewhere to stand: a flat patch with head room, preferably under a roof (the inside of the cave)
                bool covered = FindFloors(b, floors);
                if (floors.Count > 0)
                {
                    float low = float.MaxValue;
                    foreach (var f in floors) low = Mathf.Min(low, f.y);
                    var near = new List<Vector3>();
                    foreach (var f in floors) if (f.y < low + 1.2f) near.Add(f);
                    arrival = near[0];
                    foreach (var f in near) if (f.z < arrival.z) arrival = f;          // the side facing the forest
                    // the floor of the cave sits at y = 0 (the map's kill height is below that)
                    model.transform.position += Vector3.down * low;
                    arrival.y -= low;
                    for (int i = 0; i < floors.Count; i++) floors[i] = new Vector3(floors[i].x, floors[i].y - low, floors[i].z);
                    Physics.SyncTransforms();
                    b = BoundsOf(model);
                    if (!covered) Debug.LogWarning("The cave model has no roof over any flat floor: it may be open to the sky.");
                }
                else Debug.LogWarning("No flat floor was found in the cave model: the tunnel drops you at its middle. Check the model's scale and orientation.");
                zone = b; zone.Expand(new Vector3(8f, 8f, 8f));
            }

            // dim lanterns along the floor, so the cave is not pitch black
            Vector3 lastLamp = new Vector3(1e9f, 0f, 1e9f);
            int lamps = 0;
            foreach (var f in floors)
            {
                if ((new Vector3(f.x, 0f, f.z) - new Vector3(lastLamp.x, 0f, lastLamp.z)).magnitude < 14f || lamps >= 18) continue;
                lastLamp = f; lamps++;
                Spot(g, "Cave Lantern", f + Vector3.up * 2.4f, new Color(1f, 0.72f, 0.4f), 1.6f, 15f);
                Box(g, "Lantern", f + Vector3.up * 2.4f, new Vector3(0.18f, 0.28f, 0.18f), A.TungstenBulb, 1f, false);
            }
            Spot(g, "Cave Arrival Light", arrival + Vector3.up * 2.6f, new Color(1f, 0.8f, 0.55f), 1.8f, 12f);

            var stand = new GameObject("Cave Arrival").transform; stand.SetParent(g, false); stand.position = arrival + Vector3.up * 0.05f;
            fromForest.destination = stand;

            // the way back: a slap pad on a pedestal next to where you arrive (the side with room for it)
            Vector3 dir = Vector3.right;
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                if (!Physics.CheckCapsule(arrival + d * 2f + Vector3.up * 0.3f, arrival + d * 2f + Vector3.up * 1.6f, 0.6f, ~0, QueryTriggerInteraction.Ignore)) { dir = d; break; }
            Vector3 ped = arrival + dir * 2f;
            Box(g, "Return Pedestal", ped + Vector3.up * 0.55f, new Vector3(1.2f, 1.1f, 0.9f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            var pad = MakePad(g, "BACK TO THE FOREST", ped + Vector3.up * 0.7f - dir * 0.48f, -dir, new Vector2(1.1f, 0.5f), new Color(0.4f, 0.85f, 0.45f));
            Text(g, "BACK TO THE FOREST", ped + Vector3.up * 1.5f, 0.12f, new Color(0.85f, 0.95f, 1f), Quaternion.LookRotation(-dir));
            var pb = pad.gameObject.AddComponent<PlayButton>(); pb.pad = pad; pb.destination = tunnelOut; pb.message = "THE FOREST";
        }

        /// <summary>Walks a grid over the model, collecting flat patches a player fits on. Returns whether any of them was under a roof.</summary>
        private static bool FindFloors(Bounds b, List<Vector3> floors)
        {
            Physics.queriesHitBackfaces = true;      // the model's faces may point inward or outward: take both
            bool anyCovered = false;
            var uncovered = new List<Vector3>();
            for (float x = b.min.x + 2f; x < b.max.x - 2f; x += 2.5f)
                for (float z = b.min.z + 2f; z < b.max.z - 2f; z += 2.5f)
                {
                    var hits = Physics.RaycastAll(new Vector3(x, b.max.y + 5f, z), Vector3.down, b.size.y + 12f, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var h in hits)
                    {
                        if (Mathf.Abs(h.normal.y) < 0.8f) continue;
                        Vector3 p = h.point;
                        if (Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.7f, 0.35f, ~0, QueryTriggerInteraction.Ignore)) continue;       // no room to stand
                        bool flat = true;
                        foreach (var o in new[] { new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f) })
                        {
                            if (!Physics.Raycast(p + new Vector3(o.x, 0.6f, o.y), Vector3.down, out var d, 1.2f, ~0, QueryTriggerInteraction.Ignore) || d.point.y < p.y - 0.25f || d.point.y > p.y + 0.35f) { flat = false; break; }
                        }
                        if (!flat) continue;
                        bool roof = Physics.Raycast(p + Vector3.up * 2.0f, Vector3.up, 120f, ~0, QueryTriggerInteraction.Ignore);
                        if (roof) { floors.Add(p); anyCovered = true; } else uncovered.Add(p);
                    }
                }
            if (floors.Count == 0) floors.AddRange(uncovered);
            Physics.queriesHitBackfaces = false;
            return anyCovered;
        }
    }
}
