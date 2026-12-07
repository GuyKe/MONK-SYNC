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
            if (cam == null) cam = locomotion.head.GetComponentInChildren<Camera>();
            if (cam == null) cam = Camera.main;
            _eyes = cam;
            if (cam != null) cam.cullingMask &= ~(1 << ApeModel.HiddenLayer);
            // belt and braces: the head mesh is also switched off just for the frames your own eyes render, so it never shows in your view
            // (whatever the camera's layer mask) but still shows in the mirror and to everyone else
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += OnCameraRender;
            Rig.headRoot.SetParent(locomotion.head, false);
            Rig.headRoot.localPosition = new Vector3(0f, 0f, -0.03f);
            Rig.headRoot.localRotation = Quaternion.identity;
            foreach (var v in new[] { locomotion.leftVisual, locomotion.rightVisual })
                if (v != null && v.TryGetComponent<Renderer>(out var r)) r.enabled = false;
            Rig.headRoot.gameObject.AddComponent<EyeShine>().lenses = Rig.eyeLenses;
            Profile.Changed += OnProfile;
        }

        private Camera _eyes;

        private void OnCameraRender(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam)
        {
            if (Rig == null || Rig.headRenderers == null) return;
            bool mine = cam == _eyes || (_eyes == null && cam == Camera.main);
            foreach (var r in Rig.headRenderers) if (r != null) r.enabled = !mine;
        }

        private void OnDestroy()
        {
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= OnCameraRender;
            Profile.Changed -= OnProfile;
            if (_container != null) Destroy(_container);
        }
        private void OnProfile()
        {
            if (Materials == null) return;
            Materials.SetFur(Profile.Fur);
            if (!Profile.FurIsSpecial)
            {
                Materials.fur.DisableKeyword("_EMISSION");
                Materials.fur.SetColor("_EmissionColor", Color.black);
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

        private MicMonitor _mic;
        private Quaternion _yawSmooth = Quaternion.identity;
        private Vector3 _bodyPos, _bodyVel;
        private bool _ikInit;
        private Vector3 _hintL = new Vector3(-0.4f, -1f, -0.5f), _hintR = new Vector3(0.4f, -1f, -0.5f);
        private float _jaw;

        private void LateUpdate()
        {
            FurEffects();
            if (Rig == null || locomotion == null || locomotion.head == null) return;
            if (_mic == null) _mic = GetComponent<MicMonitor>();
            Transform head = locomotion.head;
            float dt = Time.deltaTime;
            Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.ProjectOnPlane(head.up, Vector3.up);
            Quaternion headYaw = Quaternion.LookRotation(fwd.normalized, Vector3.up);

            // IK, smoothed: the chest turns toward where your head and your hands are pointing, a little behind them, and follows your head softly
            Vector3 hl = locomotion.leftVisual.position, hr = locomotion.rightVisual.position;
            Vector3 toHands = Vector3.ProjectOnPlane((hl + hr) * 0.5f - head.position, Vector3.up);
            Quaternion targetYaw = headYaw;
            if (toHands.sqrMagnitude > 0.04f && Vector3.Dot(toHands.normalized, fwd.normalized) > 0.2f)
                targetYaw = Quaternion.Slerp(headYaw, Quaternion.LookRotation(toHands.normalized, Vector3.up), 0.3f);
            if (!_ikInit) { _yawSmooth = targetYaw; _ikInit = true; }
            _yawSmooth = Quaternion.Slerp(_yawSmooth, targetYaw, 1f - Mathf.Exp(-9f * dt));
            Quaternion yaw = Rig.upright ? headYaw : _yawSmooth;      // the imported body turns exactly with the head, so the head never lags behind the headset

            // The torso tilts with your head pitch and leans into the way you are moving.
            Vector3 v = Quaternion.Inverse(yaw) * locomotion.Velocity;
            float pitch = Mathf.Clamp(Vector3.SignedAngle(Vector3.ProjectOnPlane(head.forward, head.right), fwd.normalized, head.right) * -0.35f, -25f, 35f);
            Quaternion target = Quaternion.Euler(pitch + 12f + Mathf.Clamp(v.z * 2.5f, -25f, 30f), 0f, Mathf.Clamp(-v.x * 2.5f, -20f, 20f));      // +12: the hunch
            if (Rig.upright) { target = Quaternion.identity; _tilt = target; }
            _tilt = Quaternion.Slerp(_tilt, target, 1f - Mathf.Exp(-10f * dt));

            Transform b = Rig.bodyRoot;
            b.rotation = yaw * _tilt;
            // hang the body from the neck: the top of the chest sits just under the head however the torso tilts, so the head never sinks into it
            Vector3 neckTarget = head.position + yaw * Rig.neckOffset;
            Vector3 wantPos = neckTarget - b.rotation * new Vector3(0f, 0.3f, -0.02f);
            _bodyPos = _ikInit && (_bodyPos - wantPos).sqrMagnitude < 4f ? Vector3.SmoothDamp(_bodyPos, wantPos, ref _bodyVel, 0.04f) : wantPos;
            if (Rig.upright) _bodyPos = wantPos;
            b.position = _bodyPos;
            if (Rig.headBone != null) Rig.headBone.rotation = head.rotation * Rig.headBoneOffset;      // the model's head turns and nods with yours; the body stays upright
            if (Rig.eyeMarker != null) { _bodyPos += head.position - Rig.eyeMarker.position; b.position = _bodyPos; }      // pin the model's eyes exactly on the headset

            Vector3 sl = b.TransformPoint(Rig.shoulderL), sr = b.TransformPoint(Rig.shoulderR);
            _hintL = Vector3.Lerp(_hintL, b.rotation * new Vector3(-0.4f, -1f, -0.5f), 1f - Mathf.Exp(-12f * dt));
            _hintR = Vector3.Lerp(_hintR, b.rotation * new Vector3(0.4f, -1f, -0.5f), 1f - Mathf.Exp(-12f * dt));
            Rig.armL.handRot = locomotion.leftVisual.rotation; Rig.armR.handRot = locomotion.rightVisual.rotation;
            Rig.armL.Pose(sl, hl, _hintL);
            Rig.armR.Pose(sr, hr, _hintR);
            if (IsArmLost(HandSide.Left)) CutArm(0, Rig.armL, sl, hl);
            if (IsArmLost(HandSide.Right)) CutArm(1, Rig.armR, sr, hr);
            Rig.handL.SetPositionAndRotation(hl, locomotion.leftVisual.rotation);
            Rig.handR.SetPositionAndRotation(hr, locomotion.rightVisual.rotation);

            // the jaw flaps open and shut as you speak
            if (Rig.jaw != null)
            {
                float lvl = _mic != null ? Mathf.InverseLerp(0.06f, 0.4f, _mic.Level) : 0f;
                float flap = lvl * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 13f)));
                _jaw = Mathf.Lerp(_jaw, flap, 1f - Mathf.Exp(-25f * dt));
                Rig.jaw.localRotation = Quaternion.Euler(_jaw * 32f, 0f, 0f);
            }
        }

        private void CutArm(int i, ArmRig arm, Vector3 shoulder, Vector3 hand)
        {
            arm.Truncate(shoulder, hand, _keep[i], out Vector3 cut, out Vector3 dir, out float width);
            if (_stump[i] != null) { _stump[i].SetPositionAndRotation(cut, Quaternion.LookRotation(dir)); _stump[i].localScale = Vector3.one * (width / 0.2f); }
        }
    }
}
