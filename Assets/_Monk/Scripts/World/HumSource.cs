using Monk.Core;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A looping appliance sound that only exists inside the safe room (fridge hum, vending hum, radio static).</summary>
    public class HumSource : MonoBehaviour
    {
        public enum Kind { Fridge, Vending, RadioStatic }
        public Kind kind;
        public float volume = 0.5f, range = 9f;

        private void Start()
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.clip = kind == Kind.RadioStatic ? Sfx.Hiss() : Sfx.Hum();
            a.loop = true; a.spatialBlend = 1f; a.minDistance = 0.8f; a.maxDistance = range; a.rolloffMode = AudioRolloffMode.Linear;
            a.volume = volume; a.pitch = kind == Kind.Vending ? 1.5f : kind == Kind.RadioStatic ? 0.9f : 1f;
            a.time = Random.value * 0.5f;
            a.Play();
        }
    }
}
