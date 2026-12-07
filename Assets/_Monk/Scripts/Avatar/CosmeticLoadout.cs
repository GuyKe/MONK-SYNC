using System;
using System.Collections.Generic;
using Monk.Core;
using UnityEngine;

namespace Monk.Avatar
{
    /// <summary>Builds the equipped cosmetics onto the ape's sockets, and refreshes them when you change something.</summary>
    public class CosmeticLoadout : MonoBehaviour
    {
        public ApeAvatar avatar;
        private readonly Dictionary<CosSlot, GameObject> _spawned = new Dictionary<CosSlot, GameObject>();
        private readonly Dictionary<CosSlot, GameObject> _extra = new Dictionary<CosSlot, GameObject>();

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
                case CosSlot.Torso: return r.socketTorso;
                case CosSlot.Fingers: return r.socketFingerL;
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
            if (_extra.TryGetValue(s, out var oldExtra) && oldExtra != null) Destroy(oldExtra);
            _extra.Remove(s);
            if (s == CosSlot.Fingers && def != null)
            {
                // tiny cones on the index fingertips of both hands
                var hostR = new GameObject("Cosmetic Fingers R") { layer = ApeModel.BodyLayer };
                hostR.transform.SetParent(avatar.Rig.socketFingerR, false);
                def.build(hostR.transform);
                foreach (var t in hostR.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ApeModel.BodyLayer;
                _extra[s] = hostR;
            }
            var host = new GameObject("Cosmetic " + s) { layer = s == CosSlot.Head || s == CosSlot.Face ? ApeModel.HiddenLayer : ApeModel.BodyLayer };
            host.transform.SetParent(SocketFor(avatar.Rig, s), false);
            def?.build(host.transform);
            foreach (var t in host.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = host.layer;
            _spawned[s] = host;
            if (def != null && def.id == "flashlight") AttachLight(host.transform, new Vector3(0f, 0.04f, 0.17f), false);
            if (def != null && def.id == "chestlight") AttachLight(host.transform, new Vector3(0f, 0.02f, 0.09f), true);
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

        private static void AttachLight(Transform host, Vector3 pos, bool flicker)
        {
            var go = new GameObject("Flashlight Beam");
            go.transform.SetParent(host, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 55f;
            l.range = 18f;
            l.intensity = 2.5f;
            l.shadows = LightShadows.None;
            go.AddComponent<FlashlightSwitch>();
            if (flicker) go.AddComponent<FlashlightFlicker>();
        }
    }
}
