using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// A deliberate visual 'bug': an object that jitters, snaps back, blinks, spins, bobs or stretches. It has no collider
    /// and never affects the game; it only makes the world feel broken.
    /// </summary>
    public class GlitchObject : MonoBehaviour
    {
        [System.Flags] public enum Kind { Jitter = 1, Blink = 2, Spin = 4, Bob = 8, Stretch = 16 }

        public Kind kind = Kind.Jitter;
        public float jitterAmount = 0.4f;
        public float snapInterval = 0.35f;
        public float spinSpeed = 25f;
        public float bobHeight = 1.5f;

        private Vector3 _pos, _scale;
        private Quaternion _rot;
        private float _next, _phase;
        private Renderer[] _renderers;
        private float _blinkAt;

        private void Start()
        {
            _pos = transform.position;
            _rot = transform.rotation;
            _scale = transform.localScale;
            _phase = Random.value * 10f;
            _renderers = GetComponentsInChildren<Renderer>();
            _next = Random.value;
        }

        private void Update()
        {
            float t = Time.time + _phase;
            Vector3 p = _pos;
            Quaternion r = _rot;
            Vector3 s = _scale;

            if ((kind & Kind.Bob) != 0) p += Vector3.up * Mathf.Sin(t * 0.5f) * bobHeight;
            if ((kind & Kind.Spin) != 0) r = Quaternion.AngleAxis(t * spinSpeed, Vector3.up) * _rot;

            if ((kind & Kind.Jitter) != 0)
            {
                if (Time.time > _next)
                {
                    _next = Time.time + snapInterval * (0.4f + Random.value * 1.2f);
                    _off = Random.insideUnitSphere * jitterAmount;
                    _rotOff = Quaternion.Euler(Random.insideUnitSphere * 12f);
                }
                p += _off;
                r = _rotOff * r;
            }
            if ((kind & Kind.Stretch) != 0)
                s = new Vector3(_scale.x, _scale.y * (1f + 0.35f * Mathf.Sin(t * 1.7f) * Mathf.Sin(t * 0.31f)), _scale.z);

            transform.SetPositionAndRotation(p, r);
            transform.localScale = s;

            if ((kind & Kind.Blink) != 0)
            {
                if (Time.time > _blinkAt)
                {
                    bool on = Random.value > 0.25f;
                    foreach (var rd in _renderers) if (rd != null) rd.enabled = on;
                    _blinkAt = Time.time + (on ? 0.5f + Random.value * 2f : 0.06f + Random.value * 0.12f);
                }
            }
        }

        private Vector3 _off;
        private Quaternion _rotOff = Quaternion.identity;
    }
}
