using System;
using Monk.Avatar;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The fur colour selector, on the locker wall.</summary>
    public class FurTerminal : MonoBehaviour
    {
        public ShapeText screen;
        public Pad padPrev, padNext;
        private void Start()
        {
            padPrev.onPress = () => Profile.SetFur((Profile.FurIndex + Profile.FurColours.Length - 1) % Profile.FurColours.Length);
            padNext.onPress = () => Profile.SetFur((Profile.FurIndex + 1) % Profile.FurColours.Length);
            Profile.Changed += Redraw;
            Redraw();
        }
        private void OnDestroy() => Profile.Changed -= Redraw;
        private void Redraw() { if (screen != null) screen.Text = "FUR COLOUR\n\n" + Profile.FurNames[Profile.FurIndex]; }
    }
}
