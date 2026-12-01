using System.Collections;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>A black quad just in front of the eyes, faded in and out (sleeping).</summary>
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        public Renderer quad;

        private Material _mat;

        private void Awake()
        {
            Instance = this;
            _mat = quad.material;
            Set(0f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Set(float a)
        {
            _mat.color = new Color(0f, 0f, 0f, a);
            quad.enabled = a > 0.001f;
        }

        public IEnumerator Fade(float to, float seconds)
        {
            float from = _mat.color.a;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Set(Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            Set(to);
        }
    }
}
