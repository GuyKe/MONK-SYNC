using Monk.Gameplay;
using Monk.World;
using UnityEngine;

namespace Monk.EditorTools
{
    /// <summary>The lobby for 'Backrooms with...': Level 0 walls, vote pads for the mode and the level, and a START button.</summary>
    public static partial class MapBuilder
    {
        private static readonly Vector3 LobbyOrigin = new Vector3(4000f, 0f, -4000f);
        private static Transform _lobbySpawn;
        private static Bounds _lobbyBounds;
        private static LobbyVote _lobby;

        private static void BuildLobby()
        {
            var root = new GameObject("Lobby").transform;
            root.SetParent(_root, false);
            var sp = root.gameObject.AddComponent<SurfaceProperties>();
            sp.kind = SurfaceKind.Carpet; sp.slipPercentage = 0.02f;
            Vector3 o = LobbyOrigin;
            var wall = M.Wallpapers[0];
            MRoom(root, o, -10f, -8f, 10f, 8f);
            MWall(root, o, -10, 8, 10, 8, wall); MWall(root, o, -10, -8, 10, -8, wall);
            MWall(root, o, -10, -8, -10, 8, wall); MWall(root, o, 10, -8, 10, 8, wall);

            var vote = root.gameObject.AddComponent<LobbyVote>();
            vote.padOff = Tinted(M.Plastic, new Color(0.85f, 0.78f, 0.45f));
            vote.padOn = Tinted(M.Plastic, new Color(0.3f, 0.85f, 0.4f));
            _lobby = vote;
            var ink = new Color(0.25f, 0.2f, 0.05f);

            MenuText(root, "LOBBY", o + new Vector3(0f, 3.0f, 7.82f), 0.06f, FaceSouth, ink);
            vote.summary = MenuText(root, "", o + new Vector3(0f, 2.0f, 7.82f), 0.022f, FaceSouth, new Color(0.3f, 0.25f, 0.08f));

            // Modes on the west wall.
            MenuText(root, "VOTE: MODE", o + new Vector3(-9.85f, 2.7f, 0f), 0.04f, FaceEast, ink);
            var m0 = MenuBtn(root, "WITH A GUN", o + new Vector3(-9.88f, 1.3f, -2.2f), new Vector3(0.2f, 0.9f, 3.4f), FaceEast, MenuButton.Action.VoteMode, 0.028f, 0);
            var m1 = MenuBtn(root, "REGULAR", o + new Vector3(-9.88f, 1.3f, 2.2f), new Vector3(0.2f, 0.9f, 3.4f), FaceEast, MenuButton.Action.VoteMode, 0.028f, 1);
            vote.modePads = new[] { m0.GetComponent<Renderer>(), m1.GetComponent<Renderer>() };

            // Levels on the east wall.
            MenuText(root, "VOTE: LEVEL", o + new Vector3(9.85f, 2.7f, 0f), 0.04f, FaceWest, ink);
            string[] names = { "LEVEL 0", "THE VILLAGE", "LEVEL 37" };
            var lp = new Renderer[3];
            for (int i = 0; i < 3; i++)
                lp[i] = MenuBtn(root, names[i], o + new Vector3(9.88f, 1.3f, -3.8f + i * 3.8f), new Vector3(0.2f, 0.9f, 3.2f), FaceWest, MenuButton.Action.VoteLevel, 0.026f, i).GetComponent<Renderer>();
            vote.levelPads = lp;

            MenuBtn(root, "START", o + new Vector3(0f, 0.9f, 7.85f), new Vector3(3f, 0.8f, 0.2f), FaceSouth, MenuButton.Action.LobbyStart, 0.05f);
            MenuBtn(root, "BACK", o + new Vector3(6.5f, 0.9f, 7.85f), new Vector3(2f, 0.6f, 0.2f), FaceSouth, MenuButton.Action.LobbyBack, 0.035f);

            var spawn = new GameObject("Lobby Spawn");
            spawn.transform.SetParent(root, false);
            spawn.transform.SetPositionAndRotation(o + new Vector3(0f, 0.05f, -5.5f), Quaternion.identity);
            _lobbySpawn = spawn.transform;
            _lobbyBounds = new Bounds(o + new Vector3(0f, 1.5f, 0f), new Vector3(26f, 14f, 22f));
        }
    }
}
