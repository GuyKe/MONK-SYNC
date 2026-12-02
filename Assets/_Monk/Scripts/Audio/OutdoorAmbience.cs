using Monk.World;
using UnityEngine;

namespace Monk.Audio
{
    /// <summary>Wind all the time, birds by day, crickets by night: a quiet, empty world.</summary>
    public class OutdoorAmbience : MonoBehaviour
    {
        private AudioSource _wind, _crickets, _bird;
        private float _nextBird;

        private void Start()
        {
            _wind = Make("Wind", ProceduralAudio.Wind(), 0f);
            _crickets = Make("Crickets", ProceduralAudio.Crickets(), 0f);
            _bird = gameObject.AddComponent<AudioSource>();
            _bird.spatialBlend = 1f;
            _bird.minDistance = 8f;
            _bird.maxDistance = 90f;
            _bird.rolloffMode = AudioRolloffMode.Linear;
            _bird.dopplerLevel = 0f;
            _nextBird = Time.time + Random.Range(6f, 18f);
        }

        private AudioSource Make(string name, AudioClip clip, float volume)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = volume;
            s.time = Random.value * clip.length * 0.9f;
            s.Play();
            return s;
        }

        private void Update()
        {
            float dark = DayNightCycle.Instance != null ? DayNightCycle.Instance.Darkness : 0f;
            _wind.volume = (0.07f + 0.05f * Mathf.PerlinNoise(Time.time * 0.12f, 3f)) * Mathf.Lerp(1f, 0.7f, dark);
            _crickets.volume = Mathf.MoveTowards(_crickets.volume, dark * 0.1f, 0.2f * Time.deltaTime);

            var cam = Camera.main;
            if (cam != null && dark < 0.4f && Time.time >= _nextBird)
            {
                _nextBird = Time.time + Random.Range(10f, 30f);
                Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(25f, 70f);
                _bird.transform.position = cam.transform.position + new Vector3(ring.x, Random.Range(4f, 14f), ring.y);
                _bird.pitch = Random.Range(0.85f, 1.2f);
                _bird.PlayOneShot(ProceduralAudio.Bird(), 0.35f);
            }
        }
    }
}
