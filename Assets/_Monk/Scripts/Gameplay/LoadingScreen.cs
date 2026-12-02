using System.Collections;
using Monk.Cosmetics;
using Monk.World;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>
    /// The loading screen: a picture of the character and a loading bar on a plain background. Shown at the start of
    /// the game while the world settles and you are placed at your start. Your camera only sees this until it is done.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        public Camera cam;
        public AvatarCosmetics cosmetics;
        public RandomSpawn spawn;
        public float minSeconds = 3f;

        public const int ScreenLayer = 29;
        public static bool Active { get; private set; }

        private IEnumerator Start()
        {
            Active = true;
            if (cam == null) cam = Camera.main;
            while (cosmetics != null && cosmetics.Mats == null) yield return null;

            int oldMask = cam.cullingMask;
            var oldFlags = cam.clearFlags;
            Color oldBg = cam.backgroundColor;
            cam.cullingMask = 1 << ScreenLayer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.045f, 0.05f);

            // Everything hangs in front of where you were looking when the game started.
            var root = new GameObject("Loading Screen") { layer = ScreenLayer }.transform;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-3f) fwd = Vector3.forward;
            root.position = cam.transform.position + fwd.normalized * 1.6f;
            root.rotation = Quaternion.LookRotation(fwd);

            var mats = cosmetics != null ? cosmetics.Mats : HazmatModel.CreateMats(null);
            var fig = HazmatModel.BuildFigure(root, mats, ScreenLayer);
            fig.root.localPosition = new Vector3(0f, 0.08f, 0f);
            fig.root.localRotation = Quaternion.Euler(0f, 180f, 0f);
            fig.root.localScale = Vector3.one * 0.85f;

            var barMat = new Material(mats.tape) { color = new Color(0.16f, 0.17f, 0.18f) };
            var fillMat = new Material(mats.tape) { color = new Color(0.9f, 0.7f, 0.15f) };
            HazmatModel.Prim(PrimitiveType.Cube, root, new Vector3(0f, -0.82f, 0.01f), new Vector3(1.2f, 0.07f, 0.01f), barMat, ScreenLayer);
            var fill = HazmatModel.Prim(PrimitiveType.Cube, root, new Vector3(-0.6f, -0.82f, 0f), new Vector3(0.001f, 0.05f, 0.01f), fillMat, ScreenLayer);
            var label = new GameObject("Label") { layer = ScreenLayer };
            label.transform.SetParent(root, false);
            label.transform.localPosition = new Vector3(0f, -0.93f, 0f);
            var tm = label.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = "LOADING";
            tm.fontSize = 64;
            tm.characterSize = 0.018f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.8f, 0.85f, 0.9f);
            label.layer = ScreenLayer;

            float t = 0f;
            float shown = 0f;
            while (true)
            {
                t += Time.unscaledDeltaTime;
                float target = Mathf.Clamp01(t / minSeconds);
                if (spawn != null && !spawn.Done) target = Mathf.Min(target, 0.9f);   // wait for the start spot
                shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 0.6f);
                float w = Mathf.Max(0.001f, 1.16f * shown);
                fill.transform.localScale = new Vector3(w, 0.05f, 0.01f);
                fill.transform.localPosition = new Vector3(-0.58f + w * 0.5f, -0.82f, 0f);
                fig.root.localRotation = Quaternion.Euler(0f, 180f + Mathf.Sin(t * 0.8f) * 18f, 0f);
                if (shown >= 1f) break;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.25f);

            cam.cullingMask = oldMask;
            cam.clearFlags = oldFlags;
            cam.backgroundColor = oldBg;
            Destroy(root.gameObject);
            Active = false;
        }

        private void OnDestroy() => Active = false;
    }
}
