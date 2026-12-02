using System;
using System.Collections.Generic;
using Monk.Cosmetics;
using Monk.Locomotion;
using UnityEngine;
using UnityEngine.XR;

namespace Monk.Gameplay
{
    /// <summary>
    /// Press X (left controller) for the main menu: a panel floating in front of you with your character on it, the
    /// customisation rows (suit, visor, hat, badge) and Resume. The game is paused while it is open. You press buttons by
    /// poking them with your fingertips.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public ArmLocomotion locomotion;
        public AvatarCosmetics cosmetics;
        public float distance = 0.75f;

        public static bool IsOpen { get; private set; }

        private sealed class Btn
        {
            public Transform t;
            public Vector2 half;
            public Action act;
            public Renderer r;
            public float flash;
        }

        private readonly List<Btn> _buttons = new List<Btn>();
        private readonly TextMesh[] _values = new TextMesh[4];
        private Transform _panel, _figureRoot;
        private HazmatModel.Figure _figure;
        private GameObject _hat, _badge;
        private Material _bg, _btn, _btnHot;
        private float _prevScale = 1f;
        private bool _xHeld;
        private readonly bool[] _armed = { true, true };

        private static readonly CosmeticSlot[] Rows = { CosmeticSlot.Suit, CosmeticSlot.Visor, CosmeticSlot.Hat, CosmeticSlot.Badge };

        private void Update()
        {
            if (LoadingScreen.Active) return;
            bool x = false;
            var dev = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (dev.isValid) dev.TryGetFeatureValue(CommonUsages.primaryButton, out x);
            if (x && !_xHeld) Toggle();
            _xHeld = x;

            if (!IsOpen || _panel == null) return;
            if (_figureRoot != null)
                _figureRoot.localRotation = Quaternion.Euler(0f, 180f + Mathf.Sin(Time.unscaledTime * 0.9f) * 40f, 0f);
            Poke(0, locomotion.leftVisual);
            Poke(1, locomotion.rightVisual);
            foreach (var b in _buttons)
            {
                b.flash = Mathf.Max(0f, b.flash - Time.unscaledDeltaTime * 4f);
                b.r.sharedMaterial = b.flash > 0f ? _btnHot : _btn;
            }
        }

        public void Toggle()
        {
            if (IsOpen) Close(); else Open();
        }

