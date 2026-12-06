using System;
using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// The mouse. Push it with a hand and it slides across the mouse mat, moving the pointer; the little button on its back
    /// clicks. (Slide it toward the monitor to move the pointer up.)
    /// </summary>
    public class MouseProp : MonoBehaviour, IHandPressable
    {
        public RetroComputer computer;
        public Transform deskForward;      // its forward points from the user toward the monitor
        public Vector2 padHalf = new Vector2(0.17f, 0.13f);
        public float gain = 1.4f;

        private Vector3 _home;
        private float _next;

        private void Start() => _home = transform.position;

        public void Press(HandContactEvent e)
        {
            if (computer == null || computer.Current != RetroComputer.State.Desktop || Time.time < _next) return;
            _next = Time.time + 0.04f;
            Vector3 push = -e.normal; push.y = 0f;
            if (push.sqrMagnitude < 0.01f) return;
            push = push.normalized * Mathf.Clamp(e.speed * 0.012f, 0.01f, 0.03f);
            Vector3 f = deskForward.forward, r = deskForward.right;
            Vector3 local = transform.position - _home;
            Vector2 p = new Vector2(Vector3.Dot(local, r), Vector3.Dot(local, f)) + new Vector2(Vector3.Dot(push, r), Vector3.Dot(push, f));
            p.x = Mathf.Clamp(p.x, -padHalf.x, padHalf.x); p.y = Mathf.Clamp(p.y, -padHalf.y, padHalf.y);
            Vector2 delta = p - new Vector2(Vector3.Dot(local, r), Vector3.Dot(local, f));
            transform.position = _home + r * p.x + f * p.y;
            computer.MoveCursor(delta * gain);
        }
    }
}
