using UnityEngine;

namespace Monk.World
{
    /// <summary>A tired bulb: a Light that wavers (warm tungsten, gentle) or stutters (cold fluorescent, now and then).</summary>
    public class LampFlicker : MonoBehaviour
    {
        public Light lamp;
        public Renderer bulb;
        public float baseIntensity = 1.4f;
        public float wobble = 0.15f;
        public float stutterChance = 0f;       // per second, chance of a brief blackout
        private float _off, _seed;
        private Color _emis;

        private void Start()
        {
            _seed = Random.value * 100f;
            if (lamp == null) lamp = GetComponent<Light>();
            if (bulb != null && bulb.sharedMaterial.HasProperty("_EmissionColor")) { bulb.material = new Material(bulb.sharedMaterial); _emis = bulb.material.GetColor("_EmissionColor"); }
        }

        private void Update()
        {
            if (_off <= 0f && stutterChance > 0f && Random.value < stutterChance * Time.deltaTime) _off = Random.Range(0.05f, 0.3f);
            float k = 1f + wobble * (Mathf.PerlinNoise(Time.time * 3f, _seed) - 0.5f) * 2f;
            if (_off > 0f) { _off -= Time.deltaTime; k = Random.value < 0.5f ? 0.05f : 0.5f; }
            if (lamp != null) lamp.intensity = baseIntensity * k;
            if (bulb != null && _emis != default) bulb.material.SetColor("_EmissionColor", _emis * k);
        }
    }
}
