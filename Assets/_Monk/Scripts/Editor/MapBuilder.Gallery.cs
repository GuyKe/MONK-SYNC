using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using Monk.World;
using UnityEditor;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private static Transform _gallerySpawn;

        /// <summary>
        /// The maps menu: a long hall with the ten reference pictures framed on the walls. Slap SELECT under a picture to pick that map
        /// (the breakroom elevator takes you there), PLAY to go to the breakroom, BACK for the main menu.
        /// </summary>
        private static void BuildMapGallery(Transform parent, Vector3 o)
        {
            var g = Group(parent, "Maps Gallery");
            Vector3 W(float x, float y, float z) => o + new Vector3(x, y, z);
            Material wall = Tint(A.Plaster, new Color(0.55f, 0.5f, 0.45f));
            var shell = new List<(Vector3, Vector3, Quaternion)>
            {
                (W(0f, 3f, 7.5f), new Vector3(42f, 6f, 1f), Quaternion.identity), (W(0f, 3f, -7.5f), new Vector3(42f, 6f, 1f), Quaternion.identity),
                (W(20.5f, 3f, 0f), new Vector3(1f, 6f, 14f), Quaternion.identity), (W(-20.5f, 3f, 0f), new Vector3(1f, 6f, 14f), Quaternion.identity),
            };
            Merged(g, "Gallery Walls", shell, wall, 3f, true, SurfaceKind.Concrete, 0.05f);
            Box(g, "Gallery Floor", W(0f, -0.5f, 0f), new Vector3(42f, 1f, 16f), A.Carpet, 3f, true, SurfaceKind.Carpet, 0.01f);
            Box(g, "Gallery Ceiling", W(0f, 6.25f, 0f), new Vector3(42f, 0.5f, 16f), A.Ceiling, 4f, true, SurfaceKind.Concrete, 0.05f);
            for (int i = -2; i <= 2; i++)
            {
                Box(g, "Gallery Strip", W(i * 8f, 5.95f, 0f), new Vector3(0.3f, 0.06f, 6f), A.TungstenBulb, 1f, false);
                Spot(g, "Gallery Light", W(i * 8f, 5.2f, 0f), new Color(1f, 0.85f, 0.6f), 1.5f, 11f);
            }
            Text(g, "MAPS", W(0f, 5.3f, 6.95f), 0.7f, new Color(1f, 0.9f, 0.6f), Quaternion.LookRotation(Vector3.forward));
            Text(g, "SLAP SELECT UNDER A PICTURE, THEN PLAY", W(0f, 4.7f, 6.95f), 0.2f, new Color(0.85f, 0.9f, 1f), Quaternion.LookRotation(Vector3.forward));

            var pads = new Pad[10]; var frames = new Renderer[10];
            for (int i = 0; i < 10; i++)
            {
                bool north = i < 5;                                   // 0-4 on the north wall, 5-9 on the south wall
                float x = -16f + (i % 5) * 8f, faceZ = north ? 7f : -7f;
                Vector3 normal = north ? Vector3.back : Vector3.forward;
                string path = $"Assets/_Monk/Art/Maps/map{i}.jpg";
                AssetDatabase.ImportAsset(path);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                float aspect = tex != null ? (float)tex.width / tex.height : 1.5f;
                float w = Mathf.Min(5.6f, 3.4f * aspect), h = w / aspect;
                var frame = Box(g, "Frame " + MapTitles[i], W(x, 3.0f, faceZ + normal.z * 0.04f), new Vector3(w + 0.3f, h + 0.3f, 0.12f), A.FrameOff, 1f, false);
                frames[i] = frame.GetComponent<Renderer>();
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "Picture " + MapTitles[i]; q.transform.SetParent(g, false);
                q.transform.SetPositionAndRotation(W(x, 3.0f, faceZ + normal.z * 0.1f), north ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f));
                q.transform.localScale = new Vector3(w, h, 1f);
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture")) { color = Color.white };
                if (tex != null) mat.mainTexture = tex;
                var mr = q.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Text(g, MapTitles[i], W(x, 5.2f, faceZ + normal.z * 0.1f), Mathf.Min(0.3f, 7f / (MapTitles[i].Length * 0.86f) / 7f * 3f), new Color(1f, 0.92f, 0.7f), north ? Quaternion.LookRotation(Vector3.forward) : Quaternion.LookRotation(Vector3.back));
                pads[i] = MakePad(g, "SELECT", W(x, 0.95f, faceZ + normal.z * 0.05f), normal, new Vector2(1.7f, 0.5f), new Color(0.85f, 0.8f, 0.45f));
            }
            var sel = g.gameObject.AddComponent<MapSelector>();
            sel.selectPads = pads; sel.titles = MapTitles; sel.frames = frames; sel.frameOff = A.FrameOff; sel.frameOn = A.FrameOn;
            sel.selectedText = Text(g, "", W(17.9f, 3.4f, 0f), 0.22f, new Color(0.6f, 1f, 0.7f), Quaternion.LookRotation(Vector3.right));

            // the east end: PLAY and BACK
            var play = MakePad(g, "PLAY", W(19.95f, 1.2f, 1.5f), Vector3.left, new Vector2(1.6f, 0.6f), new Color(0.4f, 0.85f, 0.45f));
            var back = MakePad(g, "BACK", W(19.95f, 1.2f, -1.5f), Vector3.left, new Vector2(1.6f, 0.6f), new Color(0.85f, 0.5f, 0.4f));
            play.gameObject.AddComponent<PlayButton>().pad = play;
            var bb = back.gameObject.AddComponent<PlayButton>(); bb.pad = back; bb.destination = _menuSpawn; bb.message = "MAIN MENU";
            var sp = new GameObject("Gallery Spawn").transform; sp.SetParent(g, false); sp.position = W(-17.5f, 0.05f, 0f);
            _gallerySpawn = sp;
            AddZone(g, "Gallery Atmosphere", Zone.Outpost, new Bounds(W(0f, 3f, 0f), new Vector3(46f, 10f, 20f)), new Color(0.16f, 0.13f, 0.11f), 0.012f, new Color(0.5f, 0.45f, 0.4f), 0f, false, null, 0f);
        }
    }
}
