using System.Collections.Generic;
using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>Drives the zone blending each frame.</summary>
    public class ZoneDriver : MonoBehaviour
    {
        public Transform head;
        public Light sun;
        private Camera _cam;
        private void Start() => _cam = head.GetComponent<Camera>();
        private void Update() => ZoneAtmosphere.Tick(head.position, _cam, sun);
    }
}
