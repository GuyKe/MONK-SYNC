using System;
using System.Collections.Generic;
using Monk.Core;
using UnityEngine;

namespace Monk.Avatar
{
    public enum CosSlot { Head, Face, Chest, Wrist, Tool }

    public sealed class CosDef
    {
        public string id, name;
        public CosSlot slot;
        public int price, level;
        public Action<Transform> build;
    }

    /// <summary>The cosmetics catalogue. Each item is built from a few low-poly shapes at a socket on the ape.</summary>
    public static class Cosmetics
    {
        public static readonly List<CosDef> All = new List<CosDef>();

        static Cosmetics()
        {
            var sph = Shapes.Sphere(8, 5); var box = Shapes.Box(); var cyl = Shapes.Cylinder(8);
            Material yellow = Mats.Lit(new Color(0.95f, 0.75f, 0.1f), 0.4f, 0f, null, "c_yellow");
            Material red = Mats.Lit(new Color(0.75f, 0.12f, 0.1f), 0.3f, 0f, null, "c_red");
            Material grey = Mats.Lit(new Color(0.3f, 0.32f, 0.34f), 0.5f, 0.6f, null, "c_grey");
            Material black = Mats.Lit(new Color(0.06f, 0.06f, 0.07f), 0.3f, 0f, null, "c_black");
            Material glass = Mats.Lit(new Color(0.5f, 0.85f, 0.95f), 0.9f, 0f, null, "c_glass");
            Material cloth = Mats.Lit(new Color(0.2f, 0.35f, 0.55f), 0.1f, 0f, null, "c_cloth");
            Material lamp = Mats.Emissive(new Color(1f, 0.95f, 0.7f), 2.5f);
            Material green = Mats.Emissive(new Color(0.3f, 1f, 0.5f), 1.5f);

            Add("none_head", "NONE", CosSlot.Head, 0, 1, t => { });
            Add("hardhat", "HARD HAT", CosSlot.Head, 80, 1, t =>
            {
                Shapes.Part(t, sph, yellow, new Vector3(0f, 0.01f, 0f), new Vector3(0.34f, 0.2f, 0.34f));
                Shapes.Part(t, cyl, yellow, new Vector3(0f, -0.04f, 0.03f), new Vector3(0.4f, 0.025f, 0.42f));
            });
            Add("miner", "MINER HELMET", CosSlot.Head, 200, 2, t =>
            {
                Shapes.Part(t, sph, grey, new Vector3(0f, 0.01f, 0f), new Vector3(0.34f, 0.2f, 0.34f));
                Shapes.Part(t, cyl, grey, new Vector3(0f, -0.04f, 0.03f), new Vector3(0.4f, 0.025f, 0.42f));
                Shapes.Part(t, sph, lamp, new Vector3(0f, 0.03f, 0.17f), Vector3.one * 0.07f);
            });
            Add("beanie", "BEANIE", CosSlot.Head, 60, 1, t =>
            {
                Shapes.Part(t, sph, red, new Vector3(0f, 0.0f, 0f), new Vector3(0.33f, 0.22f, 0.33f));
                Shapes.Part(t, sph, red, new Vector3(0f, 0.12f, 0f), Vector3.one * 0.07f);
            });

            Add("none_face", "NONE", CosSlot.Face, 0, 1, t => { });
            Add("goggles", "GOGGLES", CosSlot.Face, 60, 1, t =>
            {
                foreach (float s in new[] { -1f, 1f }) Shapes.Part(t, sph, glass, new Vector3(0.075f * s, 0.05f, -0.03f), new Vector3(0.12f, 0.12f, 0.06f));
                Shapes.Part(t, box, black, new Vector3(0f, 0.05f, -0.03f), new Vector3(0.05f, 0.03f, 0.03f));
            });
            Add("bandana", "BANDANA", CosSlot.Face, 50, 1, t => Shapes.Part(t, sph, cloth, new Vector3(0f, -0.1f, -0.06f), new Vector3(0.24f, 0.12f, 0.16f)));

            Add("none_chest", "NONE", CosSlot.Chest, 0, 1, t => { });
            Add("badge_star", "STAR BADGE", CosSlot.Chest, 40, 1, t => Shapes.Part(t, cyl, yellow, new Vector3(0.12f, 0.08f, 0f), new Vector3(0.08f, 0.01f, 0.08f), new Vector3(90f, 0f, 0f)));
            Add("badge_skull", "SKULL BADGE", CosSlot.Chest, 90, 2, t => { Shapes.Part(t, sph, Mats.Lit(new Color(0.9f, 0.9f, 0.85f), 0.3f, 0f, null, "c_bone"), new Vector3(0.12f, 0.08f, 0f), Vector3.one * 0.07f); });
            Add("walkie", "WALKIE-TALKIE", CosSlot.Chest, 120, 2, t =>
            {
                Shapes.Part(t, box, black, new Vector3(-0.14f, 0.05f, 0f), new Vector3(0.07f, 0.16f, 0.04f));
                Shapes.Part(t, cyl, black, new Vector3(-0.14f, 0.16f, 0f), new Vector3(0.012f, 0.1f, 0.012f));
                Shapes.Part(t, sph, green, new Vector3(-0.14f, 0.1f, 0.025f), Vector3.one * 0.02f);
            });

            Add("none_wrist", "NONE", CosSlot.Wrist, 0, 1, t => { });
            Add("monitor", "WRIST MONITOR", CosSlot.Wrist, 0, 1, t =>
            {
                Shapes.Part(t, box, black, new Vector3(0f, 0.035f, 0f), new Vector3(0.12f, 0.025f, 0.1f));
                Shapes.Part(t, box, green, new Vector3(0f, 0.05f, 0f), new Vector3(0.105f, 0.004f, 0.085f));
            });
            Add("watch", "WATCH", CosSlot.Wrist, 50, 1, t =>
            {
                Shapes.Part(t, cyl, grey, new Vector3(0f, 0.04f, 0f), new Vector3(0.07f, 0.02f, 0.07f));
            });

            Add("none_tool", "NONE", CosSlot.Tool, 0, 1, t => { });
            Add("flashlight", "FLASHLIGHT", CosSlot.Tool, 100, 1, t =>
            {
                Shapes.Part(t, cyl, black, new Vector3(0f, 0.04f, 0.08f), new Vector3(0.05f, 0.14f, 0.05f), new Vector3(90f, 0f, 0f));
                Shapes.Part(t, cyl, lamp, new Vector3(0f, 0.04f, 0.16f), new Vector3(0.06f, 0.01f, 0.06f), new Vector3(90f, 0f, 0f));
            });
        }

