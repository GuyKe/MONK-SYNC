using Monk.Core;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A crackling fire: a flickering warm light and the sound of logs.</summary>
    public class Fireplace : MonoBehaviour
    {
        public Light fireLight;
        public Renderer flames;
        private AudioSource _audio;
        private float _seed;

        private void Start()
        {
            _seed = Random.value * 10f;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.clip = Sfx.Crackle(); _audio.loop = true; _audio.spatialBlend = 1f; _audio.minDistance = 1.5f; _audio.maxDistance = 16f;
            _audio.rolloffMode = AudioRolloffMode.Linear; _audio.volume = 0.5f; _audio.Play();
        }

        private void Update()
        {
            float f = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 7f, _seed) + 0.1f * Mathf.Sin(Time.time * 23f);
            if (fireLight != null) fireLight.intensity = 1.8f * f;
            if (flames != null) flames.transform.localScale = new Vector3(1f, 0.85f + 0.3f * f, 1f);
        }
    }
}
