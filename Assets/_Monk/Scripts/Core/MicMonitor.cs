using UnityEngine;

namespace Monk.Core
{
    /// <summary>
    /// Live microphone volume. When you talk or scream loudly the noise carries and nearby monsters hear it
    /// (proximity chat for other players comes later; the monsters already listen).
    /// </summary>
    public class MicMonitor : MonoBehaviour
    {
        public Transform head;
        [Tooltip("Level (0..1) above which your voice counts as a noise.")]
        public float threshold = 0.18f;
        public float sensitivity = 1f;

        public float Level { get; private set; }
        public bool Available { get; private set; }

        private AudioClip _clip;
        private string _device;
        private const int Window = 512;
        private readonly float[] _buf = new float[Window];
        private float _next;

        private void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
            if (Microphone.devices == null || Microphone.devices.Length == 0) return;
            _device = Microphone.devices[0];
            _clip = Microphone.Start(_device, true, 1, 16000);
            Available = _clip != null;
        }

        private void OnDestroy() { if (_clip != null) Microphone.End(_device); }

        private void Update()
        {
            if (!GameSettings.VoiceChat) { Level = 0f; return; }
            if (!Available || _clip == null) return;
            int pos = Microphone.GetPosition(_device) - Window;
            if (pos < 0) return;
            _clip.GetData(_buf, pos);
            float sum = 0f;
            for (int i = 0; i < Window; i++) sum += _buf[i] * _buf[i];
            float rms = Mathf.Sqrt(sum / Window) * sensitivity * 4f;
            Level = Mathf.Lerp(Level, Mathf.Clamp01(rms), 0.5f);
            if (Level > threshold && Time.time >= _next && head != null)
            {
                _next = Time.time + 0.35f;
                Noise.Emit(head.position, Level, NoiseKind.Voice);
            }
        }
    }
}
