using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// A real-time planar mirror (a hidden camera renders your reflection through the glass with an off-axis frustum). Put
    /// it on a Quad that faces out of the mirror. It only renders while you are close and in front of it.
    /// </summary>
    public class MirrorSurface : MonoBehaviour
    {
        public const int MirrorLayer = 29;
        public Renderer surface;
        public Material mirrorMaterial;
        public int textureHeight = 640;
        public float activeDistance = 10f;
        public Color background = new Color(0.1f, 0.12f, 0.1f);

        private Camera _cam, _viewer;
        private RenderTexture _rt;

        private void Start()
        {
            float aspect = Mathf.Abs(transform.lossyScale.x / transform.lossyScale.y);
            _rt = new RenderTexture(Mathf.Max(64, Mathf.RoundToInt(textureHeight * aspect)), textureHeight, 16) { name = "MirrorRT", antiAliasing = 1 };
            var go = new GameObject("MirrorCamera");
            _cam = go.AddComponent<Camera>();
            _cam.targetTexture = _rt;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = background;
            _cam.cullingMask = ~(1 << MirrorLayer);
            _cam.allowHDR = false; _cam.allowMSAA = false; _cam.enabled = false;
            // URP: no shadows, post-processing or extra textures for the mirror view (an off-axis frustum striped the shadow cascades)
            var urpType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (urpType != null)
            {
                var data = go.AddComponent(urpType);
                foreach (var prop in new[] { "renderShadows", "renderPostProcessing", "requiresDepthTexture", "requiresColorTexture" })
                    urpType.GetProperty(prop)?.SetValue(data, false);
            }
            var mat = new Material(mirrorMaterial) { mainTexture = _rt };
            mat.mainTextureScale = new Vector2(-1f, 1f);
            mat.mainTextureOffset = new Vector2(1f, 0f);
            surface.sharedMaterial = mat;
            surface.gameObject.layer = MirrorLayer;
        }

        private void OnDestroy() { if (_rt != null) _rt.Release(); }

        private void LateUpdate()
        {
            if (_cam == null) return;
            if (_viewer == null) _viewer = Camera.main;
            if (_viewer == null) { _cam.enabled = false; return; }
            Vector3 c = transform.position, n = -transform.forward, vu = transform.up, eye = _viewer.transform.position;
            float d = Vector3.Dot(eye - c, n);
            if (d < 0.05f || (eye - c).sqrMagnitude > activeDistance * activeDistance) { _cam.enabled = false; return; }
            float w = Mathf.Abs(transform.lossyScale.x), h = Mathf.Abs(transform.lossyScale.y);
            Vector3 eyeBehind = eye - 2f * d * n, vf = n, vr = Vector3.Cross(vu, vf);
            Vector3 pa = c - vr * (w * 0.5f) - vu * (h * 0.5f), pb = c + vr * (w * 0.5f) - vu * (h * 0.5f), pc = c - vr * (w * 0.5f) + vu * (h * 0.5f);
            float l = Vector3.Dot(vr, pa - eyeBehind), r = Vector3.Dot(vr, pb - eyeBehind), b = Vector3.Dot(vu, pa - eyeBehind), t = Vector3.Dot(vu, pc - eyeBehind);
            _cam.transform.SetPositionAndRotation(eyeBehind, Quaternion.LookRotation(vf, vu));
            _cam.nearClipPlane = d; _cam.farClipPlane = 60f;
            _cam.projectionMatrix = Matrix4x4.Frustum(l, r, b, t, d, 60f);
            _cam.enabled = true;
        }
    }
}
