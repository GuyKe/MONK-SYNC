using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using Monk.Monsters;
using Monk.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private const int IgnoreRaycastLayer = 2;

        private static LocomotionProfile LoadOrCreateProfile()
        {
            const string path = "Assets/_Monk/LocomotionProfile.asset";
            var p = AssetDatabase.LoadAssetAtPath<LocomotionProfile>(path);
            if (p == null) { p = ScriptableObject.CreateInstance<LocomotionProfile>(); AssetDatabase.CreateAsset(p, path); AssetDatabase.SaveAssets(); }
            return p;
        }

        private static Transform MakeHand(string name, Transform parent, XRNode node)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<XRNodePoseDriver>().node = node;
            return go.transform;
        }

        private static Transform MakeVisual(string name, Transform parent, float radius)
        {
            var go = new GameObject(name) { layer = IgnoreRaycastLayer };
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>The ape player rig (Gorilla Tag-style arm locomotion) and every system that hangs off it.</summary>
        private static void BuildPlayerAndSystems()
        {
            var profile = LoadOrCreateProfile();
            var rig = new GameObject("PlayerRig");
            rig.transform.SetParent(_root, false);
            rig.transform.position = _hubSpawn.position + Vector3.up * 0.1f;

            var head = new GameObject("Head");
            head.transform.SetParent(rig.transform, false);
            var cam = head.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 600f;
            cam.clearFlags = CameraClearFlags.Skybox;
            head.tag = "MainCamera";
            head.AddComponent<AudioListener>();
            head.AddComponent<XRNodePoseDriver>().node = XRNode.CenterEye;

            var left = MakeHand("LeftHand", rig.transform, XRNode.LeftHand);
            var right = MakeHand("RightHand", rig.transform, XRNode.RightHand);
            var leftVis = MakeVisual("LeftHandVisual", _root, profile.handRadius);
            var rightVis = MakeVisual("RightHandVisual", _root, profile.handRadius);

            var body = new GameObject("BodyCollider") { layer = IgnoreRaycastLayer };
            body.transform.SetParent(rig.transform, false);
            var sphere = body.AddComponent<SphereCollider>();
            sphere.radius = profile.bodyRadius;

            var loco = rig.AddComponent<ArmLocomotion>();
            loco.profile = profile; loco.head = head.transform; loco.leftController = left; loco.rightController = right;
            loco.leftVisual = leftVis; loco.rightVisual = rightVis; loco.bodyCollider = sphere;
            rig.AddComponent<ArmSpanCalibrator>().locomotion = loco;

            // the ape
            var avatar = rig.AddComponent<ApeAvatar>();
            avatar.locomotion = loco;
            var loadout = rig.AddComponent<CosmeticLoadout>();
            loadout.avatar = avatar;
            rig.AddComponent<HandInteractor>().locomotion = loco;
            var inv = rig.AddComponent<Inventory>();
            inv.avatar = avatar;
            var mic = rig.AddComponent<MicMonitor>();
            mic.head = head.transform;
            mic.sensitivity = ComfortSettings.MicSensitivity;
            rig.AddComponent<TurnController>().locomotion = loco;
            rig.AddComponent<BoundaryWarning>().head = head.transform;

            // fades
            var fadeQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(fadeQuad.GetComponent<Collider>());
            fadeQuad.name = "ScreenFade";
            fadeQuad.transform.SetParent(head.transform, false);
            fadeQuad.transform.localPosition = new Vector3(0f, 0f, 0.22f);
            fadeQuad.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            var fr = fadeQuad.GetComponent<MeshRenderer>();
            fr.sharedMaterial = A.Fade;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var fade = rig.AddComponent<ScreenFade>();
            fade.quad = fr;

            // the game
            var gm = rig.AddComponent<GameManager>();
            gm.locomotion = loco; gm.avatar = avatar; gm.fade = fade;
            gm.hubSpawn = _hubSpawn; gm.baseSpawn = _baseSpawn; gm.abyssSpawn = _abyssSpawn; gm.minesSpawn = _minesSpawn;
            gm.baseNav = _base.nav; gm.minesNav = _mines.nav;
            gm.sonarMaterial = A.Sonar;
            gm.hubKillY = _hubY - 18f;
            var pm = rig.AddComponent<PlayerMonster>();
            pm.locomotion = loco; pm.avatar = avatar;

            var zd = rig.AddComponent<ZoneDriver>();
            zd.head = head.transform; zd.sun = _sun;

            // what is switched on near you
            _base.culler.target = head.transform; _base.culler.radius = 60f;
            _mines.culler.target = head.transform; _mines.culler.radius = 55f;

            if (_wardrobe != null) _wardrobe.loadout = loadout;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.62f, 0.78f, 0.7f);
            RenderSettings.fogDensity = 0.004f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.56f);
        }
    }
}
