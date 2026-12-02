using Monk.Locomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.Gameplay
{
    /// <summary>A laser from your right glove for pointing at menu buttons. Pull the right trigger to click.</summary>
    public class LaserPointer : MonoBehaviour
    {
        public UpperBodyAvatar avatar;

        /// <summary>True while a menu or the shop is open: the trigger clicks instead of firing the gun.</summary>
        public static bool Active { get; private set; }

        private LineRenderer _line;
        private MenuButton _hover;
        private bool _held;

        private void Start()
        {
            var go = new GameObject("Laser");
            go.transform.SetParent(transform, false);
            _line = go.AddComponent<LineRenderer>();
            _line.positionCount = 2;
            _line.widthMultiplier = 0.006f;
            _line.material = new Material(Shader.Find("Sprites/Default"));
            _line.startColor = _line.endColor = new Color(1f, 0.25f, 0.2f);
            _line.enabled = false;
        }

        private void Update()
        {
            Active = MainMenu2D.IsOpen || GunShop.PanelOpen;
            if (!Active || avatar == null || avatar.rightGlove == null)
            {
                if (_line != null) _line.enabled = false;
                SetHover(null);
                return;
            }

            Transform g = avatar.rightGlove;
            Vector3 origin = g.position + g.forward * 0.12f;
            Vector3 end = origin + g.forward * 4f;
            MenuButton hit = null;
            if (Physics.Raycast(origin, g.forward, out var h, 6f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                end = h.point;
                hit = h.collider.GetComponentInParent<MenuButton>();
            }
            SetHover(hit);
            _line.gameObject.layer = MainMenu2D.IsOpen ? 29 : 2;
            _line.SetPosition(0, origin);
            _line.SetPosition(1, end);
            _line.enabled = true;

            bool trig = false;
            var dev = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (dev.isValid) dev.TryGetFeatureValue(CommonUsages.triggerButton, out trig);
            if (trig && !_held && _hover != null) _hover.Activate();
            _held = trig;
        }

        private void SetHover(MenuButton b)
        {
            if (b == _hover) return;
            if (_hover != null) _hover.SetHover(false);
            _hover = b;
            if (_hover != null) _hover.SetHover(true);
        }
    }
}
