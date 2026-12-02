using Monk.Audio;
using Monk.Cosmetics;
using Monk.Gameplay;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private static MainMenu2D _menu;

        /// <summary>The 2D main menu panel (it is moved in front of you, on its own layer, when it opens).</summary>
        private static GameObject BuildMenu2D(out TextMesh message, GameSettings settings)
        {
            var root = new GameObject("Main Menu (2D)").transform;
            root.SetParent(_root, false);
            root.position = Vector3.zero;
            var ink = new Color(0.12f, 0.1f, 0.04f);
            Part("Background", root, new Vector3(0f, 0f, 0.05f), new Vector3(3.4f, 2.3f, 0.04f), Tinted(M.Plastic, new Color(0.1f, 0.11f, 0.12f)), 1f, false);
            MenuText(root, "MONK-SYNC", new Vector3(0f, 0.9f, 0f), 0.075f, new Color(1f, 0.85f, 0.3f));
            MenuText(root, "BACKROOMS WITH A GUN", new Vector3(0f, 0.68f, 0f), 0.03f, new Color(0.85f, 0.88f, 0.9f));
            message = MenuText(root, "", new Vector3(0f, 0.42f, 0f), 0.035f, new Color(1f, 0.3f, 0.25f));

            var unl = MenuBtn(root, "UNLIMITED", new Vector3(-0.85f, -0.05f, 0f), new Vector2(1.5f, 0.7f), MenuButton.Action.StartUnlimited, 0.045f, new Color(0.85f, 0.8f, 0.45f));
            MenuText(root, "infinite ammo and health\n(you still reload)\nplays in Level 0", new Vector3(-0.85f, -0.52f, 0f), 0.017f, new Color(0.85f, 0.88f, 0.9f));
            var sur = MenuBtn(root, "SURVIVAL", new Vector3(0.85f, -0.05f, 0f), new Vector2(1.5f, 0.7f), MenuButton.Action.StartSurvival, 0.045f, new Color(0.7f, 0.8f, 0.85f));
            MenuText(root, "the Poolrooms: find ammo,\nreload, and you can die", new Vector3(0.85f, -0.52f, 0f), 0.017f, new Color(0.85f, 0.88f, 0.9f));
            var vol = MenuBtn(root, "VOLUME", new Vector3(-0.85f, -0.88f, 0f), new Vector2(1.3f, 0.3f), MenuButton.Action.Volume, 0.025f, new Color(0.6f, 0.62f, 0.64f));
            var spd = MenuBtn(root, "SPEED", new Vector3(0.85f, -0.88f, 0f), new Vector2(1.3f, 0.3f), MenuButton.Action.Speed, 0.025f, new Color(0.6f, 0.62f, 0.64f));
            vol.settings = settings; spd.settings = settings;
            MenuText(root, "point with the laser, pull the right trigger.  in game: trigger fire, A next gun, B reload", new Vector3(0f, -1.07f, 0f), 0.012f, new Color(0.6f, 0.62f, 0.64f));
            return root.gameObject;
        }

        private static ArmLocomotion BuildPlayerAndSystems()
        {
            var loco = GymBuilder.BuildPlayer(_root, new Vector3(_l0Start.x, _l0Start.y + 0.1f, _l0Start.z), M);

            var health = loco.gameObject.AddComponent<PlayerHealth>();
            health.locomotion = loco;
            health.startCheckpoint = _l0Start + Vector3.up * 1.3f;
            health.limitToArea = true;
            health.playArea = _l0Bounds;
            health.invincible = true;

            loco.gameObject.AddComponent<HandInteractor>().locomotion = loco;
            var needs = loco.gameObject.AddComponent<PlayerNeeds>();
            needs.health = health;

            var avatar = loco.GetComponent<UpperBodyAvatar>();
            var settings = loco.gameObject.AddComponent<GameSettings>();
            settings.locomotion = loco;
            var gun = loco.gameObject.AddComponent<Gun>();
            gun.avatar = avatar;
            gun.metal = M.Metal;
            loco.gameObject.AddComponent<LaserPointer>().avatar = avatar;

            // Sleeping/fading (and hiding the world while the menu is open) go through a black quad just in front of the eyes.
            var fadeQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(fadeQuad.GetComponent<Collider>());
            fadeQuad.name = "ScreenFade";
            fadeQuad.transform.SetParent(loco.head, false);
            fadeQuad.transform.localPosition = new Vector3(0f, 0f, 0.22f);
            fadeQuad.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            var fr = fadeQuad.GetComponent<MeshRenderer>();
            fr.sharedMaterial = M.FadeBlack;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            loco.gameObject.AddComponent<ScreenFader>().quad = fr;

            var cosmetics = loco.GetComponent<AvatarCosmetics>();
            var menuRoot = BuildMenu2D(out var message, settings);
            var menu = loco.gameObject.AddComponent<MainMenu2D>();
            menu.cam = loco.head.GetComponent<Camera>();
            menu.root = menuRoot;
            menu.message = message;
            _menu = menu;

            var loading = loco.gameObject.AddComponent<LoadingScreen>();
            loading.cam = menu.cam;
            loading.cosmetics = cosmetics;

            var cam = menu.cam;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.farClipPlane = 200f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.52f, 0.47f, 0.27f);
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.74f, 0.69f, 0.46f);
            return loco;
        }

        private static void BuildGameFlow(ArmLocomotion loco)
        {
            var go = new GameObject("Game Flow");
            go.transform.SetParent(_root, false);
            var flow = go.AddComponent<GameFlow>();
            flow.locomotion = loco;
            flow.health = loco.GetComponent<PlayerHealth>();
            flow.cam = loco.head.GetComponent<Camera>();
            flow.menu = _menu;
            flow.shopSpawn = _shopSpawn;
            flow.poolSpawn = _poolSpawn;
            flow.shopSafe = _shopSafe;
            flow.level0Bounds = _l0Bounds;
            flow.poolBounds = _poolBounds;
            flow.level0Monsters = _l0MonsterGroup.gameObject;
            flow.poolMonsters = _poolMonsterGroup.gameObject;
            flow.level0Nav = _l0Nav;
            flow.poolNav = _poolNav;
        }
    }
}
