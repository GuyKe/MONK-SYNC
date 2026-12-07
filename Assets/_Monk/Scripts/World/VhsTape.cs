using Monk.Core;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>A labelled VHS tape on the shelf. Slap it and it slides into the VCR to load that level.</summary>
    public class VhsTape : MonoBehaviour, IHandPressable
    {
        public VhsDeck deck;
        public int index;
        public string title = "";
        [HideInInspector] public Vector3 shelfPos;
        [HideInInspector] public Quaternion shelfRot;
        public void Press(HandContactEvent e) => deck.Insert(this);
    }
}
