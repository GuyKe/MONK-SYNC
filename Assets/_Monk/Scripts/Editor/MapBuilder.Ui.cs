using Monk.Gameplay;
using UnityEngine;

namespace Monk.EditorTools
{
    public static partial class MapBuilder
    {
        private static TextMesh MenuText(Transform parent, string s, Vector3 pos, float size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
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

        /// <summary>A laser/slap button. Everything faces -Z: it is read by someone looking toward +Z.</summary>
        private static MenuButton MenuBtn(Transform parent, string label, Vector3 pos, Vector2 size, MenuButton.Action action, float textSize,
            Color? colour = null, int arg = 0)
        {
            var body = Part("Button", parent, pos, new Vector3(size.x, size.y, 0.06f), Tinted(M.Plastic, colour ?? new Color(0.88f, 0.8f, 0.45f)), 1f);
            var btn = body.AddComponent<MenuButton>();
            btn.action = action;
            btn.arg = arg;
            btn.label = MenuText(body.transform, label, pos + new Vector3(0f, 0f, -0.04f), textSize, new Color(0.12f, 0.1f, 0.04f));
            return btn;
        }
    }
}
