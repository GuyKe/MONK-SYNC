using System.Collections;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>
    /// The 2D main menu: a flat panel on a plain background that you point at with the laser. Shown when the game starts
    /// and again after you die in survival. The game is paused while it is open.
    /// </summary>
    public class MainMenu2D : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        public Camera cam;
        public GameObject root;
        public TextMesh message;

        private int _oldMask;
        private CameraClearFlags _oldFlags;
        private Color _oldBg;

        private IEnumerator Start()
        {
            root.SetActive(false);
            for (int i = 0; i < 4; i++) yield return null;
            while (LoadingScreen.Active) yield return null;
            Open(null);
        }

        private void OnDestroy() { if (IsOpen) { IsOpen = false; Time.timeScale = 1f; } }

        public void Open(string note)
        {
            if (IsOpen) return;
            IsOpen = true;
            _oldMask = cam.cullingMask; _oldFlags = cam.clearFlags; _oldBg = cam.backgroundColor;
            cam.cullingMask = 1 << 29;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.055f, 0.06f);

            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-3f) fwd = Vector3.forward;
            fwd.Normalize();
            root.transform.SetPositionAndRotation(cam.transform.position + fwd * 1.9f, Quaternion.LookRotation(fwd));
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 29;
            if (message != null) message.text = note ?? "";
            root.SetActive(true);
            Time.timeScale = 0f;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Time.timeScale = 1f;
            root.SetActive(false);
            cam.cullingMask = _oldMask; cam.clearFlags = _oldFlags; cam.backgroundColor = _oldBg;
        }
    }
}
