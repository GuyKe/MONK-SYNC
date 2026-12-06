using Monk.Avatar;
using Monk.Core;
using Monk.Locomotion;
using Monk.Monsters;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.Game
{
    /// <summary>
    /// "Be the Monster": you become the stalker. You are faster, you can lunge, and a sonar pulse (45 second cooldown)
    /// makes every survivor glow through the walls for a few seconds.
    /// </summary>
    public class PlayerMonster : MonoBehaviour
    {
        public ArmLocomotion locomotion;
        public ApeAvatar avatar;
        public float sonarCooldown = 45f, lunge = 15f, lungeCooldown = 6f;

        public bool Active { get; private set; }
        public float SonarReadyIn => Mathf.Max(0f, _sonarAt - Time.time);

        private MonsterRig _rig;
        private GameObject _root;
        private LocomotionProfile _original, _boosted;
        private float _sonarAt, _lungeAt;
        private bool _aHeld, _bHeld;

        public void Become()
        {
            if (Active) return;
            Active = true;
            avatar.SetVisible(false);
            _root = new GameObject("Monster Self");
            _rig = MonsterModel.Build(_root.transform);
            _rig.root.localScale = Vector3.one * 0.85f;
            foreach (var t in _rig.head.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ApeModel.HiddenLayer;
            foreach (var t in _rig.armUpper) t.gameObject.SetActive(false);
            var cam = locomotion.head.GetComponent<Camera>();
            if (cam != null) cam.cullingMask &= ~(1 << ApeModel.HiddenLayer);

            _original = locomotion.profile;
            _boosted = Instantiate(_original);
            _boosted.jumpMultiplier *= 1.3f;
            _boosted.maxJumpSpeed *= 1.3f;
            _boosted.maxPushSpeed *= 1.2f;
            locomotion.profile = _boosted;
            _sonarAt = Time.time + 5f;
            _lungeAt = Time.time;
        }

        public void Unbecome()
        {
            if (!Active) return;
            Active = false;
            avatar.SetVisible(true);
            if (_root != null) Destroy(_root);
            if (_original != null) locomotion.profile = _original;
        }

        private void LateUpdate()
        {
            if (!Active || _rig == null) return;
            Transform head = locomotion.head;
            Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-3f) fwd = Vector3.forward;
            // the body hangs from your head; its hands are your hands
            _rig.root.position = head.position + Vector3.down * (3.0f * 0.85f - 0.1f) - fwd.normalized * 0.1f;
            _rig.root.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);
            _rig.head.position = head.position;
            _rig.head.rotation = head.rotation;
            for (int s = 0; s < 2; s++)
            {
                var v = s == 0 ? locomotion.leftVisual : locomotion.rightVisual;
                _rig.hand[s].position = v.position;
                _rig.hand[s].rotation = v.rotation * Quaternion.Euler(90f, 0f, 0f);
            }
            MonsterModel.Animate(_rig, Time.time * 2f, 0.2f, 0.2f, Time.time, 1f);
        }

        private void Update()
        {
            if (!Active) return;
            var d = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool a = false, b = false;
            if (d.isValid) { d.TryGetFeatureValue(CommonUsages.primaryButton, out a); d.TryGetFeatureValue(CommonUsages.secondaryButton, out b); }
            if (a && !_aHeld) Sonar();
            if (b && !_bHeld) Lunge();
            _aHeld = a; _bHeld = b;
        }

        private void Sonar()
        {
            if (Time.time < _sonarAt) { GameManager.Instance?.Notify("SONAR IN " + Mathf.CeilToInt(SonarReadyIn)); return; }
            _sonarAt = Time.time + sonarCooldown;
            AudioSource.PlayClipAtPoint(Sfx.Sonar(), locomotion.head.position, 1f);
            Haptics.Both(0.8f, 0.3f);
            foreach (var bot in GameManager.Instance.Bots) if (bot != null && bot.Alive) bot.Highlight(5f);
            GameManager.Instance.Notify("SONAR PING");
        }

        private void Lunge()
        {
            if (Time.time < _lungeAt) return;
            _lungeAt = Time.time + lungeCooldown;
            Vector3 f = locomotion.head.forward;
            f.y = Mathf.Max(f.y, 0f) + 0.25f;
            locomotion.Launch(f.normalized * lunge);
            AudioSource.PlayClipAtPoint(Sfx.Lunge(), locomotion.head.position, 1f);
            Haptics.Both(0.7f, 0.2f);
        }
    }
}
