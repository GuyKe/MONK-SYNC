using System.Collections.Generic;
using Monk.Audio;
using Monk.Cosmetics;
using Monk.Gameplay;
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
    /// Menu: Monk > Build Liminal Suburb.
    /// Builds a pastel, empty, eerie suburb: rolling hills, cream houses with beds, food and water, picket fences,
    /// a dirt path spiralling up to a water tower, a day/night cycle and several water towers; you start out in the open on the road in.
    /// </summary>
    public static partial class MapBuilder
    {
        private static BackroomsAssets.Set M;
        private static Transform _root;
        private static int _mix;
        private static readonly Dictionary<string, Transform> Groups = new Dictionary<string, Transform>();

        // ------------------------------------------------------------------ entry

        [MenuItem("Monk/Build Liminal Suburb")]
        public static void BuildDefault() => Build(20261201);

        [MenuItem("Monk/Build Liminal Suburb (new random layout)")]
        public static void BuildRandomLayout() => Build(System.Environment.TickCount & 0x7fffffff);

        public static void Build(int seed)
        {
            try
            {
                Progress("Generating the layout", 0.02f);
                SuburbLayout.Generate(seed);
                _mix = SuburbLayout.Seed * 31;

                Progress("Generating textures and materials", 0.05f);
                M = BackroomsAssets.Build();

                var old = GameObject.Find("Liminal Suburb");
                if (old != null) Object.DestroyImmediate(old);
                var oldMap = GameObject.Find("Backrooms Map");
                if (oldMap != null) Object.DestroyImmediate(oldMap);
                Groups.Clear();

                _root = new GameObject("Liminal Suburb").transform;
                Undo.RegisterCreatedObjectUndo(_root.gameObject, "Build Liminal Suburb");

                Progress("Hills and paths", 0.12f);
                BuildTerrain();
                BuildPaths();

                Progress("Houses", 0.25f);
                var houseRoots = new List<Transform>();
                for (int i = 0; i < SuburbLayout.Houses.Count; i++)
                {
                    Progress($"House {i + 1} of {SuburbLayout.Houses.Count}", 0.25f + 0.4f * i / SuburbLayout.Houses.Count);
                    houseRoots.Add(BuildHouse(i, SuburbLayout.Houses[i]));
                }

                Progress("Fences, tower, lamps", 0.68f);
                BuildFences();
                BuildWaterTowers();
                BuildLamps();

                Progress("Level 0", 0.74f);
                BuildLevel0();
                BuildLobby();
                BuildMenuRoom();
                BuildSpawnPoints();
                BuildGlitches();
                BuildErrorBlock();
                Progress("Level 37: the Poolrooms", 0.72f);
                BuildPoolrooms();

                Progress("Player, sky and systems", 0.88f);
                var loco = BuildPlayerAndGameplay();
                BuildSkyAndDayNight(loco);
                BuildAudio(loco);
                BuildHouseCulling(loco, houseRoots);
                BuildMonsters(loco);
                BuildGameFlow(loco);
                if (_poolCull != null) _poolCull.target = loco.head;
                FinishLevel0(loco);
                FinishMenuRoom(loco);
                MarkStatic();

                Selection.activeGameObject = _root.gameObject;
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log($"Liminal suburb built (seed {SuburbLayout.Seed}): {SuburbLayout.Houses.Count} houses. Save the scene (Ctrl+S).");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void Progress(string what, float t) => EditorUtility.DisplayProgressBar("Building the suburb", what, t);

        // ---------------------------------------------------------------- helpers

        private static float Rand(int x, int z, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093 ^ z * 19349663 ^ (salt + _mix) * 83492791);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        private static void SurfaceFor(string name, out SurfaceKind kind, out float slip, out bool has)
        {
            has = true;
            switch (name)
            {
                case "Terrain": kind = SurfaceKind.Grass; slip = 0.05f; break;
                case "Wood": kind = SurfaceKind.Wood; slip = 0.03f; break;
                case "Masonry": kind = SurfaceKind.Concrete; slip = 0.05f; break;
                case "Metal": kind = SurfaceKind.Metal; slip = 0.08f; break;
                case "Glass": kind = SurfaceKind.Glass; slip = 0.1f; break;
                case "Crates": kind = SurfaceKind.Crate; slip = 0.02f; break;
                case "Fences": kind = SurfaceKind.Wood; slip = 0.03f; break;
                default: kind = SurfaceKind.Wood; slip = 0f; has = false; break;
            }
        }

        private static Transform Group(string name)
        {
            if (Groups.TryGetValue(name, out var t) && t != null) return t;
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            SurfaceFor(name, out var kind, out float slip, out bool has);
            if (has)
            {
                var sp = go.AddComponent<SurfaceProperties>();
                sp.kind = kind;
                sp.slipPercentage = slip;
            }
            Groups[name] = go.transform;
            return go.transform;
        }

        private static void NoShadows(GameObject go)
        {
            var r = go.GetComponent<MeshRenderer>();
            if (r == null) return;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        /// <summary>A box with world-space UVs. center is in world space.</summary>
        private static GameObject Part(string name, Transform parent, Vector3 center, Vector3 size, Material mat,
            float tile = 2f, bool collider = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<MeshFilter>().sharedMesh = MeshKit.Box(center, size, tile);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            NoShadows(go);
            return go;
        }

        private static GameObject Pipe(Vector3 a, Vector3 b, float radius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Pipe";
            go.transform.SetParent(Group("Metal"), false);
            Vector3 d = b - a;
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            go.transform.localScale = new Vector3(radius * 2f, d.magnitude * 0.5f, radius * 2f);
            go.GetComponent<MeshRenderer>().sharedMaterial = M.Metal;
            NoShadows(go);
            return go;
        }

        private static GameObject Cylinder(string name, Vector3 pos, Vector3 scale, Material mat, bool collider = false, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent != null ? parent : Group("Decor"), false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            NoShadows(go);
            return go;
        }

        // -------------------------------------------------------------- statics

        private static void MarkStatic()
        {
            var names = new HashSet<string> { "Terrain", "Masonry", "Fences" };
            foreach (var kv in Groups)
                if (names.Contains(kv.Key) && kv.Value != null)
                    foreach (var t in kv.Value.GetComponentsInChildren<Transform>())
                        GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }
    }
}
