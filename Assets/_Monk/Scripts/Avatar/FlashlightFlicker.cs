using UnityEngine;

namespace Monk.Avatar
{
    /// <summary>A worn-out torch: the beam stutters, dips and now and then cuts out for a moment.</summary>
    public class FlashlightFlicker : MonoBehaviour
    {
        public float baseIntensity = 2.5f;
        private Light _light;
        private float _off, _next, _seed;

        private void Awake() { _light = GetComponent<Light>(); _seed = Random.value * 20f; }

        private void Update()
        {
            if (_light == null) return;
            if (Time.time >= _next)
            {
                _next = Time.time + Random.Range(2f, 7f);
                _off = Time.time + Random.Range(0.05f, 0.35f);
            }
            float n = 0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 9f, _seed);
            _light.intensity = Time.time < _off ? baseIntensity * 0.04f : baseIntensity * n;
        }
    }
}
