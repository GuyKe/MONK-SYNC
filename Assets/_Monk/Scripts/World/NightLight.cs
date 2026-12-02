using System.Collections.Generic;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A lamp in a house or beside the path. Only the nearest few are real lights, switched on after dusk.</summary>
    public class NightLight : MonoBehaviour
    {
        public static readonly List<NightLight> All = new List<NightLight>();

        public Light lamp;
        public float intensity = 1.5f;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void Set(bool on, float level)
        {
            if (lamp == null) return;
            lamp.enabled = on;
            lamp.intensity = intensity * level;
        }
    }
}
