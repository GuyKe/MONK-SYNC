using Monk.Core;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.Avatar
{
    /// <summary>
    /// Your body: the ape, driven by the VR head and the (surface-pinned) virtual hands. The head and hands move the
    /// torso, which tilts with your head and leans into your momentum. There are no legs.
    /// </summary>
    public class ApeAvatar : MonoBehaviour
    {
        public ArmLocomotion locomotion;

        public ApeMaterials Materials { get; private set; }
        public ApeRig Rig { get; private set; }
        public Transform BodyRoot => Rig.bodyRoot;
        public Transform HandL => Rig.handL;
        public Transform HandR => Rig.handR;

        private Quaternion _tilt = Quaternion.identity;
        private readonly float[] _keep = { 1f, 1f };            // how much of each arm is left (1 = all of it)
        private readonly Transform[] _stump = new Transform[2];
        private GameObject _container;

        private void Awake()
        {
            Materials = ApeMaterials.Create(Profile.Fur);
            _container = new GameObject("Ape Avatar");
            Rig = ApeModel.Build(_container.transform, Materials);
        }

        private void Start()
        {
            var cam = locomotion.head.GetComponent<Camera>();
            if (cam != null) cam.cullingMask &= ~(1 << ApeModel.HiddenLayer);
            Rig.headRoot.SetParent(locomotion.head, false);
            Rig.headRoot.localPosition = new Vector3(0f, 0f, -0.03f);
            Rig.headRoot.localRotation = Quaternion.identity;
            foreach (var v in new[] { locomotion.leftVisual, locomotion.rightVisual })
                if (v != null && v.TryGetComponent<Renderer>(out var r)) r.enabled = false;
            Profile.Changed += OnProfile;
        }

        private void OnDestroy() { Profile.Changed -= OnProfile; if (_container != null) Destroy(_container); }
        private void OnProfile()
        {
            if (Materials == null) return;
            Materials.SetFur(Profile.Fur);
            if (!Profile.FurIsSpecial)
            {
                Materials.fur.DisableKeyword("_EMISSION");
                if (Materials.fur.HasProperty("_Metallic")) { Materials.fur.SetFloat("_Metallic", 0f); Materials.fur.SetFloat("_Smoothness", 0.12f); }
            }
        }

        public bool IsArmLost(HandSide s) => _keep[(int)s] < 1f;
        public bool BothArmsLost => IsArmLost(HandSide.Left) && IsArmLost(HandSide.Right);

        /// <summary>The arm is crushed off at 'keep' (fraction of its length that remains): what is left ends in a bleeding stump, and the hand is useless.</summary>
        public void LoseArm(HandSide side, float keep)
        {
            int i = (int)side;
            if (IsArmLost(side)) return;
            _keep[i] = Mathf.Clamp(keep, 0.05f, 0.97f);
            (side == HandSide.Left ? Rig.handL : Rig.handR).gameObject.SetActive(false);
            if (_stump[i] == null) _stump[i] = Gore.MakeStump(_container.transform);
            _stump[i].gameObject.SetActive(true);
            if (locomotion != null) locomotion.SetHandDisabled(side, true);
        }

        /// <summary>Arms grow back (when you respawn).</summary>
        public void HealArms()
        {
            for (int i = 0; i < 2; i++)
            {
                if (!IsArmLost((HandSide)i)) continue;
                _keep[i] = 1f;
                (i == 0 ? Rig.handL : Rig.handR).gameObject.SetActive(true);
                if (_stump[i] != null) _stump[i].gameObject.SetActive(false);
                (i == 0 ? Rig.armL : Rig.armR).RestoreElbow();
                if (locomotion != null) locomotion.SetHandDisabled((HandSide)i, false);
            }
        }

        public void SetVisible(bool on) { if (_container != null) _container.SetActive(on); if (Rig != null) Rig.headRoot.gameObject.SetActive(on); }

        private void FurEffects()
        {
            if (Materials == null || !Profile.FurIsSpecial) return;
            int i = Profile.FurIndex;
            var fur = Materials.fur;
            fur.EnableKeyword("_EMISSION");
            switch (i)
            {
                case 8: { var c = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.15f, 1f), 0.75f, 0.9f); Materials.SetFur(c); fur.SetColor("_EmissionColor", c * 0.5f); break; }
                case 9: { float k = 0.8f + 0.5f * Mathf.Sin(Time.time * 2.5f); fur.SetColor("_EmissionColor", Profile.Fur * k * 1.6f); break; }
                case 10: if (fur.HasProperty("_Metallic")) { fur.SetFloat("_Metallic", 0.9f); fur.SetFloat("_Smoothness", 0.7f); } fur.SetColor("_EmissionColor", Profile.Fur * 0.25f); break;
                default: fur.SetColor("_EmissionColor", new Color(0.3f, 0.1f, 0.6f) * (0.15f + 0.1f * Mathf.Sin(Time.time * 3f))); break;
            }
        }

        private void LateUpdate()
        {
            FurEffects();
            if (Rig == null || locomotion == null || locomotion.head == null) return;
            Transform head = locomotion.head;
            Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.ProjectOnPlane(head.up, Vector3.up);
            Quaternion yaw = Quaternion.LookRotation(fwd.normalized, Vector3.up);

            // The torso tilts with your head pitch and leans into the way you are moving.
            Vector3 v = Quaternion.Inverse(yaw) * locomotion.Velocity;
            float pitch = Mathf.Clamp(Vector3.SignedAngle(Vector3.ProjectOnPlane(head.forward, head.right), fwd.normalized, head.right) * -0.35f, -25f, 35f);
            Quaternion target = Quaternion.Euler(pitch + Mathf.Clamp(v.z * 2.5f, -25f, 30f), 0f, Mathf.Clamp(-v.x * 2.5f, -20f, 20f));
            _tilt = Quaternion.Slerp(_tilt, target, 1f - Mathf.Exp(-10f * Time.deltaTime));

            Transform b = Rig.bodyRoot;
            b.rotation = yaw * _tilt;
            b.position = head.position + yaw * new Vector3(0f, -0.33f, -0.07f);

            Vector3 sl = b.TransformPoint(Rig.shoulderL), sr = b.TransformPoint(Rig.shoulderR);
            Vector3 hl = locomotion.leftVisual.position, hr = locomotion.rightVisual.position;
            Rig.armL.Pose(sl, hl, b.rotation * new Vector3(-0.4f, -1f, -0.5f));
            Rig.armR.Pose(sr, hr, b.rotation * new Vector3(0.4f, -1f, -0.5f));
            if (IsArmLost(HandSide.Left)) CutArm(0, Rig.armL, sl, hl);
            if (IsArmLost(HandSide.Right)) CutArm(1, Rig.armR, sr, hr);
            Rig.handL.SetPositionAndRotation(hl, locomotion.leftVisual.rotation);
            Rig.handR.SetPositionAndRotation(hr, locomotion.rightVisual.rotation);
        }

        private void CutArm(int i, ArmRig arm, Vector3 shoulder, Vector3 hand)
        {
            arm.Truncate(shoulder, hand, _keep[i], out Vector3 cut, out Vector3 dir, out float width);
            if (_stump[i] != null) { _stump[i].SetPositionAndRotation(cut, Quaternion.LookRotation(dir)); _stump[i].localScale = Vector3.one * (width / 0.2f); }
        }
    }
}
