using System;
using System.Collections;
using System.Collections.Generic;
using Monk.Avatar;
using Monk.Core;
using Monk.Locomotion;
using Monk.Monsters;
using Monk.World;
using UnityEngine;

namespace Monk.Game
{
    /// <summary>A black quad in front of the eyes, for fades.</summary>
    public class ScreenFade : MonoBehaviour
    {
        public Renderer quad;
        private Material _mat;

        private void Awake()
        {
            _mat = new Material(quad.sharedMaterial);
            quad.sharedMaterial = _mat;
            Set(0f);
        }

        private void Set(float a) { _mat.color = new Color(0f, 0f, 0f, a); quad.enabled = a > 0.002f; }

        public IEnumerator To(float target, float seconds)
        {
            float from = _mat.color.a;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                Set(Mathf.Lerp(from, target, t / seconds));
                yield return null;
            }
            Set(target);
        }
    }
}
