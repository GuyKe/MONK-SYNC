using Monk.Core;
using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The maps gallery: slap SELECT under a picture to choose the level the breakroom elevator goes to.</summary>
    public class MapSelector : MonoBehaviour
    {
        public Pad[] selectPads;
        public string[] titles;
        public Renderer[] frames;
        public ShapeText selectedText;
        public Material frameOff, frameOn;

        private void Start()
        {
            for (int i = 0; i < selectPads.Length; i++) { int k = i; selectPads[i].onPress = () => Choose(k); }
            Refresh();
        }

        private void Choose(int i)
        {
            GameSettings.Level = i;
            Refresh();
            GameManager.Instance?.Notify("MAP: " + titles[i]);
        }

        private void Refresh()
        {
            for (int i = 0; i < frames.Length; i++) if (frames[i] != null) frames[i].sharedMaterial = i == GameSettings.Level ? frameOn : frameOff;
            if (selectedText != null) selectedText.Text = "SELECTED: " + titles[Mathf.Clamp(GameSettings.Level, 0, titles.Length - 1)];
        }
    }
}
