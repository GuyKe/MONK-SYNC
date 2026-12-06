using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.Monsters
{
    /// <summary>
    /// A metal platform that physically tilts and sinks two seconds after you put a hand on it, then slowly floats back.
    /// </summary>
    public class SinkingPlatform : MonoBehaviour, IHandPressable
    {
        public float delay = 1.5f, sinkDepth = 4f, tiltDegrees = 16f, recoverAfter = 12f;

        private Vector3 _home;
        private Quaternion _homeRot;
        private float _touchedAt = -1f, _fell;
        private Vector3 _tiltAxis = Vector3.right;
        private Collider[] _cols;
        private Vector3 _prev;

        private void Start() { _home = transform.position; _homeRot = transform.rotation; _prev = _home; }

        public void Press(HandContactEvent e)
        {
            if (_touchedAt < 0f)
            {
                _touchedAt = Time.time;
                Vector3 off = Vector3.ProjectOnPlane(e.point - transform.position, Vector3.up);
                _tiltAxis = off.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, off.normalized) : Vector3.right;
                Core.Noise.Emit(transform.position, 0.25f, NoiseKind.Other);
            }
        }

        private void Update()
        {
            if (_touchedAt < 0f) return;
            float t = Time.time - _touchedAt;
            float sink = 0f, tilt = 0f;
            if (t > delay)
            {
                float u = Mathf.Clamp01((t - delay) / 3f);
                sink = Mathf.SmoothStep(0f, 1f, u) * sinkDepth;
                tilt = Mathf.SmoothStep(0f, 1f, u) * tiltDegrees;
                if (t > delay + recoverAfter)
                {
                    float r = Mathf.Clamp01((t - delay - recoverAfter) / 5f);
                    sink *= 1f - r; tilt *= 1f - r;
                    if (r >= 1f) _touchedAt = -1f;
                }
            }
            Vector3 np = _home + Vector3.down * sink;
            // carry the player down with it if they are standing on it (hands on it)
            var gm = GameManager.Instance;
            transform.SetPositionAndRotation(np, Quaternion.AngleAxis(tilt, _tiltAxis) * _homeRot);
            _prev = np;
        }
    }
}
