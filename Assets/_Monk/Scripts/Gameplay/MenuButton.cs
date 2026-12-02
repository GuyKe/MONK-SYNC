using Monk.Audio;
using Monk.Locomotion;
using Monk.World;
using UnityEngine;

namespace Monk.Gameplay
{
    /// <summary>A big button in the menu hall, the shop and the lobby. Slap it with a hand.</summary>
    public class MenuButton : MonoBehaviour, IHandPressable
    {
        public enum Action
        {
            PlayRegular, OpenLobby, Volume, Speed,
            ShopCategory, ShopPrev, ShopNext, ShopBuy,
            VoteMode, VoteLevel, LobbyStart, LobbyBack,
        }

        public Action action;
        public int arg;
        public GameSettings settings;
        public CosmeticShop shop;
        public LobbyVote lobby;
        public TextMesh label;

        private float _next;

        private void Start() => Refresh();

        public void Press(HandContactEvent contact)
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.6f;
            AudioSource.PlayClipAtPoint(ProceduralAudio.Click(), transform.position, 0.8f);
            HapticFeedback.Pulse(0.4f, 0.06f);
            var flow = GameFlow.Instance;
            switch (action)
            {
                case Action.PlayRegular: flow?.Launch(GameFlow.Level.Zero, false); break;
                case Action.OpenLobby: flow?.Launch(GameFlow.Level.Lobby, false); break;
                case Action.Volume: settings?.CycleVolume(); break;
                case Action.Speed: settings?.CycleSpeed(); break;
                case Action.ShopCategory: shop?.NextCategory(); break;
                case Action.ShopPrev: shop?.Step(-1); break;
                case Action.ShopNext: shop?.Step(1); break;
                case Action.ShopBuy: shop?.BuyOrEquip(); break;
                case Action.VoteMode: lobby?.VoteMode(arg); break;
                case Action.VoteLevel: lobby?.VoteLevel(arg); break;
                case Action.LobbyStart: lobby?.Launch(); break;
                case Action.LobbyBack: flow?.Launch(GameFlow.Level.Menu, false); break;
            }
            Refresh();
        }

        private void Refresh()
        {
            if (label == null || settings == null) return;
            if (action == Action.Volume) label.text = settings.VolumeLabel;
            else if (action == Action.Speed) label.text = settings.SpeedLabel;
        }
    }
}
