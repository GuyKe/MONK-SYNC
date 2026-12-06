using System.Collections;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    /// <summary>Valuables and keycards. Touch one with a hand to grab it (it makes a little noise).</summary>
    public class LootItem : MonoBehaviour, IHandPressable
    {
        public LootKind kind;
        public int color;
        private bool _taken;
        private Vector3 _base;

        private void Start() => _base = transform.position;

        private void Update()
        {
            transform.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
            transform.position = _base + Vector3.up * Mathf.Sin(Time.time * 2f + _base.x) * 0.05f;
        }

        public void Press(HandContactEvent e)
        {
            if (_taken || Inventory.Instance == null) return;
            _taken = true;
            Inventory.Instance.Add(kind, color);
            AudioSource.PlayClipAtPoint(Sfx.Pickup(), transform.position, 0.8f);
            Noise.Emit(transform.position, 0.2f, NoiseKind.Loot);
            Haptics.Both(0.4f, 0.08f);
            if (kind != LootKind.Keycard) GameManager.Instance?.Notify("+" + Inventory.ValueOf(kind));
            Destroy(gameObject);
        }
    }

    /// <summary>The Loot Recycler near the main exit: touch it while carrying loot to turn it into coins and XP.</summary>
    public class Recycler : MonoBehaviour, IHandPressable
    {
        private float _next;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next || Inventory.Instance == null) return;
            _next = Time.time + 1f;
            if (Inventory.Instance.Count == 0) { AudioSource.PlayClipAtPoint(Sfx.Deny(), transform.position, 0.7f); GameManager.Instance?.Notify("NOTHING TO RECYCLE"); return; }
            int coins = Inventory.Instance.CashIn();
            AudioSource.PlayClipAtPoint(Sfx.Coin(), transform.position, 1f);
            Haptics.Both(0.6f, 0.2f);
            GameManager.Instance?.Notify("RECYCLED  +" + coins);
        }
    }

    /// <summary>Slides a door (up, by default). Used by the heavy blast door and the keycard door.</summary>
    public class SlidingDoor : MonoBehaviour
    {
        public Vector3 openOffset = new Vector3(0f, 3.6f, 0f);
        public float seconds = 1.6f;
        public bool IsOpen { get; private set; }
        private Vector3 _closed;
        private float _u;

        private void Start() => _closed = transform.position;
        public void Open() { if (!IsOpen) { IsOpen = true; AudioSource.PlayClipAtPoint(Sfx.Slam(), transform.position, 0.8f); Noise.Emit(transform.position, 0.5f, NoiseKind.Other); } }
        public void Toggle() { IsOpen = !IsOpen; AudioSource.PlayClipAtPoint(Sfx.Slam(), transform.position, 0.8f); }

        private void Update()
        {
            _u = Mathf.MoveTowards(_u, IsOpen ? 1f : 0f, Time.deltaTime / seconds);
            transform.position = _closed + openOffset * Mathf.SmoothStep(0f, 1f, _u);
        }
    }

    /// <summary>A reader beside a door: touch it with a keycard in your pocket and the door opens.</summary>
    public class KeycardReader : MonoBehaviour, IHandPressable
    {
        public SlidingDoor door;
        public Renderer lamp;
        public int color;
        private float _next;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next || door == null || door.IsOpen) return;
            _next = Time.time + 1f;
            if (Inventory.Instance != null && Inventory.Instance.UseKeycard(color))
            {
                door.Open();
                AudioSource.PlayClipAtPoint(Sfx.Beep(), transform.position, 1f);
                GameManager.Instance?.Notify("DOOR UNLOCKED");
                if (lamp != null) lamp.sharedMaterial = Mats.Emissive(new Color(0.2f, 1f, 0.3f), 3f);
            }
            else { AudioSource.PlayClipAtPoint(Sfx.Deny(), transform.position, 0.8f); GameManager.Instance?.Notify(Inventory.CardNames[color] + " KEYCARD NEEDED"); }
        }
    }

    /// <summary>A button that does something when touched (opens the blast door, calls the lift, ...).</summary>
    public class ActionButton : MonoBehaviour, IHandPressable
    {
        public System.Action onPress;
        public float cooldown = 1f;
        private float _next;
        public void Press(HandContactEvent e)
        {
            if (Time.time < _next) return;
            _next = Time.time + cooldown;
            AudioSource.PlayClipAtPoint(Sfx.Click(), transform.position, 0.8f);
            Haptics.Both(0.35f, 0.05f);
            onPress?.Invoke();
        }
    }

    /// <summary>A window you can smash through: hit it hard with a hand. It is loud: every monster nearby hears it.</summary>
    public class GlassPane : MonoBehaviour, IHandPressable
    {
        public float breakSpeed = 2.4f;
        private bool _broken;

        public void Press(HandContactEvent e)
        {
            if (_broken || e.speed < breakSpeed) return;
            _broken = true;
            Vector3 c = transform.position;
            AudioSource.PlayClipAtPoint(Sfx.Glass(), c, 1f);
            Noise.Emit(c, 1f, NoiseKind.Glass);
            Haptics.Both(0.9f, 0.2f);
            Core.Profile.QuestAdd(1, 1);
            var cubes = Shapes.Box();
            var mat = Mats.Lit(new Color(0.6f, 0.85f, 0.95f, 1f), 0.9f, 0f, null, "shard");
            Vector3 size = transform.localScale;
            for (int i = 0; i < 16; i++)
            {
                var s = Shapes.Part(null, cubes, mat, c + new Vector3(Random.Range(-0.5f, 0.5f) * size.x, Random.Range(-0.5f, 0.5f) * size.y, 0f), Vector3.one * Random.Range(0.08f, 0.2f), new Vector3(Random.value * 360f, Random.value * 360f, 0f));
                s.AddComponent<Shard>().velocity = (e.normal * -1f + Random.insideUnitSphere * 0.8f) * 2.5f;
            }
            Destroy(gameObject);
        }
    }

    public class Shard : MonoBehaviour
    {
        public Vector3 velocity;
        private float _t;
        private void Update()
        {
            velocity += Vector3.down * 9.8f * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(300f * Time.deltaTime, 200f * Time.deltaTime, 0f);
            _t += Time.deltaTime;
            if (_t > 3f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// A zipline. Touch the handle with a hand and it carries you along the cable to the far end.
    /// </summary>
    public class Zipline : MonoBehaviour, IHandPressable
    {
        public Vector3 from, to;
        public float speed = 10f;
        private bool _riding;

        public void Press(HandContactEvent e)
        {
            if (_riding || GameManager.Instance == null) return;
            StartCoroutine(Ride());
        }

        private IEnumerator Ride()
        {
            _riding = true;
            var loco = GameManager.Instance.Locomotion;
            Vector3 dir = (to - from).normalized;
            // the rider is pulled along the cable, hanging a little below it
            Vector3 hang = Vector3.down * 0.9f;
            Vector3 start = loco.head.position;
            float along = Mathf.Clamp(Vector3.Dot(start - from, dir), 0f, (to - from).magnitude);
            var audio = new GameObject("Zip Sound").AddComponent<AudioSource>();
            audio.clip = Sfx.Whoosh(); audio.loop = true; audio.volume = 0.5f; audio.Play();
            float length = (to - from).magnitude;
            while (along < length)
            {
                along += speed * Time.deltaTime;
                Vector3 want = from + dir * along + hang;
                loco.Shift(want - loco.head.position);
                loco.Launch(Vector3.zero);
                transform.position = from + dir * along;
                yield return null;
            }
            Destroy(audio.gameObject);
            loco.Launch(dir * speed * 0.7f);
            _riding = false;
            transform.position = from;
        }
    }
}
