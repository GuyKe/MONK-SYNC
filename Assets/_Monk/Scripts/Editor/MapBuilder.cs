using System.Collections.Generic;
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
    /// Menu: Monk > Build Liminal Suburb (the name is kept for the Quest build). Builds the whole gun game: Level 0 with the
    /// gun shop you start in (unlimited mode), the Poolrooms (survival), the 2D main menu, the player and all systems.
    /// </summary>
    public static partial class MapBuilder
    {
        private static BackroomsAssets.Set M;
        private static Transform _root;
        private static int Seed;

        [MenuItem("Monk/Build Liminal Suburb")]
        public static void BuildDefault() => Build(20261201);

        [MenuItem("Monk/Build Liminal Suburb (new random layout)")]
        public static void BuildRandomLayout() => Build(System.Environment.TickCount & 0x7fffffff);

        public static void Build(int seed)
        {
            try
            {
                Seed = seed;
                Progress("Generating textures and materials", 0.03f);
                M = BackroomsAssets.Build();

                foreach (var n in new[] { "Liminal Suburb", "Backrooms Map", "Gun Game" })
                {
                    var old = GameObject.Find(n);
                    if (old != null) Object.DestroyImmediate(old);
                }
                _root = new GameObject("Gun Game").transform;
                Undo.RegisterCreatedObjectUndo(_root.gameObject, "Build Gun Game");

                Progress("Level 0", 0.1f);
                BuildLevel0();
                Progress("The gun shop", 0.45f);
                BuildShop();
                Progress("Level 37: the Poolrooms", 0.55f);
                BuildPoolrooms();
                Progress("Menu, player and systems", 0.9f);
                var loco = BuildPlayerAndSystems();
                FinishLevel0(loco);
                FinishPool(loco);
                BuildGameFlow(loco);

                Selection.activeGameObject = _root.gameObject;
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log($"Gun game built (seed {Seed}). Save the scene (Ctrl+S).");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void Progress(string what, float t) => EditorUtility.DisplayProgressBar("Building the game", what, t);

        // ---------------------------------------------------------------- helpers

        private static Material Tinted(Material m, Color c) => new Material(m) { color = c };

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
    }
}
