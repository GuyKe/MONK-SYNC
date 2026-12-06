using System.Collections.Generic;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// Open ceiling grates into the vent maze. A tall monster cannot fit in the ducts, but it can reach its claws up through a
    /// grate to snag you if you hover over one while it stands below.
    /// </summary>
    public class VentGrate : MonoBehaviour
    {
        private void OnEnable() => VentSystem.Grates.Add(this);
        private void OnDisable() => VentSystem.Grates.Remove(this);
    }
}
