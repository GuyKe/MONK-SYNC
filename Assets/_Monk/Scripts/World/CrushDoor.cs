using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// A two-leaf door that opens and slams shut on a timer, with a warning light and alarm first. Be in the way when it closes and it kills:
    /// fully in the gap you are cut in half; an arm in the gap is crushed and the bone shows. The door is a local frame: leaves slide along
    /// local X, you walk through along local Z.
    /// </summary>
    public class CrushDoor : MonoBehaviour
    {
        public Transform left, right;
        public Renderer[] lamps;
        public Material lampGreen, lampRed, lampOff;
        public float openHalfGap = 1.5f, slabWidth = 2f, thickness = 0.45f, height = 3.4f;
        public float openTime = 4.5f, warnTime = 1.6f, closeTime = 1f, closedTime = 2.2f, reopenTime = 1.6f;

        private enum State { Open, Warn, Closing, Closed, Opening }
        private State _s = State.Open;
        private float _t, _g, _beep;
        private bool _killed;
        private AudioClip _beepClip, _crunch, _slam;

        private void Start()
        {
            _g = openHalfGap;
            _beepClip = Sfx.Alarm(); _crunch = Sfx.Crunch(); _slam = Sfx.Slam();
            Place(); SetLamps(lampGreen);
        }

        private void SetLamps(Material m) { if (lamps != null) foreach (var l in lamps) if (l != null && m != null) l.sharedMaterial = m; }

        private void Place()
        {
            if (left != null) left.localPosition = new Vector3(-(_g + slabWidth * 0.5f), height * 0.5f, 0f);
            if (right != null) right.localPosition = new Vector3(_g + slabWidth * 0.5f, height * 0.5f, 0f);
        }

        private void Go(State s) { _s = s; _t = 0f; }

        private void Update()
        {
            _t += Time.deltaTime;
            switch (_s)
            {
                case State.Open:
                    _g = openHalfGap; _killed = false;
                    if (_t > openTime) { Go(State.Warn); _beep = 0f; }
                    break;
                case State.Warn:
                    SetLamps(Mathf.Repeat(_t, 0.4f) < 0.2f ? lampRed : lampOff);
                    _beep -= Time.deltaTime;
                    if (_beep <= 0f) { AudioSource.PlayClipAtPoint(_beepClip, transform.position + Vector3.up * 3f, 0.9f); _beep = 0.4f; }
                    if (_t > warnTime) { Go(State.Closing); SetLamps(lampRed); }
                    break;
                case State.Closing:
                    _g = openHalfGap * (1f - Mathf.Clamp01(_t / closeTime));
                    Check();
                    if (_t >= closeTime)
                    {
                        _g = 0f; Go(State.Closed);
                        AudioSource.PlayClipAtPoint(_slam, transform.position + Vector3.up, 1f);
                        Noise.Emit(transform.position, 1f, NoiseKind.Other);
                    }
                    break;
                case State.Closed:
                    if (_t > closedTime) Go(State.Opening);
                    break;
                case State.Opening:
                    _g = openHalfGap * Mathf.SmoothStep(0f, 1f, _t / reopenTime);
                    if (_t >= reopenTime) { Go(State.Open); SetLamps(lampGreen); }
                    break;
            }
            Place();
        }

        private bool InSlot(Vector3 p, float r) => Mathf.Abs(p.z) < thickness * 0.5f + r && p.y > -0.3f && p.y < height + 0.2f;

        private void Check()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.InGame || _killed) return;
            var loco = gm.locomotion;
            Vector3 body = transform.InverseTransformPoint(loco.BodyPosition), head = transform.InverseTransformPoint(gm.Head.position);
            float br = loco.profile != null ? loco.profile.bodyRadius : 0.3f;
            bool bodyCaught = InSlot(body, br) && Mathf.Abs(body.x) < br * 0.9f && _g < br + 0.05f;
            bool headCaught = InSlot(head, 0.15f) && Mathf.Abs(head.x) < 0.14f && _g < 0.25f;
            if (bodyCaught || headCaught) { Split(gm, bodyCaught ? loco.BodyPosition : gm.Head.position); return; }

            foreach (var side in new[] { HandSide.Left, HandSide.Right })
            {
                Transform hand = side == HandSide.Left ? gm.avatar.HandL : gm.avatar.HandR;
                if (hand == null || hand.GetComponent<CrushedArm>() != null) continue;
                Vector3 p = transform.InverseTransformPoint(hand.position);
                if (InSlot(p, 0.1f) && Mathf.Abs(p.x) + 0.1f >= _g && Mathf.Abs(p.x) < _g + 0.6f) CrushHand(gm, side, hand);
            }
        }

        private void CrushHand(GameManager gm, HandSide side, Transform hand)
        {
            Vector3 pos = hand.position;
            Vector3 across = transform.right * (transform.InverseTransformPoint(pos).x >= 0f ? -1f : 1f);
            Gore.Burst(pos, across + Vector3.up * 0.6f, 90, 5f);
            Gore.Burst(pos, -across + Vector3.up * 0.6f, 40, 4f);
            SplatSlabs(pos);
            AudioSource.PlayClipAtPoint(_crunch, pos, 1f);
            Haptics.Pulse(side == HandSide.Left ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand, 1f, 1f);
            CrushedArm.Attach(hand, 60f);
            gm.Notify("ARM CRUSHED");
        }

        private void Split(GameManager gm, Vector3 pos)
        {
            _killed = true;
            Vector3 side = transform.right;
            Gore.Burst(pos, side + Vector3.up * 0.5f, 140, 7f);
            Gore.Burst(pos, -side + Vector3.up * 0.5f, 140, 7f);
            Gore.Burst(pos, Vector3.up, 80, 4f);
            Gore.Halves(pos, side, gm.avatar.Materials != null ? gm.avatar.Materials.fur : Gore.Meat);
            Gore.Pool(new Vector3(pos.x, transform.position.y, pos.z), 1.6f);
            SplatSlabs(pos);
            AudioSource.PlayClipAtPoint(_crunch, pos, 1f);
            AudioSource.PlayClipAtPoint(Sfx.Splash(), pos, 1f);
            gm.avatar.SetVisible(false);
            gm.Notify("CUT IN HALF");
            gm.ForceDown("Cut in half", 1.8f);
            Invoke(nameof(ShowAvatar), 3f);
        }

        private void ShowAvatar() { var gm = GameManager.Instance; if (gm != null) gm.avatar.SetVisible(true); }

        private void SplatSlabs(Vector3 worldPos)
        {
            float y = Mathf.Clamp(transform.InverseTransformPoint(worldPos).y, 0.3f, height - 0.3f);
            if (left != null) Gore.Splat(left, transform.TransformPoint(new Vector3(-_g, y, 0f)), transform.right, 0.35f);
            if (right != null) Gore.Splat(right, transform.TransformPoint(new Vector3(_g, y, 0f)), -transform.right, 0.35f);
        }
    }
}
