using System;
using Monk.Core;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A chunky breaker-box lever. Slap it to throw it to the next position.</summary>
    public class Lever : MonoBehaviour, IHandPressable
    {
        public Transform handle;
        public int states = 2;
        public float[] angles = { -35f, 35f };
        public Func<int> read;                // current value (from the settings)
        public Action<int> onChange;
        private int _value;
        private float _angle, _next;

        public void Init(int value) { _value = value; _angle = angles[Mathf.Clamp(value, 0, angles.Length - 1)]; Apply(); }

        public void Press(HandContactEvent e)
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.4f;
            _value = (_value + 1) % states;
            AudioSource.PlayClipAtPoint(Sfx.Clank(), transform.position, 0.8f);
            Haptics.Pulse(e.side == HandSide.Left ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand, 0.7f, 0.08f);
            onChange?.Invoke(_value);
        }

        private void Update()
        {
            float target = angles[Mathf.Clamp(_value, 0, angles.Length - 1)];
            _angle = Mathf.MoveTowards(_angle, target, 400f * Time.deltaTime);
            Apply();
        }

        private void Apply() { if (handle != null) handle.localRotation = Quaternion.Euler(_angle, 0f, 0f); }
    }
}
