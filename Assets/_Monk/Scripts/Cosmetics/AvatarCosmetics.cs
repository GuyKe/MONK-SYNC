using System;
using UnityEngine;

namespace Monk.Cosmetics
{
    /// <summary>
    /// The player's look: a hazmat suit colour, a hat, a visor and a badge. Saved on this device.
    /// The head, hat, visor and name tag live on a hidden layer: you never see them from inside your own head, but
    /// the wardrobe mirror (and other players, later) do.
    /// </summary>
    public class AvatarCosmetics : MonoBehaviour
    {
        public Transform head;
        [Tooltip("An empty transform under the head; the bean torso is built into it.")]
        public Transform torso;
        public Material suitMaterial;      // template shader/material for the generated suit materials
        public Material accessoryMaterial;

        public int Hat { get; private set; }
        public int Visor { get; private set; }
        public int Badge { get; private set; }
        public int Suit { get; private set; }
        public HazmatModel.Mats Mats { get; private set; }
        public Material AccessoryMaterial => accessoryMaterial;
        public event Action Changed;

        private Transform _hatRoot, _badgeAnchor;
        private GameObject _hat, _badge;
        private TextMesh _nameTag;

        private void Start()
        {
            Hat = PlayerPrefs.GetInt("monk.cos.hat", 0);
            Visor = PlayerPrefs.GetInt("monk.cos.visor", 0);
            Badge = PlayerPrefs.GetInt("monk.cos.badge", 0);
            Suit = PlayerPrefs.GetInt("monk.cos.suit", 0);
            Clamp();
            // Only wear what you own (anything left over from trying things on in the shop is dropped).
            if (!PlayerWallet.Owns(CosmeticSlot.Hat, Hat)) Hat = 0;
            if (!PlayerWallet.Owns(CosmeticSlot.Visor, Visor)) Visor = 0;
            if (!PlayerWallet.Owns(CosmeticSlot.Badge, Badge)) Badge = 0;
            if (!PlayerWallet.Owns(CosmeticSlot.Suit, Suit)) Suit = 0;

            Mats = HazmatModel.CreateMats(suitMaterial);

            const int bodyLayer = 2; // Ignore Raycast: your own body never blocks your hands
            var cam = head.GetComponent<Camera>();
            if (cam != null) cam.cullingMask &= ~(1 << CosmeticModels.HiddenLayer);

            // Your head and hood are on a hidden layer: you never see them from inside, but a mirror (or other players) would.
            HazmatModel.Hood(head, Mats, CosmeticModels.HiddenLayer);

            // Bean torso, very long arms and chunky gloves follow the head and hands.
            HazmatModel.Torso(torso, Mats, bodyLayer);
            var avatar = GetComponent<Monk.Locomotion.UpperBodyAvatar>();
            var loco = avatar != null ? avatar.locomotion : null;
            if (avatar != null && loco != null)
            {
                Transform space = torso.parent;
                avatar.leftRig = HazmatModel.Arm(space, Mats, bodyLayer);
                avatar.rightRig = HazmatModel.Arm(space, Mats, bodyLayer);
                avatar.leftGlove = HazmatModel.Glove(space, Mats, true, bodyLayer);
                avatar.rightGlove = HazmatModel.Glove(space, Mats, false, bodyLayer);
                foreach (var v in new[] { loco.leftVisual, loco.rightVisual })
                    if (v != null && v.TryGetComponent<Renderer>(out var vr)) vr.enabled = false;
            }

            _hatRoot = new GameObject("HatRoot") { layer = CosmeticModels.HiddenLayer }.transform;
            _hatRoot.SetParent(head, false);
            _hatRoot.localPosition = new Vector3(0f, 0.11f, -0.02f);

            _badgeAnchor = new GameObject("BadgeAnchor").transform;
            _badgeAnchor.SetParent(transform, false);

            var tagGo = new GameObject("NameTag") { layer = CosmeticModels.HiddenLayer };
            tagGo.transform.SetParent(head, false);
            tagGo.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            tagGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _nameTag = tagGo.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _nameTag.font = font;
            tagGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            _nameTag.anchor = TextAnchor.MiddleCenter;
            _nameTag.characterSize = 0.025f;
            _nameTag.fontSize = 64;
            _nameTag.color = Color.white;

            PlayerProfile.NameChanged += OnName;
            OnName(PlayerProfile.DisplayName);
            Apply();
        }

        private void OnDestroy() => PlayerProfile.NameChanged -= OnName;

        private void OnName(string n)
        {
            if (_nameTag != null) _nameTag.text = n;
        }

        private void LateUpdate()
        {
            if (_badgeAnchor == null || torso == null) return;
            _badgeAnchor.position = torso.position + torso.rotation * new Vector3(0.09f, 0.12f, 0.1f);
            _badgeAnchor.rotation = torso.rotation;
        }

        private void Clamp()
        {
            Hat = Mathf.Clamp(Hat, 0, CosmeticModels.HatNames.Length - 1);
            Visor = Mathf.Clamp(Visor, 0, CosmeticModels.VisorNames.Length - 1);
            Badge = Mathf.Clamp(Badge, 0, CosmeticModels.BadgeNames.Length - 1);
            Suit = Mathf.Clamp(Suit, 0, CosmeticModels.SuitNames.Length - 1);
        }

        public int Get(CosmeticSlot slot)
        {
            switch (slot)
            {
                case CosmeticSlot.Hat: return Hat;
                case CosmeticSlot.Visor: return Visor;
                case CosmeticSlot.Badge: return Badge;
                default: return Suit;
            }
        }

        public void Set(CosmeticSlot slot, int value)
        {
            int n = CosmeticModels.Count(slot);
            value = ((value % n) + n) % n;
            switch (slot)
            {
                case CosmeticSlot.Hat: Hat = value; break;
                case CosmeticSlot.Visor: Visor = value; break;
                case CosmeticSlot.Badge: Badge = value; break;
                default: Suit = value; break;
            }
            PlayerPrefs.SetInt("monk.cos.hat", Hat);
            PlayerPrefs.SetInt("monk.cos.visor", Visor);
            PlayerPrefs.SetInt("monk.cos.badge", Badge);
            PlayerPrefs.SetInt("monk.cos.suit", Suit);
            PlayerPrefs.Save();
            Apply();
        }

        public void Cycle(CosmeticSlot slot, int step) => Set(slot, Get(slot) + step);

        private void Apply()
        {
            if (Mats == null) return;
            Mats.suit.color = CosmeticModels.SuitColors[Suit];
            Mats.visor.color = HazmatModel.VisorColors[Visor];

            if (_hat != null) Destroy(_hat);
            _hat = CosmeticModels.Hat(Hat, _hatRoot, accessoryMaterial, CosmeticModels.HiddenLayer);
            if (_badge != null) Destroy(_badge);
            _badge = CosmeticModels.Badge(Badge, _badgeAnchor, accessoryMaterial, 0);

            Changed?.Invoke();
        }
    }
}
