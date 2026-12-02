using System.Collections;
using Monk.Audio;
using Monk.Cosmetics;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>
    /// Runs the two ways to play. <b>Unlimited</b> (Level 0): you start in the gun shop, which is safe; infinite health and
    /// infinite ammo (you still reload). <b>Survival</b> (the Poolrooms): finite ammo you have to find, and you can die.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }
        public enum Level { Menu, Zero, Pool }
        public enum Mode { Unlimited, Survival }

        public static Level Current { get; private set; } = Level.Menu;
        public static Mode CurrentMode { get; private set; } = Mode.Unlimited;
        /// <summary>True while you are playing (false in the main menu).</summary>
        public static bool Armed { get; private set; }
        public static bool InfiniteAmmo => CurrentMode == Mode.Unlimited;
        /// <summary>True while you stand inside the gun shop: nothing can attack you there.</summary>
        public static bool PlayerSafe => Instance != null && Instance._safe;

        public ArmLocomotion locomotion;
        public PlayerHealth health;
        public Camera cam;
        public MainMenu2D menu;
        public Transform shopSpawn, poolSpawn;
        public Bounds shopSafe, level0Bounds, poolBounds;
        public GameObject level0Monsters, poolMonsters;
        public Level0Nav level0Nav, poolNav;
        public Color level0Fog = new Color(0.52f, 0.47f, 0.27f);
        public Color poolFog = new Color(0.58f, 0.84f, 0.87f);

        private bool _busy, _safe;
        private GameObject _hum;

        private void Awake() => Instance = this;

        private void Start()
        {
            Current = Level.Menu;
            Armed = false;
            Level0Look();
            Hum(true, 0.4f);
            level0Monsters.SetActive(false);
            poolMonsters.SetActive(false);
            health.limitToArea = true;
            health.playArea = level0Bounds;
            health.invincible = true;
            health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Current = Level.Menu;
            Armed = false;
        }

        private void Update()
        {
            _safe = Current == Level.Zero && locomotion != null && shopSafe.Contains(locomotion.head.position);
        }

        private void Level0Look()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = level0Fog;
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.74f, 0.69f, 0.46f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = level0Fog;
            cam.farClipPlane = 200f;
        }

        private void Hum(bool on, float volume = 0.4f)
        {
            if (_hum != null) Destroy(_hum);
            _hum = null;
            if (!on) return;
            _hum = new GameObject("Hum");
            _hum.transform.SetParent(transform, false);
            var src = _hum.AddComponent<AudioSource>();
            src.clip = ProceduralAudio.Hum();
            src.loop = true;
            src.volume = volume;
            src.spatialBlend = 0f;
            src.Play();
        }

        /// <summary>Pick a mode from the main menu.</summary>
        public void StartMode(Mode mode)
        {
            if (_busy) return;
            menu.Close();
            StartCoroutine(Begin(mode));
        }

        private IEnumerator Begin(Mode mode)
        {
            _busy = true;
            var fader = ScreenFader.Instance;
            if (fader != null) yield return fader.Fade(1f, 0.5f);

            CurrentMode = mode;
            Armed = true;
            health.Heal(health.maxHealth);
            Vector3 head;
            if (mode == Mode.Unlimited)
            {
                Current = Level.Zero;
                health.invincible = true;
                health.playArea = level0Bounds;
                Level0Look();
                Hum(true, 0.4f);
                Level0Nav.Active = level0Nav;
                poolMonsters.SetActive(false);
                head = shopSpawn.position;
            }
            else
            {
                Current = Level.Pool;
                health.invincible = false;
                health.playArea = poolBounds;
                level0Monsters.SetActive(false);
                PoolLook();
                Level0Nav.Active = poolNav;
                head = poolSpawn.position;
            }
            Gun.Instance?.ResetAmmo(mode == Mode.Survival);
            head += Vector3.up * 1.3f;
            health.SetCheckpoint(head);
            locomotion.Teleport(head);
            yield return null;
            // The monsters wake up only now, away from where you landed.
            (mode == Mode.Unlimited ? level0Monsters : poolMonsters).SetActive(true);
            yield return new WaitForSeconds(0.3f);
            if (fader != null) yield return fader.Fade(0f, 0.8f);
            _busy = false;
        }

        private void PoolLook()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = poolFog;
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.78f, 0.88f, 0.9f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = poolFog;
            cam.farClipPlane = 400f;
            Hum(true, 0.12f);
        }

        private void OnDied(string cause)
        {
            if (CurrentMode != Mode.Survival || Current != Level.Pool || _busy) return;
            StartCoroutine(Defeat(cause));
        }

        private IEnumerator Defeat(string cause)
        {
            Armed = false;
            poolMonsters.SetActive(false);
            yield return null;
            menu.Open("YOU DIED\n" + cause);
        }
    }
}
