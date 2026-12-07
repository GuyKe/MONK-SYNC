using System.Collections.Generic;
using UnityEngine;

namespace Monk.Avatar
{
    /// <summary>
    /// The ape's big hollow eyes are retro-reflective: when a torch beam (a player's flashlight, a bot's) points at them from the front
    /// they flare up bright white, like animal eyes in headlights.
    /// </summary>
    public class EyeShine : MonoBehaviour
    {
        public Renderer[] lenses;
        private readonly List<Light> _lights = new List<Light>();
        private float _scan, _glare;
        private Transform _own;

        private void Start() => _own = transform.root;

        private void Update()
        {
            if (lenses == null || lenses.Length == 0) return;
            if (Time.time >= _scan)
            {
                _scan = Time.time + 0.5f;
                _lights.Clear();
                foreach (var l in Object.FindObjectsOfType<Light>()) if (l.type == LightType.Spot) _lights.Add(l);
            }
            Vector3 eye = transform.position + transform.forward * 0.12f;
            float best = 0f;
            foreach (var l in _lights)
            {
                if (l == null || !l.enabled || !l.gameObject.activeInHierarchy) continue;
                Vector3 toEye = eye - l.transform.position;
                float d = toEye.magnitude;
                if (d > l.range || d < 0.15f) continue;
                float cone = Vector3.Angle(l.transform.forward, toEye);
                if (cone > l.spotAngle * 0.5f) continue;
                float facing = Vector3.Dot(transform.forward, -toEye / d);        // the eyes must face the light
                if (facing < 0.2f) continue;
                best = Mathf.Max(best, Mathf.Clamp01(facing) * (1f - cone / (l.spotAngle * 0.5f) * 0.6f) * Mathf.Clamp01(l.intensity * 0.6f) * (1f - d / l.range));
            }
            _glare = Mathf.Lerp(_glare, best, 1f - Mathf.Exp(-14f * Time.deltaTime));
            foreach (var r in lenses)
            {
                if (r == null) continue;
                var m = r.material;      // an instance per eye
                m.SetColor("_EmissionColor", new Color(1f, 1f, 0.92f) * (0.04f + _glare * 7f));
            }
        }
    }
}
