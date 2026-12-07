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

            // arms: walk along each arm from the shoulder to the hand; the first point already in the doorway is where the leaf bites,
            // so a hand in the gap loses the hand, a forearm in the gap loses the forearm, and so on up the arm
            var rig = gm.avatar.Rig;
            foreach (var side in new[] { HandSide.Left, HandSide.Right })
            {
                if (gm.avatar.IsArmLost(side)) continue;
                Vector3 sh = rig.bodyRoot.TransformPoint(side == HandSide.Left ? rig.shoulderL : rig.shoulderR);
                Vector3 hd = (side == HandSide.Left ? gm.avatar.HandL : gm.avatar.HandR).position;
                const int N = 14;
                for (int i = 1; i <= N; i++)
                {
                    float f = i / (float)N;
                    Vector3 w = Vector3.Lerp(sh, hd, f), p = transform.InverseTransformPoint(w);
                    float reach = f > 0.9f ? 0.2f : 0.1f;     // the hand itself is pushed away from the leaf a little before it touches
                    if (InSlot(p, 0.1f) && Mathf.Abs(p.x) + reach >= _g && Mathf.Abs(p.x) < _g + 0.6f)
                    {
                        CrushArm(gm, side, Mathf.Clamp(f - 0.02f, 0.05f, 0.95f), w);
                        break;
                    }
                }
            }
        }

        private void CrushArm(GameManager gm, HandSide side, float keep, Vector3 pos)
        {
            float lost = 1f - keep;      // the more arm was in the door, the more blood
            Vector3 across = transform.right * (transform.InverseTransformPoint(pos).x >= 0f ? -1f : 1f);
            Gore.Burst(pos, across + Vector3.up * 0.6f, Mathf.RoundToInt(60 + 160 * lost), 5f);
            Gore.Burst(pos, -across + Vector3.up * 0.6f, Mathf.RoundToInt(30 + 80 * lost), 4f);
            Gore.Burst(pos, Vector3.up, 40, 3f);
            Gore.Pool(new Vector3(pos.x, transform.position.y, pos.z), 0.5f + 0.7f * lost);
            SplatSlabs(pos);
            AudioSource.PlayClipAtPoint(_crunch, pos, 1f);
            Haptics.Pulse(side == HandSide.Left ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand, 1f, 1f);
            var arm = side == HandSide.Left ? gm.avatar.Rig.armL : gm.avatar.Rig.armR;
            Vector3 sh = gm.avatar.Rig.bodyRoot.TransformPoint(side == HandSide.Left ? gm.avatar.Rig.shoulderL : gm.avatar.Rig.shoulderR);
            Ragdoll.SpawnSeveredArm(gm.avatar, sh, arm.elbow.position, (side == HandSide.Left ? gm.avatar.HandL : gm.avatar.HandR).position, keep, across * 2.5f + Vector3.up * 1.5f, gm.locomotion.bodyCollider);
            gm.avatar.LoseArm(side, keep);
            if (gm.avatar.BothArmsLost) gm.ForceDown("Bled out", 2.5f);
        }

        private void Split(GameManager gm, Vector3 pos)
        {
            _killed = true;
            Vector3 side = transform.right;
            Gore.Burst(pos, side + Vector3.up * 0.5f, 140, 7f);
            Gore.Burst(pos, -side + Vector3.up * 0.5f, 140, 7f);
            Gore.Burst(pos, Vector3.up, 80, 4f);
            Ragdoll.SpawnHalves(gm.avatar, gm.locomotion.BodyPosition, gm.Head.position, side, gm.locomotion.bodyCollider);
            Gore.Pool(new Vector3(pos.x, transform.position.y, pos.z), 1.6f);
            SplatSlabs(pos);
            AudioSource.PlayClipAtPoint(_crunch, pos, 1f);
            AudioSource.PlayClipAtPoint(Sfx.Splash(), pos, 1f);
            gm.avatar.SetVisible(false);
            gm.Notify("CUT IN HALF");
            gm.ForceDown("Cut in half", 1.8f, false);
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