        private void Open()
        {
            if (cosmetics == null || cosmetics.Mats == null || locomotion == null) return;
            if (_panel == null) BuildPanel();
            Transform head = locomotion.head;
            Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-3f) fwd = Vector3.forward;
            fwd.Normalize();
            _panel.position = head.position + fwd * distance + Vector3.down * 0.05f;
            _panel.rotation = Quaternion.LookRotation(fwd);
            _panel.gameObject.SetActive(true);
            RefreshValues();
            IsOpen = true;
            _prevScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            _armed[0] = _armed[1] = false;
        }

        private void Close()
        {
            IsOpen = false;
            Time.timeScale = _prevScale;
            if (_panel != null) _panel.gameObject.SetActive(false);
            // The hands moved a lot while the game was paused: re-seed them so nothing gets shoved.
            locomotion.Teleport(locomotion.head.position);
        }

        private void OnDestroy()
        {
            if (IsOpen) { IsOpen = false; Time.timeScale = _prevScale; }
        }

        // ------------------------------------------------------------------ poking

        private void Poke(int side, Transform hand)
        {
            if (hand == null) return;
            Vector3 tip = _panel.InverseTransformPoint(hand.position + hand.forward * 0.13f);
            bool front = tip.z < -0.07f;
            if (front) { _armed[side] = true; return; }
            if (!_armed[side] || tip.z > 0.05f) return;
            foreach (var b in _buttons)
            {
                Vector3 p = b.t.localPosition;
                if (Mathf.Abs(tip.x - p.x) < b.half.x && Mathf.Abs(tip.y - p.y) < b.half.y)
                {
                    _armed[side] = false;
                    b.flash = 1f;
                    b.act();
                    var dev = InputDevices.GetDeviceAtXRNode(side == 0 ? XRNode.LeftHand : XRNode.RightHand);
                    if (dev.isValid) dev.SendHapticImpulse(0, 0.5f, 0.06f);
                    return;
                }
            }
        }

        // ------------------------------------------------------------------ panel

        private static TextMesh Text(Transform parent, string s, Vector3 pos, float size, TextAnchor anchor, Color color)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = s;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
            tm.color = color;
            return tm;
        }

        private Btn AddButton(string label, Vector3 pos, Vector2 size, float textSize, Action act)
        {
            var go = HazmatModel.Prim(PrimitiveType.Cube, _panel, pos, new Vector3(size.x, size.y, 0.015f), _btn, 0);
            Text(go.transform.parent, label, pos + new Vector3(0f, 0f, -0.012f), textSize, TextAnchor.MiddleCenter, Color.white);
            var b = new Btn { t = go.transform, half = size * 0.5f, act = act, r = go.GetComponent<Renderer>() };
            _buttons.Add(b);
            return b;
        }

        private void BuildPanel()
        {
            var mats = cosmetics.Mats;
            _bg = new Material(mats.tape) { color = new Color(0.07f, 0.08f, 0.09f) };
            _btn = new Material(mats.tape) { color = new Color(0.2f, 0.24f, 0.26f) };
            _btnHot = new Material(mats.tape) { color = new Color(0.9f, 0.7f, 0.15f) };

            _panel = new GameObject("Main Menu").transform;
            _panel.SetParent(transform.parent, false);
            HazmatModel.Prim(PrimitiveType.Cube, _panel, new Vector3(0f, 0f, 0.02f), new Vector3(1.3f, 0.92f, 0.02f), _bg, 0);
            Text(_panel, "MONK-SYNC", new Vector3(0f, 0.38f, -0.005f), 0.03f, TextAnchor.MiddleCenter, new Color(0.95f, 0.8f, 0.2f));
            Text(_panel, "CHARACTER", new Vector3(-0.36f, 0.3f, -0.005f), 0.014f, TextAnchor.MiddleCenter, new Color(0.7f, 0.8f, 0.85f));

            // The character on show: same model, same materials, so colour changes show immediately.
            _figure = HazmatModel.BuildFigure(_panel, mats, 0);
            _figureRoot = _figure.root;
            _figureRoot.localPosition = new Vector3(-0.36f, 0.0f, -0.1f);
            _figureRoot.localScale = Vector3.one * 0.38f;
            cosmetics.Changed += RefreshValues;

            for (int i = 0; i < Rows.Length; i++)
            {
                var slot = Rows[i];
                float y = 0.2f - i * 0.15f;
                Text(_panel, slot.ToString().ToUpperInvariant(), new Vector3(0.0f, y, -0.005f), 0.016f, TextAnchor.MiddleLeft, Color.white);
                AddButton("<", new Vector3(0.2f, y, 0f), new Vector2(0.09f, 0.09f), 0.03f, () => cosmetics.Cycle(slot, -1));
                _values[i] = Text(_panel, "", new Vector3(0.355f, y, -0.005f), 0.014f, TextAnchor.MiddleCenter, new Color(0.95f, 0.8f, 0.2f));
                AddButton(">", new Vector3(0.51f, y, 0f), new Vector2(0.09f, 0.09f), 0.03f, () => cosmetics.Cycle(slot, 1));
            }
            AddButton("RESUME", new Vector3(0.27f, -0.38f, 0f), new Vector2(0.52f, 0.13f), 0.026f, Close);
            Text(_panel, "X = MENU", new Vector3(-0.36f, -0.38f, -0.005f), 0.012f, TextAnchor.MiddleCenter, new Color(0.5f, 0.55f, 0.6f));
            _panel.gameObject.SetActive(false);
        }

        private void RefreshValues()
        {
            if (_figure == null) return;
            for (int i = 0; i < Rows.Length; i++)
                if (_values[i] != null) _values[i].text = CosmeticModels.NameOf(Rows[i], cosmetics.Get(Rows[i]));
            if (_hat != null) Destroy(_hat);
            _hat = CosmeticModels.Hat(cosmetics.Hat, _figure.hatRoot, cosmetics.AccessoryMaterial, 0);
            if (_badge != null) Destroy(_badge);
            _badge = CosmeticModels.Badge(cosmetics.Badge, _figure.badgeAnchor, cosmetics.AccessoryMaterial, 0);
        }
    }
}
