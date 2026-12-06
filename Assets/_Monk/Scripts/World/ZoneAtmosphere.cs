using System.Collections.Generic;
using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// A region of the map with its own look: the sunlit canopy, the concrete base, the dark flooded hall, the black mines.
    /// The manager works out which one you are in and blends fog, ambient light, sun and sky toward it.
    /// </summary>
    public class ZoneAtmosphere : MonoBehaviour
    {
        public static Zone Current { get; private set; } = Zone.Outpost;

        public Zone zone;
        public Bounds bounds;
        public Color fog = new Color(0.5f, 0.6f, 0.5f);
        public float fogDensity = 0.01f;
        public Color ambient = new Color(0.4f, 0.4f, 0.4f);
        public float sun = 1f;
        public bool sky;
        public AudioClip loop;
        public float loopVolume = 0.25f;

        private static readonly List<ZoneAtmosphere> All = new List<ZoneAtmosphere>();
        private static Light _sun;
        private static Camera _cam;
        private static AudioSource _src;
        private static AudioClip _clip;
        private static ZoneAtmosphere _active;

        private void OnEnable() => All.Add(this);
        private void OnDisable() { All.Remove(this); if (_active == this) _active = null; }

        /// <summary>Called by the game once per frame with the head position.</summary>
        public static void Tick(Vector3 head, Camera cam, Light sun)
        {
            _sun = sun; _cam = cam;
            ZoneAtmosphere hit = null;
            foreach (var z in All) if (z.bounds.Contains(head)) { hit = z; break; }
            if (hit != null) { _active = hit; Current = hit.zone; }
            if (_active == null) return;
            var a = _active;
            float k = 1f - Mathf.Exp(-3f * Time.deltaTime);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, a.fog, k);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, a.fogDensity, k);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, a.ambient, k);
            if (_sun != null) _sun.intensity = Mathf.Lerp(_sun.intensity, a.sun, k);
            if (_cam != null) { _cam.clearFlags = a.sky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; _cam.backgroundColor = a.fog; }
            if (a.loop != _clip)
            {
                _clip = a.loop;
                if (_src == null) { var g = new GameObject("Zone Ambience"); _src = g.AddComponent<AudioSource>(); _src.loop = true; _src.spatialBlend = 0f; }
                _src.clip = _clip;
                _src.volume = a.loopVolume;
                if (_clip != null) _src.Play(); else _src.Stop();
            }
        }
    }

    /// <summary>Drives the zone blending each frame.</summary>
    public class ZoneDriver : MonoBehaviour
    {
        public Transform head;
        public Light sun;
        private Camera _cam;
        private void Start() => _cam = head.GetComponent<Camera>();
        private void Update() => ZoneAtmosphere.Tick(head.position, _cam, sun);
    }
}
