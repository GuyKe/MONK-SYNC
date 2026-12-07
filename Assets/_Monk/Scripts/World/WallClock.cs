using Monk.Core;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A clock stuck at 3:33 whose second hand ticks backward.</summary>
    public class WallClock : MonoBehaviour
    {
        public Transform hourHand, minuteHand, secondHand;
        private float _next;
        private int _sec = 0;
        private AudioSource _a;

        private void Start()
        {
            if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0f, 0f, -(3f * 30f + 33f * 0.5f));
            if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, -(33f * 6f));
            _a = gameObject.AddComponent<AudioSource>();
            _a.clip = Sfx.Tick(); _a.spatialBlend = 1f; _a.minDistance = 1f; _a.maxDistance = 9f; _a.volume = 0.35f; _a.rolloffMode = AudioRolloffMode.Linear;
        }

        private void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + 1f;
            _sec = (_sec + 59) % 60;                      // backward
            if (secondHand != null) secondHand.localRotation = Quaternion.Euler(0f, 0f, -_sec * 6f);
            if (_a != null) { _a.pitch = 0.85f; _a.Play(); }
        }
    }
}
