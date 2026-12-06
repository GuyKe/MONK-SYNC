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

        /// <summary>The ape player rig (Gorilla Tag-style arm locomotion) and every system that hangs off it.</summary>
        private static void BuildPlayerAndSystems()
        {
            var profile = LoadOrCreateProfile();
            var rig = new GameObject("PlayerRig");
            rig.transform.SetParent(_root, false);
            rig.transform.position = _outpostSpawn.position + Vector3.up * 0.1f;

            var head = new GameObject("Head");
            head.transform.SetParent(rig.transform, false);
            var cam = head.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.Skybox;
            head.tag = "MainCamera";
            head.AddComponent<AudioListener>();
            head.AddComponent<XRNodePoseDriver>().node = XRNode.CenterEye;

            var left = MakeHand("LeftHand", rig.transform, XRNode.LeftHand);
            var right = MakeHand("RightHand", rig.transform, XRNode.RightHand);
            var leftVis = new GameObject("LeftHandVisual") { layer = IgnoreRaycastLayer }.transform;
            var rightVis = new GameObject("RightHandVisual") { layer = IgnoreRaycastLayer }.transform;
            leftVis.SetParent(_root, false); rightVis.SetParent(_root, false);

            var body = new GameObject("BodyCollider") { layer = IgnoreRaycastLayer };
            body.transform.SetParent(rig.transform, false);
            var sphere = body.AddComponent<SphereCollider>();
            sphere.radius = profile.bodyRadius;

            var loco = rig.AddComponent<ArmLocomotion>();
            loco.profile = profile; loco.head = head.transform; loco.leftController = left; loco.rightController = right;
            loco.leftVisual = leftVis; loco.rightVisual = rightVis; loco.bodyCollider = sphere;
            rig.AddComponent<ArmSpanCalibrator>().locomotion = loco;

            var avatar = rig.AddComponent<ApeAvatar>();
            avatar.locomotion = loco;
            var loadout = rig.AddComponent<CosmeticLoadout>();
            loadout.avatar = avatar;
            rig.AddComponent<HandInteractor>().locomotion = loco;
            rig.AddComponent<HandSlapAudio>().locomotion = loco;
            var inv = rig.AddComponent<Inventory>();
            inv.avatar = avatar;
            var mic = rig.AddComponent<MicMonitor>();
            mic.head = head.transform;
            mic.sensitivity = ComfortSettings.MicSensitivity;
            rig.AddComponent<TurnController>().locomotion = loco;
            rig.AddComponent<BoundaryWarning>().head = head.transform;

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

            var gm = rig.AddComponent<GameManager>();
            gm.locomotion = loco; gm.avatar = avatar; gm.fade = fade;
            gm.outpostSpawn = _outpostSpawn; gm.atriumSpawn = _atriumSpawn; gm.labsSpawn = _labsSpawn; gm.coolingSpawn = _coolingSpawn; gm.excavationSpawn = _excSpawn;
            gm.labsNav = _labs.nav; gm.excavationNav = _exc.nav;
            gm.sonarMaterial = A.Sonar;
            gm.outpostKillY = OutY - 20f;
            var pm = rig.AddComponent<PlayerMonster>();
            pm.locomotion = loco; pm.avatar = avatar;
            rig.AddComponent<LootSpawner>();
            rig.AddComponent<ThreatFeedback>().head = head.transform;
            rig.AddComponent<AmbientEvents>().head = head.transform;

            var zd = rig.AddComponent<ZoneDriver>();
            zd.head = head.transform; zd.sun = _sun;

            _labs.culler.target = head.transform; _labs.culler.radius = 60f;
            _vents.culler.target = head.transform; _vents.culler.radius = 45f;
            _exc.culler.target = head.transform; _exc.culler.radius = 55f;
            if (_wardrobe != null) _wardrobe.loadout = loadout;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.7f, 0.75f, 0.66f);
            RenderSettings.fogDensity = 0.003f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.38f);

            // every monster hunts the player; the base climate for the zone blends in at runtime
            foreach (var m in _allMonsters) { }
        }
    }
}
