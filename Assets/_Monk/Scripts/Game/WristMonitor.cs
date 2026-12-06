using Monk.Core;
using UnityEngine;

namespace Monk.Game
{
    /// <summary>The wrist monitor's screen: level, coins, what you carry, notices, and the sonar cooldown in monster mode.</summary>
    public class WristMonitor : MonoBehaviour
    {
        public ShapeText text;
        private PlayerMonster _monster;
        private float _next;

        private void Update()
        {
            if (text == null || Time.time < _next) return;
            _next = Time.time + 0.2f;
            var gm = GameManager.Instance;
            var inv = Inventory.Instance;
            string s = "LV " + Profile.Level + "   $" + Profile.Coins;
            if (inv != null && inv.Count > 0) s += "\nLOOT " + inv.Count + "  ($" + inv.Value + ")";
            if (inv != null && inv.Keycards > 0) s += "\nKEYCARD";
            if (gm != null)
            {
                if (_monster == null) _monster = gm.GetComponent<PlayerMonster>();
                if (gm.ModeActive) s += "\n" + Mathf.CeilToInt(gm.ModeTimeLeft) + "s";
                if (_monster != null && _monster.Active) s += "\nSONAR " + (_monster.SonarReadyIn <= 0f ? "READY" : Mathf.CeilToInt(_monster.SonarReadyIn) + "s");
                if (Time.time < gm.NoticeUntil) s += "\n" + gm.LastNotice;
            }
            text.Text = s;
        }
    }
}
