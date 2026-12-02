using System.Collections.Generic;
using Monk.Gameplay;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    /// <summary>The main menu: a small, sealed room in the Level 0 look, with nothing hostile in it, and big PLAY and SETTINGS buttons.</summary>
    public static partial class MapBuilder
    {
        private static readonly Vector3 MenuOrigin = new Vector3(0f, 0f, -4000f);
        private static Vector3 _menuStart;
        private static Bounds _menuBounds;
        private static GameSettings _gameSettings;
        private static readonly List<MenuButton> _menuButtons = new List<MenuButton>();

        private static TextMesh MenuText(Transform parent, string s, Vector3 pos, float size, Quaternion rot, Color color)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = s;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            return tm;
        }

        private static MenuButton MenuBtn(Transform parent, string label, Vector3 pos, Vector3 size, Quaternion rot, MenuButton.Action action, float textSize)
        {
            var body = Part("Button", parent, pos, size, Tinted(M.Plastic, new Color(0.88f, 0.8f, 0.45f)), 1f);
            body.transform.rotation = rot;
            var btn = body.AddComponent<MenuButton>();
            btn.action = action;
            Vector3 front = rot * Vector3.back * (size.z * 0.5f + 0.01f);
            // The label sits on the face that looks into the room.
            btn.label = MenuText(body.transform, label, pos + front, textSize, rot, new Color(0.15f, 0.12f, 0.05f));
            _menuButtons.Add(btn);
            return btn;
        }

        private static void BuildMenuRoom()
        {
            const float half = 4f, H = 3f, T = 0.3f;
            var root = new GameObject("Main Menu Room").transform;
            root.SetParent(_root, false);
            var sp = root.gameObject.AddComponent<SurfaceProperties>();
            sp.kind = SurfaceKind.Carpet; sp.slipPercentage = 0.02f;
            Vector3 o = MenuOrigin;
            var wall = M.Wallpapers[0];

            Part("Floor", root, o + new Vector3(0f, -0.2f, 0f), new Vector3(2 * half + 2 * T, 0.4f, 2 * half + 2 * T), M.Carpets[0], 3f);
            Part("Ceiling", root, o + new Vector3(0f, H + 0.2f, 0f), new Vector3(2 * half + 2 * T, 0.4f, 2 * half + 2 * T), M.Ceilings[0], 2.4f);
            Part("Wall N", root, o + new Vector3(0f, H * 0.5f, half + T * 0.5f), new Vector3(2 * half + 2 * T, H, T), wall, 2.5f);
            Part("Wall S", root, o + new Vector3(0f, H * 0.5f, -half - T * 0.5f), new Vector3(2 * half + 2 * T, H, T), wall, 2.5f);
            Part("Wall E", root, o + new Vector3(half + T * 0.5f, H * 0.5f, 0f), new Vector3(T, H, 2 * half), wall, 2.5f);
            Part("Wall W", root, o + new Vector3(-half - T * 0.5f, H * 0.5f, 0f), new Vector3(T, H, 2 * half), wall, 2.5f);
            foreach (var z in new[] { -2f, 2f })
                foreach (var x in new[] { -2f, 2f })
                    Part("Light", root, o + new Vector3(x, H - 0.03f, z), new Vector3(1.25f, 0.05f, 0.62f), M.PanelOn, 1f, false);
            Part("Baseboard", root, o + new Vector3(0f, 0.07f, half - 0.03f), new Vector3(2 * half, 0.14f, 0.06f), M.Baseboard, 2f, false);

            var facing = Quaternion.identity;   // buttons on the north wall, facing south into the room
            MenuText(root, "MONK-SYNC", o + new Vector3(0f, 2.35f, half - 0.02f), 0.06f, facing, new Color(0.25f, 0.2f, 0.05f));
            MenuText(root, "slap a button", o + new Vector3(0f, 0.55f, half - 0.02f), 0.02f, facing, new Color(0.35f, 0.3f, 0.12f));
            var play = MenuBtn(root, "PLAY", o + new Vector3(-1.3f, 1.35f, half - 0.12f), new Vector3(2f, 0.8f, 0.2f), facing, MenuButton.Action.Play, 0.045f);
            var set = MenuBtn(root, "SETTINGS", o + new Vector3(1.3f, 1.35f, half - 0.12f), new Vector3(2f, 0.8f, 0.2f), facing, MenuButton.Action.ToggleSettings, 0.04f);

            // Settings: on the west wall, shown when you press SETTINGS.
            var panel = new GameObject("Settings Panel").transform;
            panel.SetParent(root, false);
            var faceEast = Quaternion.Euler(0f, -90f, 0f);   // text reads for someone standing in the room and looking west
            MenuText(panel, "SETTINGS", o + new Vector3(-half + 0.03f, 2.35f, 0f), 0.04f, faceEast, new Color(0.25f, 0.2f, 0.05f));
            var vol = MenuBtn(panel, "VOLUME", o + new Vector3(-half + 0.12f, 1.55f, 0f), new Vector3(0.2f, 0.7f, 2.4f), faceEast, MenuButton.Action.Volume, 0.03f);
            var spd = MenuBtn(panel, "SPEED", o + new Vector3(-half + 0.12f, 0.7f, 0f), new Vector3(0.2f, 0.7f, 2.4f), faceEast, MenuButton.Action.Speed, 0.03f);
            panel.gameObject.SetActive(false);
            set.settingsPanel = panel.gameObject;

            _menuStart = o + new Vector3(0f, 0.05f, 0.8f);
            var spawn = new GameObject("Menu Spawn");
            spawn.transform.SetParent(root, false);
            spawn.transform.SetPositionAndRotation(_menuStart, Quaternion.identity);
            spawn.AddComponent<SpawnPoint>();
            _menuBounds = new Bounds(o + new Vector3(0f, 1.5f, 0f), new Vector3(2 * half + 4f, 14f, 2 * half + 4f));
        }

        private static void FinishMenuRoom()
        {
            foreach (var b in _menuButtons) b.settings = _gameSettings;
        }
    }
}
