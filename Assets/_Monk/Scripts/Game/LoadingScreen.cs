using Monk.Locomotion;
using UnityEngine;

namespace Monk.Game
{
    /// <summary>
    /// The loading screen shown when the game starts: a black view with a 2D picture of the player model posing (Resources/UI/loading_pose.png),
    /// the word LOADING and a loading bar. It hangs in front of the headset, drawn over everything, holds the player still while it fills, then fades out.
    /// There is no main menu: this is the first thing you see.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        public float duration = 4.5f;            // seconds the bar takes to fill
        public float fadeTime = 0.8f;
        public float distance = 0.6f;

        // how the bar fills over time (time fraction -> bar fraction): quick start, a couple of stalls, a slow finish
        private static readonly Vector2[] Curve =
        {
            new Vector2(0f, 0f), new Vector2(0.12f, 0.2f), new Vector2(0.3f, 0.34f), new Vector2(0.4f, 0.36f), new Vector2(0.62f, 0.7f),
            new Vector2(0.72f, 0.72f), new Vector2(0.9f, 0.96f), new Vector2(1f, 1f),
        };

        private Transform _root;
        private Material _panel, _poster, _text, _track, _fill;
        private Transform _fillQuad;
        private ArmLocomotion _loco;
        private bool _locked;
        private float _t, _fade;
        private const float BarWidth = 0.5f;

        private void Start()
        {
            _loco = FindObjectOfType<ArmLocomotion>();
            if (_loco != null) { _loco.enabled = false; _locked = true; }
            Build();
        }

        private Material Mat(Texture tex, Color c, int queue)
        {
            var sh = Shader.Find("Monk/LoadingOverlay") ?? Shader.Find("Unlit/Transparent");
            var m = new Material(sh) { color = c, renderQueue = queue };
            if (tex != null) m.mainTexture = tex;
            return m;
        }

        private Transform Quad(string name, Transform parent, Vector3 pos, Vector2 size, Material m)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos; q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return q.transform;
        }

        private void Build()
        {
            _root = new GameObject("Loading Screen View").transform;
            _panel = Mat(null, Color.black, 4000);
            _poster = Mat(Resources.Load<Texture2D>("UI/loading_pose"), Color.white, 4001);
            _text = Mat(Resources.Load<Texture2D>("UI/loading_text"), Color.white, 4002);
            _track = Mat(null, new Color(0.12f, 0.14f, 0.2f, 1f), 4001);
            _fill = Mat(null, new Color(0.2f, 0.5f, 1f, 1f), 4002);
            Quad("Black", _root, Vector3.zero, new Vector2(4f, 4f), _panel);
            Quad("Player Pose", _root, new Vector3(0f, 0.085f, -0.001f), new Vector2(0.5f, 0.5f), _poster);
            Quad("Loading Text", _root, new Vector3(0f, -0.2f, -0.001f), new Vector2(0.28f, 0.07f), _text);
            Quad("Bar Track", _root, new Vector3(0f, -0.26f, -0.001f), new Vector2(BarWidth + 0.01f, 0.03f), _track);
            _fillQuad = Quad("Bar Fill", _root, new Vector3(-BarWidth * 0.5f, -0.26f, -0.002f), new Vector2(0.0001f, 0.022f), _fill);
            Follow();
        }

        private void Follow()
        {
            if (_root == null) return;
            Transform head = null;
            var gm = GameManager.Instance;
            if (gm != null && gm.locomotion != null) head = gm.locomotion.head;
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return;
            _root.SetPositionAndRotation(head.position + head.forward * distance, head.rotation);
        }

        private static float Fill(float t)
        {
            for (int i = 1; i < Curve.Length; i++)
                if (t <= Curve[i].x) return Mathf.Lerp(Curve[i - 1].y, Curve[i].y, Mathf.InverseLerp(Curve[i - 1].x, Curve[i].x, t));
            return 1f;
        }

        private void SetAlpha(Material m, float a, Color baseColor) { if (m != null) m.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * a); }

        private void LateUpdate()
        {
            if (_root == null) return;
            Follow();
            _t += Time.unscaledDeltaTime;
            float f = Fill(Mathf.Clamp01(_t / duration));
            _fillQuad.localScale = new Vector3(Mathf.Max(0.0001f, BarWidth * f), 0.022f, 1f);
            _fillQuad.localPosition = new Vector3(-BarWidth * 0.5f + BarWidth * f * 0.5f, -0.26f, -0.002f);
            if (_t < duration + 0.35f) return;           // hold a moment on a full bar

            if (_locked && _loco != null) { _loco.enabled = true; _locked = false; }
            _fade += Time.unscaledDeltaTime / fadeTime;
            float a = 1f - Mathf.Clamp01(_fade);
            SetAlpha(_panel, a, Color.black); SetAlpha(_poster, a, Color.white); SetAlpha(_text, a, Color.white);
            SetAlpha(_track, a, new Color(0.12f, 0.14f, 0.2f, 1f)); SetAlpha(_fill, a, new Color(0.2f, 0.5f, 1f, 1f));
            if (_fade >= 1f) { Destroy(_root.gameObject); _root = null; enabled = false; }
        }

        private void OnDestroy()
        {
            if (_locked && _loco != null) _loco.enabled = true;
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
