using System;
using System.Collections.Generic;
using Monk.Core;
using UnityEngine;

namespace Monk.Avatar
{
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
