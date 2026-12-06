using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The play button under a map in the Map Room: take me there.</summary>
    public class MapPlay : MonoBehaviour
    {
        public Pad pad;
        public Zone zone;
        private void Start() => pad.onPress = () => GameManager.Instance?.GoTo(zone);
    }
}
