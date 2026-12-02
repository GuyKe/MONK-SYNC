using System.Collections;
using Monk.Audio;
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
        public static bool InPool { get; private set; }

        public ArmLocomotion locomotion;
        public PlayerHealth health;
        public Camera cam;
        public Transform poolSpawn;
        public Bounds poolBounds;
        public Material freezeMaterial;       // an unlit material to show the frozen picture
        public Material blackMaterial;
        public GameObject[] hideInPool;       // the sun, the stars, the village ambience
        public Color poolFog = new Color(0.58f, 0.84f, 0.87f);
        public float crashSeconds = 6f;

        private bool _busy;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; InPool = false; }

        public void TriggerCrash()
        {
            if (_busy || InPool) return;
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
            InPool = true;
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
