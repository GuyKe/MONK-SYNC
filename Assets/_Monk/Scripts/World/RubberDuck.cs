using Monk.Core;
using Monk.Game;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.World
{
    /// <summary>The Emergency Rubber Duck: squeeze it (hand close, trigger held) and it lets out a loud squeak, which monsters hear.</summary>
    public class RubberDuck : MonoBehaviour
    {
        public float reach = 0.3f;
        private float _next, _squash;
        private Vector3 _scale;
        private AudioClip _clip;

        private void Start() { _scale = transform.localScale; _clip = Sfx.Squeak(); }

        private void Update()
        {
            _squash = Mathf.MoveTowards(_squash, 0f, Time.deltaTime * 4f);
            transform.localScale = new Vector3(_scale.x * (1f + 0.3f * _squash), _scale.y * (1f - 0.35f * _squash), _scale.z * (1f + 0.3f * _squash));
            var gm = GameManager.Instance;
            if (gm == null || Time.time < _next) return;
            foreach (var side in new[] { XRNode.LeftHand, XRNode.RightHand })
            {
                Transform hand = side == XRNode.LeftHand ? gm.locomotion.leftVisual : gm.locomotion.rightVisual;
                if (hand == null || Vector3.Distance(hand.position, transform.position) > reach) continue;
                var d = InputDevices.GetDeviceAtXRNode(side);
                if (!d.isValid || !d.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed) || !pressed) continue;
                _next = Time.time + 0.45f; _squash = 1f;
                AudioSource.PlayClipAtPoint(_clip, transform.position, 1f);
                Noise.Emit(transform.position, 1f, NoiseKind.Other);
                Haptics.Pulse(side, 0.6f, 0.1f);
                break;
            }
        }
    }
}
