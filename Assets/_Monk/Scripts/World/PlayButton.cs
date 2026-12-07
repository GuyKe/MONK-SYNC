using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The main menu's PLAY pad: slap it and you are taken into the game (the breakroom).</summary>
    public class PlayButton : MonoBehaviour
    {
        public Pad pad;
        public Transform destination;
        public string message = "MAINTENANCE BREAKROOM";

        private void Start() { if (pad != null) pad.onPress = Go; }

        private void Go()
        {
            var gm = GameManager.Instance;
            if (gm == null || destination == null || !gm.InGame) return;
            gm.TeleportTo(destination, 0.7f);
            gm.Notify(message);
        }
    }
}
