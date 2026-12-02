using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>
    /// The lobby: vote for a mode and for a level, then start. (You are the only voter for now, so your vote wins.)
    /// Modes: 0 = Backrooms with a gun, 1 = regular Backrooms. Levels: 0 = Level 0, 1 = the village, 2 = Level 37.
    /// </summary>
    public class LobbyVote : MonoBehaviour
    {
        public Renderer[] modePads, levelPads;
        public Material padOn, padOff;
        public TextMesh summary;

        public int Mode { get; private set; }
        public int Level { get; private set; }

        public static readonly string[] ModeNames = { "BACKROOMS WITH A GUN", "REGULAR BACKROOMS" };
        public static readonly string[] LevelNames = { "LEVEL 0", "THE VILLAGE", "LEVEL 37  POOLROOMS" };

        private void Start() => Refresh();

        public void VoteMode(int i) { Mode = i; Refresh(); }
        public void VoteLevel(int i) { Level = i; Refresh(); }

        public void Launch()
        {
            if (GameFlow.Instance == null) return;
            var target = Level == 0 ? GameFlow.Level.Zero : Level == 1 ? GameFlow.Level.Village : GameFlow.Level.Pool;
            GameFlow.Instance.Launch(target, Mode == 0);
        }

        private void Refresh()
        {
            for (int i = 0; i < modePads.Length; i++) modePads[i].sharedMaterial = i == Mode ? padOn : padOff;
            for (int i = 0; i < levelPads.Length; i++) levelPads[i].sharedMaterial = i == Level ? padOn : padOff;
            if (summary != null)
                summary.text = "MODE VOTES\n" + ModeNames[0] + "  " + (Mode == 0 ? 1 : 0) + "\n" + ModeNames[1] + "  " + (Mode == 1 ? 1 : 0) +
                               "\n\nLEVEL VOTES\n" + LevelNames[0] + "  " + (Level == 0 ? 1 : 0) + "\n" + LevelNames[1] + "  " + (Level == 1 ? 1 : 0) +
                               "\n" + LevelNames[2] + "  " + (Level == 2 ? 1 : 0);
        }
    }
}