        private static void Add(string id, string name, CosSlot slot, int price, int level, Action<Transform> build) =>
            All.Add(new CosDef { id = id, name = name, slot = slot, price = price, level = level, build = build });

        public static List<CosDef> OfSlot(CosSlot s) => All.FindAll(c => c.slot == s);
        public static CosDef Find(string id) => All.Find(c => c.id == id);
        public static string NoneId(CosSlot s) => "none_" + s.ToString().ToLowerInvariant();

        public static bool Owned(CosDef d) => d.price == 0 || Profile.Owns(d.id);
    }

    /// <summary>Builds the equipped cosmetics onto the ape's sockets, and refreshes them when you change something.</summary>
    public class CosmeticLoadout : MonoBehaviour
    {
        public ApeAvatar avatar;
        private readonly Dictionary<CosSlot, GameObject> _spawned = new Dictionary<CosSlot, GameObject>();

        private void Start()
        {
            Profile.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy() => Profile.Changed -= Refresh;

        public Transform SocketFor(ApeRig r, CosSlot s)
        {
            switch (s)
            {
                case CosSlot.Head: return r.socketHead;
                case CosSlot.Face: return r.socketFace;
                case CosSlot.Chest: return r.socketChest;
                case CosSlot.Wrist: return r.socketWristL;
                default: return r.socketWristR;
            }
        }

        /// <summary>Tries an item on without owning or saving it (the wardrobe). The next Refresh puts your real look back.</summary>
        public void Preview(CosDef def)
        {
            if (avatar == null || avatar.Rig == null || def == null) return;
            Build(def.slot, def, false);
        }

        private void Build(CosSlot s, CosDef def, bool light)
        {
            if (_spawned.TryGetValue(s, out var old) && old != null) Destroy(old);
            var host = new GameObject("Cosmetic " + s) { layer = s == CosSlot.Head || s == CosSlot.Face ? ApeModel.HiddenLayer : ApeModel.BodyLayer };
            host.transform.SetParent(SocketFor(avatar.Rig, s), false);
            def?.build(host.transform);
            foreach (var t in host.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = host.layer;
            _spawned[s] = host;
            if (def != null && def.id == "flashlight") AttachLight(host.transform);
            if (def != null && def.id == "monitor") WristMonitorBuilder.Attach(host.transform);
        }

        public void Refresh()
        {
            if (avatar == null || avatar.Rig == null) return;
            foreach (CosSlot s in Enum.GetValues(typeof(CosSlot)))
            {
                string id = Profile.Equipped(s.ToString());
                var def = Cosmetics.Find(id) ?? Cosmetics.Find(Cosmetics.NoneId(s));
                if (def != null && !Cosmetics.Owned(def)) def = Cosmetics.Find(Cosmetics.NoneId(s));
                if (s == CosSlot.Wrist && string.IsNullOrEmpty(id)) def = Cosmetics.Find("monitor");
                Build(s, def, true);
            }
        }

        private static void AttachLight(Transform host)
        {
            var go = new GameObject("Flashlight Beam");
            go.transform.SetParent(host, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0.17f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 55f;
            l.range = 18f;
            l.intensity = 2.5f;
            l.shadows = LightShadows.None;
            go.AddComponent<FlashlightSwitch>();
        }
    }

    public static class WristMonitorBuilder
    {
        public static void Attach(Transform host)
        {
            var go = new GameObject("Wrist Text");
            go.transform.SetParent(host, false);
            go.transform.localPosition = new Vector3(0f, 0.058f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.fontSize = 64; tm.characterSize = 0.0028f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.5f, 1f, 0.6f);
            go.AddComponent<Monk.Game.WristMonitor>().text = tm;
        }
    }

    /// <summary>Toggles the flashlight with the right controller's A button.</summary>
    public class FlashlightSwitch : MonoBehaviour
    {
        private Light _light;
        private bool _held;
        private void Awake() => _light = GetComponent<Light>();
        private void Update()
        {
            var d = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
            bool a = false;
            if (d.isValid) d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out a);
            if (a && !_held) _light.enabled = !_light.enabled;
            _held = a;
        }
    }
}
