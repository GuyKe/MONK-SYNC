using System;
using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The click button on the mouse.</summary>
    public class MouseButton : MonoBehaviour, IHandPressable
    {
        public RetroComputer computer;
        private float _next;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.25f;
            transform.localScale = new Vector3(1f, 0.6f, 1f);
            Invoke(nameof(Reset), 0.08f);
            computer?.Click();
        }
        private void Reset() => transform.localScale = Vector3.one;
    }
}
