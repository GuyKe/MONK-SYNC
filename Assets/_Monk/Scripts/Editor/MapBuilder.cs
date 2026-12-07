using System.Collections.Generic;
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
    /// <summary>
    /// Menu: Monk > Build Overgrown Sub-Level. Builds the whole game in the open scene: a 1980s brutalist containment
    /// facility in five zones (Outpost Zero, the Central Atrium, the Containment Labs and vents, the Flooded Cooling Chamber,
    /// the Deep Excavation Shafts), the monsters, and the ape player rig.
    /// </summary>
    public static partial class MapBuilder
    {
        private static ArtKit.Set A;
        private static Transform _root;
        private static int Seed;
        private static readonly List<(Vector3, Vector3, Quaternion)> _none = new List<(Vector3, Vector3, Quaternion)>();

        /// <summary>The current map: the forest and the cave, with the break room behind an elevator (see MapBuilder.Wilds.cs).</summary>
        public static void BuildDefault() => BuildForestCave();

        [MenuItem("Monk/Stored Maps/Build Baseplate")]
        public static void BuildBaseplateMenu() => BuildBaseplate();

        // The Overgrown Sub-Level (five-zone facility, lobby, Map Room, Monster Room) is stored for later: still buildable from here,
        // and tagged in git as 'archive/overgrown-sub-level-map'.
        [MenuItem("Monk/Stored Maps/Build Overgrown Sub-Level")]
        public static void BuildOvergrown() => Build(20261208);

        [MenuItem("Monk/Stored Maps/Build Overgrown Sub-Level (new random layout)")]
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
                _allMonsters.Clear();

                Progress("Zone 2: Central Atrium", 0.08f);
                BuildAtrium();
                Progress("Zone 3: Containment Labs and vents", 0.25f);
                BuildLabs();
                Progress("Zone 4: Flooded Cooling Chamber", 0.5f);
                BuildCooling();
                Progress("Zone 5: Deep Excavation Shafts", 0.62f);
                BuildExcavation();
                Progress("Zone 1: Outpost Zero", 0.8f);
                BuildOutpost();
                Progress("Player and systems", 0.93f);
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
            go.AddComponent<MeshFilter>().sharedMesh = MeshKit.Box(Vector3.zero, size, tile);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (collider) { go.AddComponent<BoxCollider>().size = size; Surface(go, kind, slip); }
            return go;
        }

        /// <summary>A box rotated about an axis (slanted pillars, ramps, leaning walls). Rotation is applied to the object.</summary>
        private static GameObject RBox(Transform parent, string name, Vector3 center, Vector3 size, Quaternion rot, Material mat, float tile = 2f, bool collider = true,
            SurfaceKind kind = SurfaceKind.Concrete, float slip = 0.04f)
        {
            var go = Box(parent, name, center, size, mat, tile, collider, kind, slip);
            go.transform.rotation = rot;
            return go;
        }

        private static GameObject Shape(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3? euler = null, bool collider = false,
            SurfaceKind kind = SurfaceKind.Wood, float slip = 0.03f)
        {
            var go = Shapes.Part(parent, mesh, mat, pos, scale, euler, 0, name);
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

        private static void MergeMeshes(Transform parent, string name, List<(Mesh mesh, Matrix4x4 m)> parts, Material mat)
        {
            if (parts.Count == 0) return;
            var ci = new CombineInstance[parts.Count];
            for (int i = 0; i < parts.Count; i++) { ci[i].mesh = parts[i].mesh; ci[i].transform = parts[i].m; }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(ci, true, true);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Text made of geometry (a dot-matrix font): hidden by walls. 'rot' faces like a text mesh (read from -Z).</summary>
        private static ShapeText Text(Transform parent, string s, Vector3 pos, float size, Color color, Quaternion? rot = null, ShapeText.Anchor anchor = ShapeText.Anchor.Center) =>
            ShapeText.Create(parent, s, pos, size, color, rot, anchor);

        /// <summary>A painted or glowing wall sign: a backing plate with shape text. 'facing' is the direction the wall faces into the room (-Z of the text).</summary>
        private static void Sign(Transform parent, string text, Vector3 pos, Vector3 facing, float size = 0.25f, bool glow = true, Color? colour = null)
        {
            // The plate is thick and sits half inside whatever it hangs on, so a sign can never float off its wall.
            Quaternion rot = Quaternion.LookRotation(-facing);
            int lines = text.Split('\n').Length, longest = 0;
            foreach (var l in text.Split('\n')) longest = Mathf.Max(longest, l.Length);
            float w = longest * size / 7f * 6f + size * 0.6f, h = lines * size / 7f * 10f + size * 0.2f;
            var plate = Box(parent, "Sign", pos - facing * 0.08f, new Vector3(w, h, 0.2f), glow ? A.ExitGreen : A.PaintWhite, 1f, false);
            plate.transform.rotation = rot;
            plate.GetComponent<MeshFilter>().sharedMesh = MeshKit.Box(Vector3.zero, new Vector3(w, h, 0.2f), 1f);
            var dark = Box(parent, "Sign Face", pos + facing * 0.022f, new Vector3(w - 0.06f, h - 0.06f, 0.02f), A.Screen, 1f, false);
            dark.transform.rotation = rot;
            dark.GetComponent<MeshFilter>().sharedMesh = MeshKit.Box(Vector3.zero, new Vector3(w - 0.06f, h - 0.06f, 0.02f), 1f);
            Text(parent, text, pos + facing * 0.04f, size, colour ?? new Color(0.35f, 1f, 0.55f), rot);
        }

        /// <summary>A touch pad. 'facing' is the direction the pad's label looks toward (toward the player).</summary>
        private static Pad MakePad(Transform parent, string label, Vector3 pos, Vector3 facing, Vector2 size, Color? colour = null)
        {
            Quaternion rot = Quaternion.LookRotation(-facing);
            var body = Box(parent, "Pad", pos, new Vector3(size.x, size.y, 0.08f), Tint(A.Plastic, colour ?? new Color(0.85f, 0.8f, 0.45f)), 1f);
            body.transform.rotation = rot;
            var pad = body.AddComponent<Pad>();
            Text(body.transform, label, pos + facing * 0.045f, Mathf.Min(size.y * 0.45f, size.x / (label.Length * 0.86f + 0.8f)), new Color(0.1f, 0.08f, 0.03f), rot);
            return pad;
        }

        private static Material Tint(Material m, Color c) => new Material(m) { color = c };

        private static ActionButton MakeButton(Transform parent, string name, Vector3 pos, Vector3 size, Material mat) =>
            Box(parent, name, pos, size, mat, 1f).AddComponent<ActionButton>();

        private static LootNode Node(Transform parent, Vector3 pos, LootTier tier, int keyColor = 0, int group = 0)
        {
            var go = new GameObject("Loot Node " + tier);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var n = go.AddComponent<LootNode>();
            n.tier = tier; n.keyColor = keyColor; n.group = group;
            return n;
        }

        private static void AddZone(Transform parent, string name, Zone zone, Bounds b, Color fog, float density, Color ambient, float sun, bool sky, AudioClip loop, float vol)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var z = go.AddComponent<ZoneAtmosphere>();
            z.zone = zone; z.bounds = b; z.fog = fog; z.fogDensity = density; z.ambient = ambient; z.sun = sun; z.sky = sky; z.loop = loop; z.loopVolume = vol;
        }

        /// <summary>A wall along an axis with rectangular holes in it (doorways, windows, openings), as boxes.</summary>
        private static void WallWithHoles(List<(Vector3, Vector3, Quaternion)> list, bool alongX, float fixedC, float from, float to, float y0, float y1, float thick,
            List<(float a, float b, float h0, float h1)> holes)
        {
            var cuts = new SortedSet<float> { from, to };
            foreach (var h in holes) { cuts.Add(Mathf.Clamp(h.a, from, to)); cuts.Add(Mathf.Clamp(h.b, from, to)); }
            var pts = new List<float>(cuts);
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                float a = pts[i], b = pts[i + 1], mid = (a + b) * 0.5f, len = b - a;
                if (len < 0.01f) continue;
                (float a, float b, float h0, float h1)? hole = null;
                foreach (var h in holes) if (mid > h.a && mid < h.b) hole = h;
                void Add(float ya, float yb)
                {
                    if (yb - ya < 0.01f) return;
                    Vector3 c = alongX ? new Vector3(mid, (ya + yb) * 0.5f, fixedC) : new Vector3(fixedC, (ya + yb) * 0.5f, mid);
                    Vector3 s = alongX ? new Vector3(len, yb - ya, thick) : new Vector3(thick, yb - ya, len);
                    list.Add((c, s, Quaternion.identity));
                }
                if (hole == null) Add(y0, y1);
                else { Add(y0, hole.Value.h0); Add(hole.Value.h1, y1); }
            }
        }

        private static Vector3 CellCentre(Vector3 origin, float cell, int x, int z, float y = 0f) => origin + new Vector3((x + 0.5f) * cell, y, (z + 0.5f) * cell);
    }
}
