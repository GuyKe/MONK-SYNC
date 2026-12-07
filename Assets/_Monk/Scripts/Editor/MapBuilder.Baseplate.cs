using System.Collections.Generic;
using Monk.Core;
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
        /// <summary>
        /// The current map: a plain, flat baseplate under a clear sky, with the monster models standing on pedestals and a
        /// button beside each to step through what it does. The previous map is kept (Monk > Stored Maps).
        /// </summary>
        public static void BuildBaseplate()
        {
            try
            {
                Seed = 1;
                A = ArtKit.Build();
                var old = GameObject.Find("Overgrown Sub-Level");
                if (old != null) Object.DestroyImmediate(old);
                old = GameObject.Find("Baseplate");
                if (old != null) Object.DestroyImmediate(old);
                _root = new GameObject("Baseplate").transform;
                Undo.RegisterCreatedObjectUndo(_root.gameObject, "Build Baseplate");
                _allMonsters.Clear();
                _labs = null; _vents = null; _exc = null; _wardrobe = null;

                // the plate itself, with a grid of lines every 10 m
                Box(_root, "Baseplate", new Vector3(0f, -0.5f, 0f), new Vector3(120f, 1f, 120f), A.Concrete, 6f, true, SurfaceKind.Concrete, 0.05f);
                var lines = new List<(Vector3, Vector3, Quaternion)>();
                for (int i = -6; i <= 6; i++)
                {
                    lines.Add((new Vector3(i * 10f, 0.005f, 0f), new Vector3(0.08f, 0.01f, 120f), Quaternion.identity));
                    lines.Add((new Vector3(0f, 0.005f, i * 10f), new Vector3(120f, 0.01f, 0.08f), Quaternion.identity));
                }
                Merged(_root, "Grid Lines", lines, A.PaintWhite, 1f, false);

                // spawn
                var sp = new GameObject("Spawn").transform; sp.SetParent(_root, false); sp.position = new Vector3(0f, 0.05f, -6f);
                _outpostSpawn = sp; _atriumSpawn = sp; _labsSpawn = sp; _coolingSpawn = sp; _excSpawn = sp;

                // the monster models on pedestals
                var bays = new (MonsterShowcase.Kind kind, float x, string name, Color col)[]
                {
                    (MonsterShowcase.Kind.Stalker, -14f, "THE STALKER", new Color(1f, 0.35f, 0.25f)),
                    (MonsterShowcase.Kind.Predator, 0f, "THE DEEP PREDATOR", new Color(0.3f, 0.9f, 1f)),
                    (MonsterShowcase.Kind.Mutant, 14f, "THE INFECTED", new Color(0.35f, 1f, 0.45f)),
                };
                foreach (var b in bays)
                {
                    Box(_root, "Pedestal", new Vector3(b.x, 0.15f, 14f), new Vector3(9f, 0.3f, 10f), A.Steel, 2f, true, SurfaceKind.Metal, 0.05f);
                    var go = new GameObject(b.name + " Model");
                    go.transform.SetParent(_root, false);
                    bool rev = b.kind != MonsterShowcase.Kind.Stalker;
                    go.transform.position = new Vector3(b.x, 0.3f, b.kind == MonsterShowcase.Kind.Predator ? 10f : 14f);
                    if (rev) go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    var sc = go.AddComponent<MonsterShowcase>();
                    sc.kind = b.kind; sc.scale = b.kind == MonsterShowcase.Kind.Stalker ? 0.6f : 1f;
                    Box(_root, "Button Post", new Vector3(b.x, 0.5f, 7.85f), new Vector3(0.6f, 1f, 0.3f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
                    sc.nextPad = MakePad(_root, "NEXT MOVE", new Vector3(b.x, 1.0f, 7.66f), Vector3.back, new Vector2(1.4f, 0.5f), b.col);
                    sc.mode = Text(_root, "NOW: ", new Vector3(b.x, 1.65f, 7.62f), 0.11f, b.col, Quaternion.identity);
                    Text(_root, b.name, new Vector3(b.x, 4.2f, 7.5f), 0.3f, b.col, Quaternion.identity);
                }

                BuildCrushDoor(_root, new Vector3(30f, 0f, 0f));
                BuildMirror(_root, new Vector3(9f, 0f, -6f));

                // sky, sun, fog
                var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(_root, false);
                sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                _sun = sunGo.AddComponent<Light>();
                _sun.type = LightType.Directional; _sun.intensity = 1.1f; _sun.color = new Color(1f, 0.96f, 0.88f); _sun.shadows = LightShadows.None;
                RenderSettings.sun = _sun;
                RenderSettings.skybox = new Material(Shader.Find("Skybox/Procedural") ?? Shader.Find("Standard"));
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.9f); RenderSettings.fogDensity = 0.002f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);

                BuildPlayerAndSystems();
                RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.9f); RenderSettings.fogDensity = 0.002f;
                RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);

                Selection.activeGameObject = _root.gameObject;
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log("Baseplate built. Save the scene (Ctrl+S).");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        /// <summary>
        /// A wall across the baseplate with a doorway whose two heavy leaves slam shut on a timer (CrushDoor). Walk through at the wrong
        /// moment and you are cut in half; reach in and your arm is crushed. A small room behind it makes the trip worth it.
        /// </summary>
        private static void BuildCrushDoor(Transform parent, Vector3 pos)
        {
            var g = Group(parent, "Crush Door");
            float X = pos.x;
            // the wall (0.6 thick, inner faces at X +- 0.3) with a 3 m doorway, 3.4 m high
            Box(g, "Wall", new Vector3(X, 2.5f, 13.25f), new Vector3(0.6f, 5f, 23.5f), A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Wall", new Vector3(X, 2.5f, -13.25f), new Vector3(0.6f, 5f, 23.5f), A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Lintel", new Vector3(X, 4.2f, 0f), new Vector3(0.6f, 1.6f, 3.1f), A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Hazard Beam", new Vector3(X, 3.46f, 0f), new Vector3(0.64f, 0.12f, 3.1f), A.Hazard, 2f, false);

            // the two leaves, sliding along z in pockets inside the wall
            var door = new GameObject("Door Leaves"); door.transform.SetParent(g, false);
            door.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 90f, 0f));
            Transform[] leaf = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float sgn = i == 0 ? -1f : 1f;
                var slab = Box(door.transform, i == 0 ? "Leaf A" : "Leaf B", door.transform.TransformPoint(new Vector3(sgn * 2.5f, 1.7f, 0f)), new Vector3(2f, 3.4f, 0.4f), A.Steel, 1.5f, true, SurfaceKind.Metal, 0.05f);
                Box(slab.transform, "Leading Edge", slab.transform.TransformPoint(new Vector3(-sgn * 0.93f, 0f, 0f)), new Vector3(0.14f, 3.4f, 0.44f), A.Hazard, 2f, false);
                Box(slab.transform, "Rib", slab.transform.TransformPoint(new Vector3(sgn * 0.1f, 0f, 0f)), new Vector3(0.1f, 3.2f, 0.46f), A.Rust, 1f, false);
                leaf[i] = slab.transform;
            }

            // so it is easy to find from the spawn: a tall glowing beacon over the door, an orange path on the floor, and a sign
            var beaconMat = Mats.Emissive(new Color(1f, 0.45f, 0.1f), 2.5f);
            Box(g, "Door Beacon", new Vector3(X, 12f, 0f), new Vector3(0.5f, 14f, 0.5f), beaconMat, 1f, false);
            Box(g, "Path To Door", new Vector3(15f, 0.02f, 0f), new Vector3(26f, 0.02f, 0.5f), beaconMat, 1f, false);
            Box(g, "Path From Spawn", new Vector3(2f, 0.02f, -3f), new Vector3(0.5f, 0.02f, 6f), beaconMat, 1f, false);
            Text(g, "CRUSH DOOR  >>>", new Vector3(4f, 2.2f, -5.5f), 0.4f, new Color(1f, 0.55f, 0.15f), Quaternion.identity);

            // warning lamps on both faces of the lintel, and signs
            var lamps = new List<Renderer>();
            foreach (float fx in new[] { -0.34f, 0.34f })
                lamps.Add(Box(g, "Warning Lamp", new Vector3(X + fx, 3.85f, 0f), new Vector3(0.08f, 0.3f, 0.8f), Mats.Emissive(new Color(0.2f, 1f, 0.4f), 3f), 1f, false).GetComponent<Renderer>());
            Sign(g, "DANGER\nDOOR SLAMS SHUT", new Vector3(X - 0.3f, 4.55f, 0f), Vector3.left, 0.16f, false, new Color(1f, 0.3f, 0.2f));
            Sign(g, "DANGER\nDOOR SLAMS SHUT", new Vector3(X + 0.3f, 4.55f, 0f), Vector3.right, 0.16f, false, new Color(1f, 0.3f, 0.2f));
            Text(g, "WAIT FOR THE GREEN LIGHT", new Vector3(X - 6f, 2.4f, -5f), 0.25f, new Color(1f, 0.8f, 0.2f), Quaternion.Euler(0f, 90f, 0f));

            var cd = door.AddComponent<CrushDoor>();
            cd.left = leaf[0]; cd.right = leaf[1]; cd.lamps = lamps.ToArray();
            cd.lampGreen = Mats.Emissive(new Color(0.2f, 1f, 0.4f), 3f); cd.lampRed = Mats.Emissive(new Color(1f, 0.1f, 0.05f), 4f); cd.lampOff = Tint(A.PaintWhite, new Color(0.1f, 0.02f, 0.02f));

            // the room behind the door
            Box(g, "Room Wall", new Vector3(X + 7f, 2.5f, 6.2f), new Vector3(14f, 5f, 0.4f), A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Room Wall", new Vector3(X + 7f, 2.5f, -6.2f), new Vector3(14f, 5f, 0.4f), A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Room Wall", new Vector3(X + 14f, 2.5f, 0f), new Vector3(0.4f, 5f, 12.8f), A.Concrete, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Room Roof", new Vector3(X + 7f, 5.2f, 0f), new Vector3(14f, 0.4f, 12.8f), A.ConcreteDark, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Room Lamp", new Vector3(X + 7f, 4.95f, 0f), new Vector3(3f, 0.1f, 0.5f), A.PanelOn, 1f, false);
            Text(g, "YOU MADE IT", new Vector3(X + 13.78f, 3f, 0f), 0.4f, new Color(0.4f, 1f, 0.5f), Quaternion.Euler(0f, -90f, 0f));
            Spot(g, "Room Light", new Vector3(X + 7f, 4.4f, 0f), new Color(1f, 0.9f, 0.7f), 1.4f, 14f);
        }

        /// <summary>A free-standing full-length mirror facing the spawn (-X), to see your ape, your jaw flapping, and your gear.</summary>
        private static void BuildMirror(Transform parent, Vector3 pos)
        {
            var g = Group(parent, "Mirror");
            Box(g, "Mirror Back", pos + new Vector3(0.12f, 1.7f, 0f), new Vector3(0.1f, 3.3f, 3.7f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            Box(g, "Mirror Frame Top", pos + new Vector3(0.0f, 3.38f, 0f), new Vector3(0.18f, 0.16f, 3.8f), A.Rust, 1f, false);
            Box(g, "Mirror Frame Bottom", pos + new Vector3(0.0f, 0.1f, 0f), new Vector3(0.18f, 0.16f, 3.8f), A.Rust, 1f, false);
            foreach (float z in new[] { -1.9f, 1.9f }) Box(g, "Mirror Frame Side", pos + new Vector3(0.0f, 1.74f, z), new Vector3(0.18f, 3.3f, 0.16f), A.Rust, 1f, false);
            foreach (float z in new[] { -1.6f, 1.6f }) Box(g, "Mirror Foot", pos + new Vector3(0.3f, 0.25f, z), new Vector3(0.9f, 0.5f, 0.18f), A.Steel, 1f, true, SurfaceKind.Metal, 0.05f);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Mirror";
            quad.transform.SetParent(g, false);
            quad.transform.SetPositionAndRotation(pos + new Vector3(0.05f, 1.74f, 0f), Quaternion.LookRotation(Vector3.right));   // a Quad faces -Z: its face looks toward -X, at the spawn
            quad.transform.localScale = new Vector3(3.6f, 3.1f, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = A.Mirror; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = quad.AddComponent<MirrorSurface>(); m.surface = mr; m.mirrorMaterial = A.Mirror; m.activeDistance = 16f;
            Text(g, "MIRROR", new Vector3(pos.x - 0.2f, 3.75f, pos.z), 0.3f, new Color(0.7f, 0.9f, 0.8f), Quaternion.Euler(0f, 90f, 0f));
        }
    }
}
