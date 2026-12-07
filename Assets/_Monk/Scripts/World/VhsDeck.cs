using System.Collections;
using Monk.Core;
using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// The CRT TV, VCR and tape shelf. Slapping a tape slides it into the VCR slot and selects that level; the TV then shows a live
    /// security-camera feed of the map (or static and NO SIGNAL for tapes with no map yet).
    /// </summary>
    public class VhsDeck : MonoBehaviour
    {
        public VhsTape[] tapes;
        public Transform slot;               // where a tape sits when loaded
        public Renderer screen;
        public ShapeText caption;
        public Camera[] feedCams;            // one security camera per tape (disabled; rendered manually); null = no signal
        public float activeDistance = 14f;

        private VhsTape _loaded;
        private Texture2D _noise;
        private RenderTexture _rt;
        private Material _mat;
        private float _nextNoise, _nextFeed;
        private Color32[] _px;

        private void Start()
        {
            _noise = new Texture2D(48, 36, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            _px = new Color32[48 * 36];
            _rt = new RenderTexture(256, 192, 16) { name = "VhsFeed" };
            _mat = new Material(screen.sharedMaterial);
            screen.sharedMaterial = _mat;
            int idx = Mathf.Clamp(GameSettings.Level, 0, tapes.Length - 1);
            Load(tapes[idx], true);
        }

        private void OnDestroy() { if (_rt != null) _rt.Release(); }

        public void Insert(VhsTape t) { if (t == _loaded) return; AudioSource.PlayClipAtPoint(Sfx.Clank(), slot.position, 0.8f); Load(t, false); }

        private void Load(VhsTape t, bool instant)
        {
            if (_loaded != null) StartCoroutine(Slide(_loaded, _loaded.shelfPos, _loaded.shelfRot, instant));
            _loaded = t;
            GameSettings.Level = t.index;
            if (feedCams != null) for (int i = 0; i < feedCams.Length; i++) if (feedCams[i] != null) { feedCams[i].enabled = false; feedCams[i].targetTexture = i == t.index ? _rt : null; }
            StartCoroutine(Slide(t, slot.position, slot.rotation, instant));
            if (caption != null) caption.Text = Cam(t.index) != null ? t.title + "\nLIVE FEED" : t.title + "\nNO SIGNAL";
        }

        private Camera Cam(int i) => feedCams != null && i >= 0 && i < feedCams.Length ? feedCams[i] : null;

        private IEnumerator Slide(VhsTape t, Vector3 pos, Quaternion rot, bool instant)
        {
            if (instant) { t.transform.SetPositionAndRotation(pos, rot); yield break; }
            Vector3 p0 = t.transform.position; Quaternion r0 = t.transform.rotation;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.7f)
            {
                float e = Mathf.SmoothStep(0f, 1f, k);
                t.transform.SetPositionAndRotation(Vector3.Lerp(p0, pos, e), Quaternion.Slerp(r0, rot, e));
                yield return null;
            }
            t.transform.SetPositionAndRotation(pos, rot);
        }

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null || (cam.transform.position - transform.position).sqrMagnitude > activeDistance * activeDistance) return;
            var feedCam = _loaded != null ? Cam(_loaded.index) : null;
            bool live = feedCam != null;
            if (live)
            {
                if (_mat.mainTexture != _rt) _mat.mainTexture = _rt;
                if (Time.time >= _nextFeed) { _nextFeed = Time.time + 0.125f; feedCam.Render(); }
            }
            else
            {
                if (_mat.mainTexture != _noise) _mat.mainTexture = _noise;
                if (Time.time >= _nextNoise)
                {
                    _nextNoise = Time.time + 0.05f;
                    for (int i = 0; i < _px.Length; i++) { byte v = (byte)Random.Range(30, 200); _px[i] = new Color32(v, v, v, 255); }
                    _noise.SetPixels32(_px); _noise.Apply(false);
                }
            }
        }
    }
}
