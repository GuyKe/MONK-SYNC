using Monk.Core;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A leaking pipe: bursts of steam with a hiss now and then. (It is a landmark and it covers sound, too.)</summary>
    public class SteamVent : MonoBehaviour
    {
        public Vector3 direction = Vector3.up;
        public float interval = 7f;

        private ParticleSystem _ps;
        private AudioSource _audio;
        private float _next;

        private void Start()
        {
            var go = new GameObject("Steam");
            go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, direction);
            _ps = go.AddComponent<ParticleSystem>();
            var main = _ps.main;
            main.loop = false; main.playOnAwake = false; main.duration = 2.5f; main.startLifetime = 1.8f; main.startSpeed = 2.2f; main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startColor = new Color(0.9f, 0.95f, 0.95f, 0.35f); main.maxParticles = 60;
            var emi = _ps.emission; emi.rateOverTime = 0f; emi.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
            var shape = _ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 14f; shape.radius = 0.08f;
            var size = _ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.6f)));
            var col = _ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            _ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.Particle(new Color(1f, 1f, 1f, 0.5f));
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 1f; _audio.minDistance = 2f; _audio.maxDistance = 22f; _audio.rolloffMode = AudioRolloffMode.Linear; _audio.dopplerLevel = 0f;
            _next = Time.time + Random.Range(0f, interval);
        }

        private void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + interval * Random.Range(0.7f, 1.4f);
            _ps.Play();
            _audio.PlayOneShot(Sfx.Hiss(), 0.45f);
        }
    }
}
