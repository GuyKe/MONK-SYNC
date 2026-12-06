using System;
using UnityEngine;

namespace Monk.Core
{
    public enum NoiseKind { Voice, Glass, Splash, Landing, Loot, Other }

    /// <summary>Anything loud broadcasts here, and the monsters listen. Loudness is 0..1 (1 = a scream, glass breaking).</summary>
    public static class Noise
    {
        public static event Action<Vector3, float, NoiseKind> Heard;
        public static void Emit(Vector3 position, float loudness, NoiseKind kind) => Heard?.Invoke(position, Mathf.Clamp01(loudness), kind);
        /// <summary>How far a noise of this loudness carries (m).</summary>
        public static float Range(float loudness) => 6f + loudness * 44f;
    }
}
