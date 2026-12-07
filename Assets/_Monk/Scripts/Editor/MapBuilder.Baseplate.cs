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
    }
}
