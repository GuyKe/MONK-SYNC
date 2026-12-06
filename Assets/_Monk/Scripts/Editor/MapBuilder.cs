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
    /// Menu: Monk > Build Overgrown Sub-Level. Builds the whole game in the open scene: the Canopy Sanctuary hub, the
    /// Abandoned Research Base, the Flooded Abyss and the Deep Mines, the monsters, and the ape player rig.
    /// </summary>
    public static partial class MapBuilder
    {
        private static ArtKit.Set A;
        private static Transform _root;
        private static int Seed;

        [MenuItem("Monk/Build Overgrown Sub-Level")]
        public static void BuildDefault() => Build(20261206);

        [MenuItem("Monk/Build Overgrown Sub-Level (new random layout)")]
        public static void BuildRandomLayout() => Build(System.Environment.TickCount & 0x7fffffff);

        public static void Build(int seed)
        {
            try
            {
                Seed = seed;
                Progress("Textures and materials", 0.02f);
                A = ArtKit.Build();
                var old = GameObject.Find("Overgrown Sub-Level");
                if (old != null) Object.DestroyImmediate(old);
                _root = new GameObject("Overgrown Sub-Level").transform;
                Undo.RegisterCreatedObjectUndo(_root.gameObject, "Build Overgrown Sub-Level");

                Progress("Research Base", 0.1f);
                BuildBase();
                Progress("Flooded Abyss", 0.35f);
                BuildAbyss();
                Progress("Deep Mines", 0.5f);
                BuildMines();
                Progress("Canopy Sanctuary", 0.75f);
                BuildHub();
                Progress("Player and systems", 0.92f);
                BuildPlayerAndSystems();

                Selection.activeGameObject = _root.gameObject;
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log($"Overgrown Sub-Level built (seed {Seed}). Save the scene (Ctrl+S).");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        private static void Progress(string what, float t) => EditorUtility.DisplayProgressBar("Building the game", what, t);

        // ---------------------------------------------------------------- helpers

        private static Transform Group(Transform parent, string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            return g;
        }

        private static void Surface(GameObject go, SurfaceKind kind, float slip)
        {
            var sp = go.GetComponent<SurfaceProperties>() ?? go.AddComponent<SurfaceProperties>();
            sp.kind = kind; sp.slipPercentage = slip;
        }

        /// <summary>A box with world-space UVs and a box collider. 'center' is in world space.</summary>
        private static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat, float tile = 2f, bool collider = true,
            SurfaceKind kind = SurfaceKind.Concrete, float slip = 0.04f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<MeshFilter>().sharedMesh = MeshKit.Box(center, size, tile);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (collider) { go.AddComponent<BoxCollider>().size = size; Surface(go, kind, slip); }
            return go;
        }

        /// <summary>A mesh-shaped part (cylinder, cone, sphere...) with an optional collider matching the shape.</summary>
        private static GameObject Shape(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3? euler = null, bool collider = false,
            SurfaceKind kind = SurfaceKind.Wood, float slip = 0.03f)
        {
            var go = Monk.Core.Shapes.Part(parent, mesh, mat, pos, scale, euler, 0, name);
            go.transform.position = pos;
            if (collider) { go.AddComponent<MeshCollider>().sharedMesh = mesh; Surface(go, kind, slip); }
            return go;
        }

        private static GameObject Merged(Transform parent, string name, List<(Vector3, Vector3, Quaternion)> boxes, Material mat, float tile, bool collider,
            SurfaceKind kind = SurfaceKind.Concrete, float slip = 0.04f)
        {
            if (boxes.Count == 0) return null;
            var mesh = MeshKit.Merge(boxes, tile);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (collider) { go.AddComponent<MeshCollider>().sharedMesh = mesh; Surface(go, kind, slip); }
            return go;
        }

        private static TextMesh Text(Transform parent, string s, Vector3 pos, float size, Color color, Quaternion? rot = null, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot ?? Quaternion.identity);
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = s; tm.fontSize = 64; tm.characterSize = size; tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
            tm.color = color;
            return tm;
        }

        /// <summary>A touch pad. Faces along 'facing' (the way the pad's label reads: its back is -facing).</summary>
        private static Pad MakePad(Transform parent, string label, Vector3 pos, Quaternion facing, Vector2 size, Color? colour = null)
        {
            var body = Box(parent, "Pad", pos, new Vector3(size.x, size.y, 0.08f), Tint(A.Plastic, colour ?? new Color(0.85f, 0.8f, 0.45f)), 1f);
            body.transform.rotation = facing;
            // box mesh was baked axis-aligned: rebuild it in local space for rotated pads
            body.GetComponent<MeshFilter>().sharedMesh = MeshKit.Box(Vector3.zero, new Vector3(size.x, size.y, 0.08f), 1f);
            body.GetComponent<BoxCollider>().size = new Vector3(size.x, size.y, 0.08f);
            var pad = body.AddComponent<Pad>();
            Text(body.transform, label, pos + facing * new Vector3(0f, 0f, -0.05f), 0.02f, new Color(0.12f, 0.1f, 0.04f), facing);
            return pad;
        }

        private static Material Tint(Material m, Color c) => new Material(m) { color = c };

        private static Vector3 CellCentre(Vector3 origin, float cell, int x, int z, float y = 0f) => origin + new Vector3((x + 0.5f) * cell, y, (z + 0.5f) * cell);
    }
}
