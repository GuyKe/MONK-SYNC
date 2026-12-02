using System.Collections;
using Monk.Audio;
using Monk.Cosmetics;
using Monk.Locomotion;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Monk.Gameplay
{
    /// <summary>
    /// The way out: a fake crash (the picture freezes as if the game hung) and then you wake up in Level 37, the
    /// Poolrooms, a long way from the village.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }
        public enum Level { Menu, Lobby, Zero, Village, Pool }
        public static Level Current { get; private set; } = Level.Menu;
        public static bool InPool => Current == Level.Pool;
        /// <summary>True in the 'Backrooms with a gun' mode: you carry a gun and can shoot the monsters.</summary>
        public static bool Armed { get; private set; }

        public ArmLocomotion locomotion;
        public PlayerHealth health;
        public Camera cam;
        public Transform poolSpawn;
        public Bounds poolBounds;
        public Material freezeMaterial;       // an unlit material to show the frozen picture
        public Material blackMaterial;
        public GameObject[] hideInPool;       // the village: sun, stars, ambience, monsters (switched off in Level 0 and Level 37)
        public GameObject[] level0Objects;    // the Bacteria
        public Transform villageArrival;
        public Bounds villageBounds, level0Bounds, menuBounds, lobbyBounds;
        public Transform menuSpawn, lobbySpawn;
        public Transform[] level0Spawns;
        public Color level0Fog = new Color(0.52f, 0.47f, 0.27f);
        public Color poolFog = new Color(0.58f, 0.84f, 0.87f);
        public float crashSeconds = 6f;

        private bool _busy;

        private void Awake() => Instance = this;
        private GameObject _level0Hum;

        private void Start() => EnterMenu();
        private void OnDestroy() { if (Instance == this) Instance = null; Current = Level.Menu; }

        // ------------------------------------------------------------ moving between places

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

        private void Hum(bool on)
        {
            if (!on) { if (_level0Hum != null) Destroy(_level0Hum); return; }
            if (_level0Hum != null) return;
            // The hum of the lights: louder and more tiresome than any real fluorescent tube.
            _level0Hum = new GameObject("Level 0 Hum");
            _level0Hum.transform.SetParent(transform, false);
            var hum = _level0Hum.AddComponent<AudioSource>();
            hum.clip = ProceduralAudio.Hum();
            hum.loop = true;
            hum.volume = 0.4f;
            hum.spatialBlend = 0f;
            hum.Play();
        }

        /// <summary>The game opens in the main menu hall.</summary>
        private void EnterMenu()
        {
            Current = Level.Menu;
            Armed = false;
            foreach (var g in hideInPool) if (g != null) g.SetActive(false);
            foreach (var g in level0Objects) if (g != null) g.SetActive(false);
            Level0Look();
            Hum(true);
            if (health != null) { health.limitToArea = true; health.playArea = menuBounds; }
        }

        /// <summary>Go to a place, with a fade. Used by the menu, the lobby and the exits.</summary>
        public void Launch(Level target, bool armed)
        {
            if (_busy) return;
            StartCoroutine(GoTo(target, armed));
        }

        public void Launch(Level target) => Launch(target, Armed);

        /// <summary>You walked into a stretch of wall that is not there: you fall out of Level 0 into the village.</summary>
        public void LeaveLevelZero()
        {
            if (Current == Level.Zero) Launch(Level.Village, Armed);
        }

        private IEnumerator GoTo(Level target, bool armed)
        {
            _busy = true;
            var fader = ScreenFader.Instance;
            if (fader != null) yield return fader.Fade(1f, 0.7f);
            Armed = armed && target != Level.Menu && target != Level.Lobby;
            Vector3 head;
            switch (target)
            {
                case Level.Menu:
                    EnterMenu();
                    head = menuSpawn.position;
                    if (health != null) health.playArea = menuBounds;
                    break;
                case Level.Lobby:
                    Current = Level.Lobby;
                    foreach (var g in hideInPool) if (g != null) g.SetActive(false);
                    foreach (var g in level0Objects) if (g != null) g.SetActive(false);
                    Level0Look();
                    Hum(true);
                    head = lobbySpawn.position;
                    if (health != null) health.playArea = lobbyBounds;
                    break;
                case Level.Zero:
                    Current = Level.Zero;
                    foreach (var g in hideInPool) if (g != null) g.SetActive(false);
                    Level0Look();
                    Hum(true);
                    head = level0Spawns[Random.Range(0, level0Spawns.Length)].position;
                    if (health != null) health.playArea = level0Bounds;
                    PlayerWallet.Add(25);
                    break;
                case Level.Village:
                    Current = Level.Village;
                    Hum(false);
                    foreach (var g in level0Objects) if (g != null) g.SetActive(false);
                    foreach (var g in hideInPool) if (g != null) g.SetActive(true);
                    cam.clearFlags = CameraClearFlags.Skybox;
                    cam.farClipPlane = 1200f;
                    head = villageArrival.position;
                    if (health != null) health.playArea = villageBounds;
                    PlayerWallet.Add(25);
                    break;
                default:
                    Hum(false);
                    foreach (var g in level0Objects) if (g != null) g.SetActive(false);
                    EnterPool();
                    PlayerWallet.Add(25);
                    if (fader != null) yield return fader.Fade(0f, 1.2f);
                    _busy = false;
                    yield break;
            }
            head += Vector3.up * 1.3f;
            if (health != null) { health.limitToArea = true; health.SetCheckpoint(head); }
            locomotion.Teleport(head);
            yield return null;
            // The Bacteria appear only now, away from where you landed.
            if (target == Level.Zero) foreach (var g in level0Objects) if (g != null) g.SetActive(true);
            yield return new WaitForSeconds(0.4f);
            if (fader != null) yield return fader.Fade(0f, 1.2f);
            _busy = false;
        }

        public void TriggerCrash()
        {
            if (_busy || Current != Level.Village) return;
            StartCoroutine(Crash());
        }

        private static Quad MakeQuad(Transform parent, Material mat, float dist, float size, int layer)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.layer = layer;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = new Vector3(0f, 0f, dist);
            q.transform.localScale = new Vector3(size, size, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = new Material(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Quad { go = q, mat = r.sharedMaterial };
        }

        private struct Quad { public GameObject go; public Material mat; }

        private IEnumerator Crash()
        {
            _busy = true;
            const int layer = 29;
            int oldMask = cam.cullingMask;
            var oldFlags = cam.clearFlags;
            Color oldBg = cam.backgroundColor;

            // Take one last picture of what you were looking at.
            RenderTexture rt = null;
            try
            {
                rt = new RenderTexture(1280, 1280, 24) { name = "CrashFrame" };
                var go = new GameObject("CrashCam");
                go.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
                var fc = go.AddComponent<Camera>();
                fc.CopyFrom(cam);
                fc.stereoTargetEye = StereoTargetEyeMask.None;
                fc.targetTexture = rt;
                fc.fieldOfView = 100f;
                fc.aspect = 1f;
                fc.enabled = false;
                fc.Render();
                Destroy(go);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Crash] Could not grab a frame: " + e.Message);
                rt = null;
            }

            cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            const float dist = 0.8f;
            float size = 2f * dist * Mathf.Tan(50f * Mathf.Deg2Rad);
            var frozen = MakeQuad(cam.transform, rt != null ? freezeMaterial : blackMaterial, dist, size, layer);
            if (rt != null) { frozen.mat.mainTexture = rt; frozen.mat.color = Color.white; }

            // The whole game hangs: no time, no sound.
            Time.timeScale = 0f;
            AudioListener.pause = true;
            yield return new WaitForSecondsRealtime(crashSeconds);

            frozen.mat.mainTexture = null;
            frozen.mat.color = Color.black;
            yield return new WaitForSecondsRealtime(1.5f);

            // Wake up in Level 37.
            EnterPool();
            var title = new GameObject("Title") { layer = layer };
            title.transform.SetParent(cam.transform, false);
            title.transform.localPosition = new Vector3(0f, 0f, 1.2f);
            var tm = title.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            title.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = "LEVEL 37\nTHE POOLROOMS";
            tm.fontSize = 64;
            tm.characterSize = 0.03f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            AudioListener.pause = false;
            Time.timeScale = 1f;
            for (float t = 0f; t < 4f; t += Time.unscaledDeltaTime)
            {
                tm.color = new Color(0.85f, 0.95f, 1f, Mathf.Clamp01(Mathf.Min(t, 4f - t) * 1.5f));
                yield return null;
            }
            Destroy(title);
            Destroy(frozen.go);
            if (rt != null) { rt.Release(); Destroy(rt); }
            cam.cullingMask = oldMask;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = poolFog;
            _busy = false;
        }

        private void EnterPool()
        {
            Current = Level.Pool;
            foreach (var g in hideInPool) if (g != null) g.SetActive(false);

            RenderSettings.skybox = null;
            RenderSettings.sun = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = poolFog;
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.78f, 0.88f, 0.9f);
            cam.farClipPlane = 400f;

            if (health != null)
            {
                health.limitToArea = true;
                health.playArea = poolBounds;
                health.SetCheckpoint(poolSpawn.position + Vector3.up * 1.3f);
            }
            locomotion.Teleport(poolSpawn.position + Vector3.up * 1.3f);

            var amb = new GameObject("Poolrooms Ambience");
            amb.transform.SetParent(transform, false);
            var hum = amb.AddComponent<AudioSource>();
            hum.clip = ProceduralAudio.Hum();
            hum.loop = true;
            hum.volume = 0.12f;
            hum.spatialBlend = 0f;
            hum.Play();
            StartCoroutine(Drips(amb.transform));
        }

        private IEnumerator Drips(Transform t)
        {
            var src = t.gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 1f;
            src.minDistance = 4f;
            src.maxDistance = 60f;
            src.rolloffMode = AudioRolloffMode.Linear;
            var clip = ProceduralAudio.Splash();
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(4f, 12f));
                Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(10f, 40f);
                src.transform.position = cam.transform.position + new Vector3(ring.x, -1.5f, ring.y);
                src.pitch = Random.Range(0.8f, 1.3f);
                src.PlayOneShot(clip, 0.18f);
            }
        }
    }
}
