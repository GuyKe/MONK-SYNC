using Monk.Core;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The sound of a hand slapping a surface depends on what it hits (concrete, grated metal, wood, glass, slime...).</summary>
    public class HandSlapAudio : MonoBehaviour
    {
        public ArmLocomotion locomotion;
        private float _next;

        private void OnEnable() { if (locomotion != null) locomotion.HandContacted += OnContact; }
        private void OnDisable() { if (locomotion != null) locomotion.HandContacted -= OnContact; }

        private void OnContact(HandContactEvent e)
        {
            if (Time.time < _next || e.speed < 0.7f) return;
            _next = Time.time + 0.06f;
            var kind = e.surface != null ? e.surface.kind : SurfaceKind.Concrete;
            AudioClip clip;
            switch (kind)
            {
                case SurfaceKind.Metal: clip = Sfx.SlapMetal(); break;
                case SurfaceKind.MetalGrate: clip = Sfx.SlapGrate(); break;
                case SurfaceKind.Wood: case SurfaceKind.Crate: clip = Sfx.SlapWood(); break;
                case SurfaceKind.Glass: clip = Sfx.SlapGlass(); break;
                case SurfaceKind.SlipperySlime: case SurfaceKind.Water: clip = Sfx.SlapSlime(); break;
                default: clip = Sfx.SlapConcrete(); break;
            }
            float v = Mathf.Clamp(e.speed / 5f, 0.15f, 0.8f);
            AudioSource.PlayClipAtPoint(clip, e.point, v);
            if (e.speed > 3.5f) Noise.Emit(e.point, Mathf.Clamp01((e.speed - 3f) / 8f) * 0.3f, NoiseKind.Other);   // a hard slap carries a little
        }
    }
}
