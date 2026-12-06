using UnityEngine;

namespace Monk.World
{
    /// <summary>Spins its object: turbine blades, warning beacons, reactor rings, valve wheels.</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 60f;
        private void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
