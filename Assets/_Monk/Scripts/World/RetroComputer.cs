using System;
using System.Collections.Generic;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>
    /// MONK.MAC: a beige desktop computer on a desk. Press its power button and it boots ("MONK.MAC"), then shows a neutral
    /// desktop. Slide the mouse with a hand to move the pointer, tap the mouse button to click. Apps: Settings, Your Server,
    /// Quests, Modes and About. Everything on the screen is geometry (no text meshes), so it never shows through walls.
    /// </summary>
    public class RetroComputer : MonoBehaviour
    {
        public enum State { Off, Booting, Desktop }

        public Transform screenRoot;          // origin = the middle of the screen; the screen faces -Z (the viewer is at -Z)
        public Pad powerPad;
        public Pad enterPad, tabPad, escPad;      // the keyboard keys: ENTER opens what the pointer is on, TAB steps through the icons, ESC goes back
        public MouseProp mouse;
        public Renderer powerLed;
        public MonkTokPlayer monkTok;
        public float screenW = 0.44f, screenH = 0.33f;

        public State Current { get; private set; } = State.Off;

        private Transform _ui, _cursor;
        private float _bootStart;
        private readonly List<Hotspot> _spots = new List<Hotspot>();
        private Hotspot _hover;
        private string _page = "desktop";
        private int _mode, _zone, _privacy;
        private ShapeText _clock;
        private ShapeText _bootProgress;
        private Transform _bar;

        private sealed class Hotspot { public Rect rect; public Action act; public Renderer body; public Color colour; public Color hot; }

        private void Start()
        {
            _ui = new GameObject("MONK.MAC UI").transform;
            _ui.SetParent(screenRoot, false);
            powerPad.onPress = TogglePower;
            if (enterPad != null) enterPad.onPress = Click;
            if (tabPad != null) tabPad.onPress = CycleSelection;
            if (escPad != null) escPad.onPress = Back;
            if (mouse != null) { mouse.computer = this; }
            Apply();
        }

        public void TogglePower()
        {
            if (Current == State.Off) { Current = State.Booting; _bootStart = Time.time; _page = "desktop"; AudioSource.PlayClipAtPoint(Sfx.Beep(), transform.position, 0.8f); }
            else { Current = State.Off; AudioSource.PlayClipAtPoint(Sfx.Click(), transform.position, 0.8f); }
            Apply();
        }

        // ---------------------------------------------------------------- drawing helpers

        private void Clear()
        {
            foreach (Transform c in _ui) Destroy(c.gameObject);
            _spots.Clear(); _hover = null; _cursor = null; _clock = null; _bar = null;
        }

        private Renderer Quad(float x, float y, float w, float h, Color c, float z = 0f)
        {
            var g = Shapes.Part(_ui, Shapes.Box(), Mats.Unlit(c), new Vector3(x, y, z), new Vector3(w, h, 0.0015f));
            return g.GetComponent<Renderer>();
        }

        private ShapeText Label(string s, float x, float y, float size, Color c, ShapeText.Anchor a = ShapeText.Anchor.Center)
        {
            var t = ShapeText.Create(_ui, s, _ui.position, size, c, null, a);
            t.transform.localPosition = new Vector3(x, y, -0.004f);
            t.transform.localRotation = Quaternion.identity;
            return t;
        }

        private void Button(float x, float y, float w, float h, string label, Action act, Color? col = null, float textSize = 0.017f)
        {
            Color c = col ?? new Color(0.82f, 0.84f, 0.84f);
            var r = Quad(x, y, w, h, Color.black, -0.001f);
            var body = Quad(x, y, w - 0.006f, h - 0.006f, c, -0.002f);
            Label(label, x, y, textSize, new Color(0.08f, 0.08f, 0.1f));
            _spots.Add(new Hotspot { rect = new Rect(x - w / 2, y - h / 2, w, h), act = act, body = body, colour = c, hot = Color.Lerp(c, new Color(0.55f, 0.75f, 1f), 0.6f) });
        }

        private void Apply()
        {
            Clear();
            if (powerLed != null) powerLed.sharedMaterial = Current == State.Off ? Mats.Lit(new Color(0.15f, 0.05f, 0.05f), 0.3f, 0f, null, "led_off") : Mats.Emissive(new Color(0.3f, 1f, 0.4f), 3f);
            if (Current != State.Desktop && monkTok != null) monkTok.Stop();
            if (Current == State.Off) { Quad(0f, 0f, screenW, screenH, new Color(0.02f, 0.025f, 0.025f)); return; }
            if (Current == State.Booting) { BuildBoot(); return; }
            BuildPage();
        }

        // ---------------------------------------------------------------- boot screen

        private void BuildBoot()
        {
            Quad(0f, 0f, screenW, screenH, new Color(0.03f, 0.04f, 0.04f));
            // a little smiling computer made of boxes
            var white = new Color(0.9f, 0.92f, 0.9f);
            Quad(0f, 0.07f, 0.07f, 0.075f, white);
            Quad(0f, 0.075f, 0.058f, 0.05f, new Color(0.03f, 0.04f, 0.04f));
            Quad(-0.012f, 0.082f, 0.007f, 0.012f, white); Quad(0.012f, 0.082f, 0.007f, 0.012f, white);
            Quad(0f, 0.058f, 0.025f, 0.004f, white);
            Label("MONK.MAC", 0f, -0.01f, 0.04f, white);
            Label("MONK-SYNC SYSTEMS  REV 1.0", 0f, -0.055f, 0.01f, new Color(0.5f, 0.6f, 0.55f));
            Quad(0f, -0.09f, 0.2f, 0.012f, new Color(0.18f, 0.2f, 0.2f));
            _bar = Quad(-0.1f, -0.09f, 0.002f, 0.008f, white, -0.002f).transform;
        }

        // ---------------------------------------------------------------- desktop and apps

        private void BuildPage()
        {
            if (_page == "monktok") { BuildMonkTok(); AddPointer(); return; }
            if (monkTok != null) monkTok.Stop();
            Color desk = new Color(0.45f, 0.62f, 0.62f);
            Quad(0f, 0f, screenW, screenH, desk);
            // menu bar
            Quad(0f, screenH / 2 - 0.012f, screenW, 0.024f, new Color(0.9f, 0.9f, 0.88f), -0.001f);
            Label("MONK.MAC", -screenW / 2 + 0.012f, screenH / 2 - 0.012f, 0.011f, new Color(0.05f, 0.05f, 0.05f), ShapeText.Anchor.Left);
            _clock = Label("", screenW / 2 - 0.012f - 0.04f, screenH / 2 - 0.012f, 0.011f, new Color(0.05f, 0.05f, 0.05f));

            if (_page == "desktop") BuildDesktop();
            else if (_page == "settings") BuildSettings();
            else if (_page == "server") BuildServer();
            else if (_page == "quests") BuildQuests();
            else if (_page == "modes") BuildModes();
            else BuildAbout();

            AddPointer();
        }

        private void AddPointer()
        {
            // the pointer: a small white arrow with a dark edge
            var c = new GameObject("Pointer").transform;
            c.SetParent(_ui, false);
            Shapes.Part(c, Shapes.Cone(3), Mats.Unlit(Color.black), new Vector3(0f, 0f, -0.0058f), new Vector3(0.017f, 0.024f, 0.001f));
            Shapes.Part(c, Shapes.Cone(3), Mats.Unlit(Color.white), new Vector3(0f, 0f, -0.0068f), new Vector3(0.012f, 0.018f, 0.001f));
            c.localRotation = Quaternion.Euler(0f, 0f, 18f);
            _cursor = c;
            UpdateCursor();
        }

        private void Icon(float x, float y, string label, string page, Color col)
        {
            // a folder-like icon: a tab and a body
            Quad(x - 0.012f, y + 0.034f, 0.02f, 0.008f, col, -0.001f);
            Quad(x, y + 0.02f, 0.06f, 0.04f, col, -0.001f);
            Quad(x, y + 0.02f, 0.052f, 0.032f, Color.Lerp(col, Color.white, 0.35f), -0.002f);
            Label(label, x, y - 0.015f, 0.0105f, Color.white);
            var body = Quad(x, y + 0.01f, 0.09f, 0.075f, new Color(0, 0, 0, 0), 0.0005f);
            body.enabled = false;
            _spots.Add(new Hotspot { rect = new Rect(x - 0.045f, y - 0.025f, 0.09f, 0.075f), act = () => { _page = page; Apply(); }, body = null });
        }

        private void BuildDesktop()
        {
            Icon(-0.165f, 0.06f, "SETTINGS", "settings", new Color(0.85f, 0.7f, 0.25f));
            Icon(-0.055f, 0.06f, "YOUR SERVER", "server", new Color(0.3f, 0.6f, 0.85f));
            Icon(0.055f, 0.06f, "QUESTS", "quests", new Color(0.8f, 0.45f, 0.35f));
            Icon(0.165f, 0.06f, "MODES", "modes", new Color(0.55f, 0.75f, 0.4f));
            Icon(-0.165f, -0.07f, "MONKTOK", "monktok", new Color(0.95f, 0.25f, 0.45f));
            Icon(-0.055f, -0.07f, "ABOUT", "about", new Color(0.7f, 0.7f, 0.75f));
            Icon(0.165f, -0.07f, "SHUT DOWN", "off", new Color(0.6f, 0.3f, 0.3f));
            // the last icon powers off instead of opening a page
            _spots[_spots.Count - 1].act = TogglePower;
        }

        // ---------------------------------------------------------------- MonkTok

        private readonly HashSet<int> _liked = new HashSet<int>();

        private void BuildMonkTok()
        {
            Color white = Color.white, pink = new Color(0.98f, 0.2f, 0.42f), ink = new Color(0.08f, 0.08f, 0.1f);
            Quad(0f, 0f, screenW, screenH, new Color(0.02f, 0.02f, 0.03f));
            if (monkTok == null || monkTok.Count == 0)
            {
                Label("MONKTOK", 0f, 0.05f, 0.03f, pink);
                Label("NO VIDEOS FOUND", 0f, -0.02f, 0.014f, white);
                Button(0f, -0.08f, 0.1f, 0.03f, "BACK", () => { _page = "desktop"; Apply(); }, null, 0.014f);
                return;
            }
            monkTok.Play();
            // the video: a tall phone-shaped frame on the left
            Quad(-0.07f, -0.002f, 0.178f, 0.31f, new Color(0.12f, 0.12f, 0.14f), -0.0005f);
            Shapes.Part(_ui, Shapes.Box(), monkTok.Material, new Vector3(-0.07f, -0.002f, -0.0015f), new Vector3(0.17f, 0.302f, 0.0015f));
            // the right panel
            Label("MONKTOK", 0.115f, 0.135f, 0.022f, pink);
            Label("CLIP " + (monkTok.Index + 1) + " OF " + monkTok.Count, 0.115f, 0.108f, 0.0105f, new Color(0.7f, 0.72f, 0.75f));
            Button(0.115f, 0.068f, 0.1f, 0.03f, "^ PREV", () => { monkTok.Previous(); Apply(); }, new Color(0.85f, 0.87f, 0.9f), 0.0135f);
            Button(0.115f, 0.026f, 0.1f, 0.03f, "v NEXT", () => { monkTok.Next(); Apply(); }, pink, 0.0135f);
            int clip = monkTok.Index;
            Button(0.115f, -0.016f, 0.1f, 0.03f, _liked.Contains(clip) ? "LIKED" : "LIKE", () => { if (!_liked.Remove(clip)) _liked.Add(clip); Apply(); }, _liked.Contains(clip) ? new Color(1f, 0.5f, 0.6f) : new Color(0.85f, 0.87f, 0.9f), 0.0135f);
            Button(0.115f, -0.058f, 0.1f, 0.03f, monkTok.AutoNext ? "AUTO ON" : "AUTO OFF", () => { monkTok.AutoNext = !monkTok.AutoNext; Apply(); }, new Color(0.85f, 0.87f, 0.9f), 0.0125f);
            Button(0.115f, -0.1f, 0.1f, 0.03f, "BACK", () => { _page = "desktop"; Apply(); }, new Color(0.7f, 0.4f, 0.4f), 0.0135f);
            Label("SCROLL: MOUSE WHEEL", 0.115f, -0.138f, 0.0085f, new Color(0.55f, 0.58f, 0.6f));
        }

        /// <summary>Scroll the MonkTok feed (the mouse wheel): to the next random clip.</summary>
        public void Scroll(int dir)
        {
            if (Current != State.Desktop || _page != "monktok" || monkTok == null) return;
            if (dir > 0) monkTok.Next(); else monkTok.Previous();
            AudioSource.PlayClipAtPoint(Sfx.Whoosh(), transform.position, 0.3f);
            Apply();
        }

        private void Window(string title)
        {
            Quad(0f, -0.006f, 0.4f, 0.27f, Color.black, -0.0005f);
            Quad(0f, -0.006f, 0.394f, 0.264f, new Color(0.92f, 0.93f, 0.92f), -0.001f);
            Quad(0f, 0.11f, 0.394f, 0.02f, new Color(0.25f, 0.32f, 0.38f), -0.002f);
            Label(title, 0f, 0.11f, 0.012f, Color.white);
            Button(0.17f, 0.11f, 0.03f, 0.014f, "X", () => { _page = "desktop"; Apply(); }, new Color(0.85f, 0.4f, 0.4f), 0.01f);
        }

        private void Row(float y, string text, string button, Action act)
        {
            Label(text, -0.18f, y, 0.014f, new Color(0.08f, 0.08f, 0.1f), ShapeText.Anchor.Left);
            Button(0.12f, y, 0.11f, 0.026f, button, act, null, 0.0135f);
        }

        private void BuildSettings()
        {
            Window("SETTINGS");
            Row(0.07f, "TURNING   " + ComfortSettings.Turn.ToString().ToUpperInvariant(), "CHANGE", () => { ComfortSettings.Turn = (TurnMode)(((int)ComfortSettings.Turn + 1) % 4); Apply(); });
            Row(0.025f, "PLAY AREA WARNING   " + (ComfortSettings.BoundaryWarning ? "ON" : "OFF"), "TOGGLE", () => { ComfortSettings.BoundaryWarning = !ComfortSettings.BoundaryWarning; Apply(); });
            Row(-0.02f, "MIC SENSITIVITY   X" + ComfortSettings.MicSensitivity.ToString("0.0"), "CHANGE", () =>
            {
                float[] v = { 0.5f, 1f, 1.6f };
                int i = Array.FindIndex(v, x => Mathf.Approximately(x, ComfortSettings.MicSensitivity));
                ComfortSettings.MicSensitivity = v[(i + 1) % v.Length];
                var mic = FindFirstObjectByType<MicMonitor>();
                if (mic != null) mic.sensitivity = ComfortSettings.MicSensitivity;
                Apply();
            });
            Row(-0.065f, "VOLUME   " + Mathf.RoundToInt(AudioListener.volume * 100f) + "%", "CHANGE", () =>
            {
                float v = AudioListener.volume >= 0.99f ? 0.25f : AudioListener.volume + 0.25f;
                AudioListener.volume = v;
                Apply();
            });
        }

        private void BuildServer()
        {
            Window("YOUR SERVER");
            Label("SERVER   LOCAL  (OFFLINE)", -0.18f, 0.07f, 0.014f, new Color(0.08f, 0.08f, 0.1f), ShapeText.Anchor.Left);
            Label("ROOM CODE   ----", -0.18f, 0.03f, 0.014f, new Color(0.08f, 0.08f, 0.1f), ShapeText.Anchor.Left);
            Label("PLAYERS   1   YOU", -0.18f, -0.01f, 0.014f, new Color(0.08f, 0.08f, 0.1f), ShapeText.Anchor.Left);
            Row(-0.055f, "PRIVACY   " + (_privacy == 0 ? "PUBLIC" : "PRIVATE"), "TOGGLE", () => { _privacy = 1 - _privacy; Apply(); });
            Label("ONLINE ROOMS, VOICE AND MUTE/REPORT ARRIVE LATER", 0f, -0.1f, 0.0095f, new Color(0.35f, 0.38f, 0.4f));
        }

        private void BuildQuests()
        {
            Window("DAILY QUESTS");
            string[] names = { "RECYCLE 3 LOOT", "SMASH 2 WINDOWS", "REACH THE DEEP SHAFTS", "LEAVE OUTPOST ZERO" };
            int[] targets = { 3, 2, 1, 1 }, rewards = { 80, 60, 120, 40 };
            for (int i = 0; i < 4; i++)
            {
                int q = i;
                int p = Mathf.Min(Profile.QuestProgress(q), targets[q]);
                bool ready = p >= targets[q] && !Profile.QuestClaimed(q);
                Row(0.07f - i * 0.045f, names[i] + "  " + p + "/" + targets[i], Profile.QuestClaimed(q) ? "DONE" : ready ? "CLAIM" : "+" + rewards[q], () =>
                {
                    if (Profile.QuestProgress(q) >= targets[q] && !Profile.QuestClaimed(q)) { Profile.QuestClaim(q); Profile.AddCoins(rewards[q]); Profile.AddXp(rewards[q] / 2); GameManager.Instance?.Notify("QUEST +" + rewards[q]); }
                    Apply();
                });
            }
        }

        private void BuildModes()
        {
            Window("MODES");
            string[] modes = { "ROAM + LOOT", "BE THE MONSTER", "INFECTION" };
            string[] zones = { "CONTAINMENT LABS", "DEEP SHAFTS" };
            Row(0.06f, "MODE   " + modes[_mode], "CHANGE", () => { _mode = (_mode + 1) % 3; Apply(); });
            Row(0.01f, "ZONE   " + zones[_zone], "CHANGE", () => { _zone = (_zone + 1) % 2; Apply(); });
            Button(0f, -0.06f, 0.2f, 0.035f, "START", () => GameManager.Instance?.StartMode((Mode)_mode, _zone == 0 ? Zone.Labs : Zone.Excavation), new Color(0.55f, 0.85f, 0.55f), 0.02f);
        }

        private void BuildAbout()
        {
            Window("ABOUT");
            Label("MONK.MAC  REV 1.0", 0f, 0.06f, 0.016f, new Color(0.08f, 0.08f, 0.1f));
            Label("MOVE WITH YOUR ARMS. PUSH OFF SURFACES.", 0f, 0.02f, 0.011f, new Color(0.2f, 0.2f, 0.25f));
            Label("LOUD NOISES CALL THE MONSTERS.", 0f, -0.01f, 0.011f, new Color(0.2f, 0.2f, 0.25f));
            Label("FLASHLIGHT: A BUTTON", 0f, -0.04f, 0.011f, new Color(0.2f, 0.2f, 0.25f));
        }

        // ---------------------------------------------------------------- pointer

        private Vector2 _pos;
        public void MoveCursor(Vector2 delta)
        {
            _pos += delta;
            _pos.x = Mathf.Clamp(_pos.x, -screenW / 2 + 0.01f, screenW / 2 - 0.01f);
            _pos.y = Mathf.Clamp(_pos.y, -screenH / 2 + 0.01f, screenH / 2 - 0.01f);
            UpdateCursor();
        }

        private void UpdateCursor()
        {
            if (_cursor != null) _cursor.localPosition = new Vector3(_pos.x + 0.004f, _pos.y - 0.006f, 0f);
            Hotspot hit = null;
            foreach (var s in _spots) if (s.rect.Contains(_pos)) hit = s;
            if (hit == _hover) return;
            if (_hover != null && _hover.body != null) _hover.body.sharedMaterial = Mats.Unlit(_hover.colour);
            _hover = hit;
            if (_hover != null && _hover.body != null) _hover.body.sharedMaterial = Mats.Unlit(_hover.hot);
        }

        /// <summary>TAB: move the pointer to the next button or icon, so ENTER can open it.</summary>
        public void CycleSelection()
        {
            if (Current != State.Desktop || _spots.Count == 0) return;
            int i = _hover == null ? -1 : _spots.IndexOf(_hover);
            var next = _spots[(i + 1) % _spots.Count];
            _pos = new Vector2(next.rect.center.x, next.rect.center.y);
            UpdateCursor();
            AudioSource.PlayClipAtPoint(Sfx.Beep(), transform.position, 0.3f);
        }

        /// <summary>ESC: back to the desktop.</summary>
        public void Back()
        {
            if (Current != State.Desktop || _page == "desktop") return;
            _page = "desktop";
            Apply();
        }

        public void Click()
        {
            if (Current != State.Desktop || _hover == null) return;
            AudioSource.PlayClipAtPoint(Sfx.Click(), transform.position, 0.7f);
            _hover.act?.Invoke();
        }

        private void Update()
        {
            if (Current == State.Booting)
            {
                float t = (Time.time - _bootStart) / 4.5f;
                if (_bar != null) { float w = 0.2f * Mathf.Clamp01(t); _bar.localScale = new Vector3(Mathf.Max(0.002f, w), 0.008f, 0.0015f); _bar.localPosition = new Vector3(-0.1f + w / 2f, -0.09f, -0.002f); }
                if (t >= 1f) { Current = State.Desktop; _pos = Vector2.zero; Apply(); AudioSource.PlayClipAtPoint(Sfx.Coin(), transform.position, 0.6f); }
            }
            else if (Current == State.Desktop && _clock != null && Time.frameCount % 30 == 0)
                _clock.Text = DateTime.Now.ToString("HH:mm");
        }
    }
}
