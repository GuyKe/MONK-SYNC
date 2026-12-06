using UnityEngine;
using UnityEngine.XR;

namespace Monk.Core
{
    public static class Haptics
    {
        public static void Pulse(XRNode node, float amplitude, float seconds)
        {
            var d = InputDevices.GetDeviceAtXRNode(node);
            if (d.isValid) d.SendHapticImpulse(0, Mathf.Clamp01(amplitude), seconds);
        }
        public static void Both(float amplitude, float seconds) { Pulse(XRNode.LeftHand, amplitude, seconds); Pulse(XRNode.RightHand, amplitude, seconds); }
    }
}
