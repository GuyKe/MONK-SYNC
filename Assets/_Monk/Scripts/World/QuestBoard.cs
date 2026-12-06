using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The daily quest board.</summary>
    public class QuestBoard : MonoBehaviour
    {
        public TextMesh screen;
        public Pad[] claim = new Pad[4];

        public static readonly string[] Names = { "RECYCLE 3 LOOT", "SMASH 2 WINDOWS", "CROSS THE ABYSS", "FINISH THE COURSE" };
        public static readonly int[] Targets = { 3, 2, 1, 1 };
        public static readonly int[] Rewards = { 80, 60, 120, 40 };

        private void Start()
        {
            for (int i = 0; i < 4; i++)
            {
                int q = i;
                claim[i].onPress = () =>
                {
                    if (Profile.QuestProgress(q) >= Targets[q] && !Profile.QuestClaimed(q)) { Profile.QuestClaim(q); Profile.AddCoins(Rewards[q]); Profile.AddXp(Rewards[q] / 2); GameManager.Instance?.Notify("QUEST  +" + Rewards[q]); }
                };
            }
            Profile.Changed += Redraw;
            Redraw();
        }
        private void OnDestroy() => Profile.Changed -= Redraw;
        private void Redraw()
        {
            if (screen == null) return;
            string s = "DAILY QUESTS\n";
            for (int i = 0; i < 4; i++)
            {
                int p = Mathf.Min(Profile.QuestProgress(i), Targets[i]);
                s += "\n" + (i + 1) + ". " + Names[i] + "  " + p + "/" + Targets[i] + (Profile.QuestClaimed(i) ? "  DONE" : p >= Targets[i] ? "  CLAIM +" + Rewards[i] : "  +" + Rewards[i]);
            }
            screen.text = s;
        }
    }
}
