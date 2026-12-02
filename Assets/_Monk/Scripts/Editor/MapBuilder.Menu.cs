using System.Collections.Generic;
using Monk.Cosmetics;
using Monk.Gameplay;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    /// <summary>
    /// The main menu is a place you can walk around: you spawn at the end of a short hall that turns left to the cosmetics
    /// room (a shop screen and a mirror) and right to the gamemode room (statues with PLAY buttons). Level 0 look,
    /// nothing hostile.
    /// </summary>
    public static partial class MapBuilder
    {
        private static readonly Vector3 MenuOrigin = new Vector3(0f, 0f, -4000f);
        private static Vector3 _menuStart;
        private static Bounds _menuBounds;
        private static Transform _menuSpawn;
        private static GameSettings _gameSettings;
        private static CosmeticShop _shop;
        private static readonly List<MenuButton> _menuButtons = new List<MenuButton>();

        private const float MH = 3.4f, MT = 0.3f;
        private static readonly Quaternion FaceSouth = Quaternion.identity;                 // text for someone looking north
        private static readonly Quaternion FaceEast = Quaternion.Euler(0f, -90f, 0f);       // for someone looking west (on a west wall)
        private static readonly Quaternion FaceWest = Quaternion.Euler(0f, 90f, 0f);        // for someone looking east (on an east wall)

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

        /// <summary>A slap button. 'rot' faces the way the label reads; the button sticks out of the wall toward whoever reads it.</summary>
        private static MenuButton MenuBtn(Transform parent, string label, Vector3 pos, Vector3 size, Quaternion rot, MenuButton.Action action,
            float textSize, int arg = 0)
        {
            var body = Part("Button", parent, pos, size, Tinted(M.Plastic, new Color(0.88f, 0.8f, 0.45f)), 1f);
            var btn = body.AddComponent<MenuButton>();
            btn.action = action;
            btn.arg = arg;
            Vector3 front = rot * Vector3.back * (size.z * 0.5f + 0.01f);
            if (rot != FaceSouth) front = rot * Vector3.back * (size.x * 0.5f + 0.01f);
            btn.label = MenuText(body.transform, label, pos + front, textSize, rot, new Color(0.15f, 0.12f, 0.05f));
            _menuButtons.Add(btn);
            return btn;
        }

        private static void MWall(Transform root, Vector3 o, float x0, float z0, float x1, float z1, Material mat)
        {
            bool alongX = z0 == z1;
            float len = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
            float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f;
            Part("Wall", root, o + new Vector3(mx, MH * 0.5f, mz), alongX ? new Vector3(len + MT, MH, MT) : new Vector3(MT, MH, len + MT), mat, 2.5f);
        }

        private static void MRoom(Transform root, Vector3 o, float x0, float z0, float x1, float z1, bool lights = true)
        {
            float w = x1 - x0, d = z1 - z0, cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            Part("Floor", root, o + new Vector3(cx, -0.2f, cz), new Vector3(w, 0.4f, d), M.Carpets[0], 3f);
            Part("Ceiling", root, o + new Vector3(cx, MH + 0.2f, cz), new Vector3(w, 0.4f, d), M.Ceilings[0], 2.4f);
            if (!lights) return;
            for (float z = z0 + 2.5f; z < z1; z += 5f)
                for (float x = x0 + 2.5f; x < x1; x += 5f)
                    Part("Light", root, o + new Vector3(x, MH - 0.03f, z), new Vector3(1.25f, 0.05f, 0.62f), M.PanelOn, 1f, false);
        }

        private static Material StoneMat(HazmatModel.Mats m)
        {
            Color stone = new Color(0.82f, 0.82f, 0.79f);
            m.suit.color = stone; m.glove.color = new Color(0.7f, 0.7f, 0.68f); m.canister.color = new Color(0.6f, 0.6f, 0.58f);
            m.respirator.color = new Color(0.65f, 0.65f, 0.63f); m.tape.color = new Color(0.4f, 0.4f, 0.4f); m.visor.color = new Color(0.45f, 0.5f, 0.55f);
            return m.suit;
        }

        private static void BuildMenuRoom()
        {
            var root = new GameObject("Main Menu").transform;
            root.SetParent(_root, false);
            var sp = root.gameObject.AddComponent<SurfaceProperties>();
            sp.kind = SurfaceKind.Carpet; sp.slipPercentage = 0.02f;
            Vector3 o = MenuOrigin;
            var wall = M.Wallpapers[0];

            // Floors, ceilings and lights: the hall (spawn end, then the crossing) and the two rooms.
            MRoom(root, o, -2f, -6f, 2f, 4f);
            MRoom(root, o, -10f, 4f, 10f, 8f);
            MRoom(root, o, -26f, -2f, -10f, 14f);
            MRoom(root, o, 10f, -2f, 26f, 14f);

            // Walls.
            MWall(root, o, -2, -6, -2, 4, wall); MWall(root, o, 2, -6, 2, 4, wall); MWall(root, o, -2, -6, 2, -6, wall);
            MWall(root, o, -10, 8, 10, 8, wall); MWall(root, o, -10, 4, -2, 4, wall); MWall(root, o, 2, 4, 10, 4, wall);
            foreach (float s in new[] { -1f, 1f })
            {
                MWall(root, o, 26 * s, 14, 10 * s, 14, wall); MWall(root, o, 26 * s, -2, 10 * s, -2, wall);
                MWall(root, o, 26 * s, -2, 26 * s, 14, wall);
                MWall(root, o, 10 * s, -2, 10 * s, 4, wall); MWall(root, o, 10 * s, 8, 10 * s, 14, wall);
            }

            // The hall: title, directions, settings.
            MenuText(root, "MONK-SYNC", o + new Vector3(0f, 2.4f, 7.82f), 0.08f, FaceSouth, new Color(0.25f, 0.2f, 0.05f));
            MenuText(root, "< COSMETICS", o + new Vector3(-6f, 1.4f, 7.82f), 0.04f, FaceSouth, new Color(0.3f, 0.25f, 0.08f));
            MenuText(root, "GAMEMODES >", o + new Vector3(6f, 1.4f, 7.82f), 0.04f, FaceSouth, new Color(0.3f, 0.25f, 0.08f));
            MenuText(root, "SETTINGS", o + new Vector3(1.88f, 2.1f, -3.3f), 0.03f, FaceWest, new Color(0.25f, 0.2f, 0.05f));
            MenuBtn(root, "VOLUME", o + new Vector3(1.88f, 1.35f, -4.3f), new Vector3(0.2f, 0.5f, 1.5f), FaceWest, MenuButton.Action.Volume, 0.02f);
            MenuBtn(root, "SPEED", o + new Vector3(1.88f, 1.35f, -2.3f), new Vector3(0.2f, 0.5f, 1.5f), FaceWest, MenuButton.Action.Speed, 0.02f);

            BuildCosmeticsRoom(root, o);
            BuildGamemodeRoom(root, o);

            _menuStart = o + new Vector3(0f, 0.05f, -3f);
            var spawn = new GameObject("Menu Spawn");
            spawn.transform.SetParent(root, false);
            spawn.transform.SetPositionAndRotation(_menuStart, Quaternion.identity);
            spawn.AddComponent<SpawnPoint>();
            _menuSpawn = spawn.transform;
            _menuBounds = new Bounds(o + new Vector3(0f, 1.5f, 4f), new Vector3(64f, 14f, 30f));
        }

        // ------------------------------------------------------------ cosmetics room

        private static void BuildCosmeticsRoom(Transform root, Vector3 o)
        {
            Vector3 c = o + new Vector3(-18f, 0f, 6f);
            MenuText(root, "COSMETICS", o + new Vector3(-18f, 3.0f, 13.82f), 0.05f, FaceSouth, new Color(0.25f, 0.2f, 0.05f));

            // The shop screen on the west wall.
            var frame = Part("Screen Frame", root, o + new Vector3(-25.85f, 1.9f, 6f), new Vector3(0.12f, 2.7f, 4.6f), M.Rack, 1f);
            Part("Screen", root, o + new Vector3(-25.78f, 1.9f, 6f), new Vector3(0.06f, 2.5f, 4.4f), Tinted(M.Plastic, new Color(0.04f, 0.07f, 0.09f)), 1f, false);
            var text = MenuText(root, "", o + new Vector3(-25.7f, 1.95f, 6f), 0.034f, FaceEast, new Color(0.55f, 1f, 0.8f));
            var shop = root.gameObject.AddComponent<CosmeticShop>();
            shop.screen = text;
            _shop = shop;
            float y = 0.75f;
            MenuBtn(root, "CATEGORY", o + new Vector3(-25.88f, y, 2.6f), new Vector3(0.2f, 0.5f, 1.5f), FaceEast, MenuButton.Action.ShopCategory, 0.02f).shop = shop;
            MenuBtn(root, "<", o + new Vector3(-25.88f, y, 4.3f), new Vector3(0.2f, 0.5f, 1.2f), FaceEast, MenuButton.Action.ShopPrev, 0.05f).shop = shop;
            MenuBtn(root, ">", o + new Vector3(-25.88f, y, 5.7f), new Vector3(0.2f, 0.5f, 1.2f), FaceEast, MenuButton.Action.ShopNext, 0.05f).shop = shop;
            MenuBtn(root, "BUY / EQUIP", o + new Vector3(-25.88f, y, 7.9f), new Vector3(0.2f, 0.5f, 2.4f), FaceEast, MenuButton.Action.ShopBuy, 0.02f).shop = shop;

            // The mirror on the north wall.
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Mirror";
            quad.transform.SetParent(root, false);
            quad.transform.SetPositionAndRotation(o + new Vector3(-18f, 1.75f, 13.84f), Quaternion.identity);   // a Quad faces -Z, into the room
            quad.transform.localScale = new Vector3(5f, 2.8f, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = M.Mirror;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mirror = quad.AddComponent<MirrorSurface>();
            mirror.surface = mr;
            mirror.mirrorMaterial = M.Mirror;
            mirror.activeDistance = 16f;
            Part("Mirror Frame", root, o + new Vector3(-18f, 3.2f, 13.85f), new Vector3(5.3f, 0.15f, 0.1f), M.Metal, 1f, false);
            Part("Mirror Frame", root, o + new Vector3(-18f, 0.3f, 13.85f), new Vector3(5.3f, 0.15f, 0.1f), M.Metal, 1f, false);
            Part("Mirror Frame", root, o + new Vector3(-20.6f, 1.75f, 13.85f), new Vector3(0.15f, 3f, 0.1f), M.Metal, 1f, false);
            Part("Mirror Frame", root, o + new Vector3(-15.4f, 1.75f, 13.85f), new Vector3(0.15f, 3f, 0.1f), M.Metal, 1f, false);
        }

        // ------------------------------------------------------------ gamemode room

        private static void BuildGamemodeRoom(Transform root, Vector3 o)
        {
            MenuText(root, "GAMEMODES", o + new Vector3(18f, 3.1f, 13.82f), 0.05f, FaceSouth, new Color(0.25f, 0.2f, 0.05f));
            var stone = StoneMat(HazmatModel.CreateMats(M.Suit));
            var mats1 = HazmatModel.CreateMats(M.Suit); StoneMat(mats1);
            var mats2 = HazmatModel.CreateMats(M.Suit); StoneMat(mats2);

            // 1. Regular: the survivor running from the Level 0 monster.
            Part("Pedestal", root, o + new Vector3(14f, 0.25f, 10.8f), new Vector3(3.2f, 0.5f, 6f), M.PoolMarble, 2f);
            var runner = HazmatModel.BuildFigure(root, mats1, 0, HazmatModel.Pose.Run);
            runner.root.name = "Statue: Running";
            runner.root.localScale = Vector3.one * 1.5f;
            runner.root.SetPositionAndRotation(o + new Vector3(14f, 1.55f, 8.6f), Quaternion.Euler(18f, 180f, 0f));
            var chaser = new GameObject("Statue: Bacteria");
            chaser.transform.SetParent(root, false);
            chaser.transform.SetPositionAndRotation(o + new Vector3(14f, 0.5f, 12.2f), Quaternion.Euler(0f, 180f, 0f));
            var bac = chaser.AddComponent<Bacteria>();
            bac.statue = true;
            bac.template = M.Suit;
            MenuText(root, "REGULAR", o + new Vector3(14f, 2.3f, 5.5f), 0.045f, FaceSouth, new Color(0.25f, 0.2f, 0.05f));
            MenuText(root, "the regular backrooms", o + new Vector3(14f, 1.95f, 5.5f), 0.02f, FaceSouth, new Color(0.35f, 0.3f, 0.12f));
            Part("Post", root, o + new Vector3(14f, 0.5f, 5.5f), new Vector3(0.3f, 1.0f, 0.3f), M.Rack, 1f);
            MenuBtn(root, "PLAY", o + new Vector3(14f, 1.3f, 5.5f), new Vector3(1.6f, 0.6f, 0.2f), FaceSouth, MenuButton.Action.PlayRegular, 0.04f);

            // 2. Backrooms with...: the survivor with a gun.
            Part("Pedestal", root, o + new Vector3(22f, 0.25f, 10f), new Vector3(3.2f, 0.5f, 3.4f), M.PoolMarble, 2f);
            var armed = HazmatModel.BuildFigure(root, mats2, 0, HazmatModel.Pose.Gun);
            armed.root.name = "Statue: Gun";
            armed.root.localScale = Vector3.one * 1.5f;
            armed.root.SetPositionAndRotation(o + new Vector3(22f, 1.55f, 10f), Quaternion.Euler(0f, 180f, 0f));
            MenuText(root, "BACKROOMS WITH...", o + new Vector3(22f, 2.3f, 5.5f), 0.04f, FaceSouth, new Color(0.25f, 0.2f, 0.05f));
            MenuText(root, "to the lobby", o + new Vector3(22f, 1.95f, 5.5f), 0.02f, FaceSouth, new Color(0.35f, 0.3f, 0.12f));
            Part("Post", root, o + new Vector3(22f, 0.5f, 5.5f), new Vector3(0.3f, 1.0f, 0.3f), M.Rack, 1f);
            MenuBtn(root, "PLAY", o + new Vector3(22f, 1.3f, 5.5f), new Vector3(1.6f, 0.6f, 0.2f), FaceSouth, MenuButton.Action.OpenLobby, 0.04f);
        }

        private static void FinishMenuRoom(ArmLocomotion loco)
        {
            var cosmetics = loco.GetComponent<AvatarCosmetics>();
            if (_shop != null) _shop.cosmetics = cosmetics;
            foreach (var b in _menuButtons) { b.settings = _gameSettings; if (b.lobby == null) b.lobby = _lobby; }
        }
    }
}
