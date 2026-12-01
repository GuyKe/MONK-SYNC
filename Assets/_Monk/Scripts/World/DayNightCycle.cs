using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// The day/night cycle. One directional light is the sun by day and the moon by night. The sky, fog, ambient light,
    /// stars, moon and window glow all follow the time of day. A full day lasts dayLengthSeconds.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        public Light sun;
        public Material skyMaterial;
        public Renderer starDome;
        public Material starMaterial;
        public Transform moon;
        public Material windowGlow;
        [Tooltip("Real seconds for 24 in-game hours.")]
        public float dayLengthSeconds = 960f;
        [Range(0f, 1f), Tooltip("0 = midnight, 0.25 = 06:00, 0.5 = noon.")]
        public float timeOfDay = 0.32f;
        public bool running = true;

        /// <summary>0 in full daylight, 1 in the dead of night.</summary>
        public float Darkness { get; private set; }
        public float Hours => timeOfDay * 24f;
        public bool IsNight => Darkness > 0.6f;

        private Material _sky;
        private Camera _cam;

        private static readonly Color DayFog = new Color(0.80f, 0.88f, 0.96f), DuskFog = new Color(0.88f, 0.62f, 0.5f), NightFog = new Color(0.035f, 0.045f, 0.09f);
        private static readonly Color DayAmbient = new Color(0.62f, 0.69f, 0.79f), DuskAmbient = new Color(0.5f, 0.4f, 0.42f), NightAmbient = new Color(0.05f, 0.07f, 0.14f);

        private void Awake()
        {
            Instance = this;
            if (skyMaterial != null)
            {
                _sky = new Material(skyMaterial);   // an instance, so the asset is left alone
                RenderSettings.skybox = _sky;
            }
            RenderSettings.sun = sun;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (running) timeOfDay = (timeOfDay + Time.deltaTime / dayLengthSeconds) % 1f;
            Apply();
        }

        public void AdvanceHours(float hours) => timeOfDay = ((timeOfDay + hours / 24f) % 1f + 1f) % 1f;

        public string ClockText
        {
            get
            {
                int h = (int)Hours, m = (int)((Hours - h) * 60f);
                return $"{h:00}:{m:00}";
            }
        }

        private static float Smooth(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private void Apply()
        {
            // Sun elevation: -1 (midnight) .. 1 (noon).
            float elevation = Mathf.Sin((timeOfDay - 0.25f) * Mathf.PI * 2f);
            Darkness = 1f - Smooth(-0.14f, 0.12f, elevation);
            float dusk = Mathf.Clamp01(1f - Mathf.Abs(elevation) / 0.3f);   // strongest at the horizon

            // The one directional light: the sun above the horizon, the moon below it.
            float angle = (timeOfDay - 0.25f) * 360f;
            bool sunUp = elevation > -0.05f;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(sunUp ? angle : angle + 180f, 35f, 0f);
                if (sunUp)
                {
                    sun.color = Color.Lerp(new Color(1f, 0.96f, 0.88f), new Color(1f, 0.55f, 0.3f), dusk);
                    sun.intensity = Mathf.Lerp(0.15f, 1.15f, Smooth(0f, 0.35f, elevation));
                }
                else
                {
                    sun.color = new Color(0.45f, 0.55f, 0.95f);
                    sun.intensity = Mathf.Lerp(0f, 0.28f, Smooth(-0.05f, -0.4f, elevation));
                }
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            Color amb = Color.Lerp(DayAmbient, DuskAmbient, dusk * (1f - Darkness));
            RenderSettings.ambientLight = Color.Lerp(amb, NightAmbient, Darkness);

            Color fog = Color.Lerp(DayFog, DuskFog, dusk * (1f - Darkness));
            RenderSettings.fogColor = Color.Lerp(fog, NightFog, Darkness);
            RenderSettings.fogDensity = Mathf.Lerp(0.0032f, 0.0058f, Darkness);

            if (_sky != null)
            {
                _sky.SetFloat("_Exposure", Mathf.Lerp(1.25f, 0.06f, Darkness));
                _sky.SetColor("_SkyTint", Color.Lerp(new Color(0.5f, 0.62f, 0.92f), new Color(0.9f, 0.5f, 0.4f), dusk * (1f - Darkness)));
                _sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(1.0f, 1.5f, dusk));
            }

            if (_cam == null) _cam = Camera.main;
            Vector3 centre = _cam != null ? _cam.transform.position : Vector3.zero;
            if (starDome != null)
            {
                starDome.transform.position = centre;
                if (starMaterial != null) starMaterial.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Darkness * 1.1f));
                starDome.enabled = Darkness > 0.02f;
            }
            if (moon != null)
            {
                Vector3 toMoon = Quaternion.Euler(angle + 180f, 35f, 0f) * Vector3.back;   // opposite the sun
                moon.position = centre + toMoon * 650f;
                moon.LookAt(centre);
                moon.gameObject.SetActive(toMoon.y > -0.05f && Darkness > 0.1f);
            }

            if (windowGlow != null)
            {
                float glow = Smooth(0.25f, 0.8f, Darkness);
                windowGlow.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.42f) * (glow * 1.8f));
            }
        }
    }
}
