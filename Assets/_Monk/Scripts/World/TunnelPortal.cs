using Monk.Game;
using UnityEngine;

namespace Monk.World
{
    /// <summary>The far end of a tunnel: walk into this box and you come out at the destination (the other side of the map), after a short fade.</summary>
    public class TunnelPortal : MonoBehaviour
    {
        public Transform destination;
        public Vector3 size = new Vector3(3f, 3f, 1.5f);
        public string message = "";
        private float _cool;

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || destination == null || !gm.InGame || Time.time < _cool) return;
            Vector3 p = transform.InverseTransformPoint(gm.Head.position);
            if (Mathf.Abs(p.x) < size.x * 0.5f && Mathf.Abs(p.y) < size.y * 0.5f && Mathf.Abs(p.z) < size.z * 0.5f)
            {
                _cool = Time.time + 4f;
                gm.TeleportTo(destination, 0.6f);
                if (!string.IsNullOrEmpty(message)) gm.Notify(message);
            }
        }
    }
}
