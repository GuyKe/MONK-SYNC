using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A physical push-button you touch with a hand.</summary>
    public class Pad : MonoBehaviour, IHandPressable
    {
        public Action onPress;
        private float _next;
        private Vector3 _home;
        private void Awake() => _home = transform.position;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.35f;
            AudioSource.PlayClipAtPoint(Sfx.Click(), transform.position, 0.8f);
            Haptics.Pulse(e.side == HandSide.Left ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand, 0.4f, 0.05f);
            onPress?.Invoke();
        }
    }
}
