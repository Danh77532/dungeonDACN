using System.Collections.Generic;
using DungeonDACN.Inventory;
using UnityEngine;

namespace DungeonDACN.UI
{
    // Hinh trang tri dung chung cho tiem, sach ghep va bang tam dung.
    internal static class AstralUI
    {
        public static readonly Color Cream = new Color32(255, 241, 216, 255);
        public static readonly Color Gold = new Color32(255, 215, 133, 255);
        public static readonly Color Lilac = new Color32(204, 193, 230, 255);
        public static readonly Color Dim = new Color32(7, 5, 19, 202);
        static readonly Dictionary<string, Texture2D> Art = new();
        static readonly Dictionary<int, GUIStyle> Styles = new();
        static Font _serif;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStyles()
        {
            Art.Clear();
            Styles.Clear();
            _serif = null;
        }

        public static Texture2D Graphic(string name)
        {
            if (!Art.TryGetValue(name, out var texture) || !texture)
                Art[name] = texture = Resources.Load<Texture2D>("UI/Astral/" + name);
            return texture;
        }

        public static void Paint(Rect rect, Texture texture, Color tint)
        {
            if (!texture || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill);
            GUI.color = old;
        }

        public static void ArtAt(Rect rect, string name, Color? tint = null)
        {
            if (Event.current.type == EventType.Repaint)
                Paint(rect, Graphic(name), tint ?? Color.white);
        }

        public static void Fill(Rect rect, Color color) => Paint(rect, Texture2D.whiteTexture, color);
        public static bool Hit(Rect rect) => GUI.Button(rect, GUIContent.none, GUIStyle.none);
        public static bool Over(Rect rect) => rect.Contains(Event.current.mousePosition);
        public static Rect Square(Vector2 center, float size) =>
            new Rect(center.x - size / 2, center.y - size / 2, size, size);

        public static void Window(string art, int depth, System.Action draw)
        {
            var matrix = GUI.matrix;
            var color = GUI.color;
            var oldDepth = GUI.depth;
            try
            {
                GUI.depth = depth;
                GUI.color = Color.white;
                Fill(new Rect(0, 0, Screen.width, Screen.height), Dim);
                float scale = Mathf.Min(Screen.width / 1210f, Screen.height / 700f);
                GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1160 * scale) / 2,
                    (Screen.height - 660 * scale) / 2), Quaternion.identity, Vector3.one * scale);
                ArtAt(new Rect(0, 0, 1160, 660), art);
                draw();
            }
            finally
            {
                GUI.matrix = matrix;
                GUI.color = color;
                GUI.depth = oldDepth;
            }
        }

        public static void Text(Rect r, string text, int size, Color color, bool left = false,
            bool bold = false, bool title = false, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            int key = size * 16 + (left ? 1 : 0) + (bold ? 2 : 0) + (title ? 4 : 0) + (wrap ? 8 : 0);
            if (!Styles.TryGetValue(key, out var style))
            {
                style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                    alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter,
                    wordWrap = wrap, richText = false, padding = new RectOffset(), clipping = TextClipping.Clip
                };
                if (title)
                {
                    if (!_serif) _serif = Resources.Load<Font>("UI/MenuSerif");
                    if (_serif) style.font = _serif;
                }
                Styles[key] = style;
            }
            style.normal.textColor = color;
            GUI.Label(r, text, style);
        }

        public static bool CloseButton()
        {
            Rect r = new Rect(1068, 40, 43, 43);
            ArtAt(r, "Close", Over(r) ? Color.white : new Color(.86f, .81f, .95f));
            return Hit(r);
        }

        public static bool Action(Rect r, string label, bool enabled = true)
        {
            bool hover = enabled && Over(r);
            ArtAt(r, "Action", !enabled ? new Color(.62f,.62f,.7f) :
                hover ? Color.white : new Color(.88f,.86f,.93f));
            if (hover) ArtAt(r, "Glow", new Color(.86f,.50f,1,.33f));
            Text(r, label, 17, enabled ? Cream : Lilac, bold:true);
            return Hit(r) && enabled;
        }

        public static void Icon(Rect r, Texture2D icon)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(r, icon ? icon : Graphic("Nova"), ScaleMode.ScaleToFit);
        }

        public static void Item(Rect r, BagItemDefinition def, Texture2D icon, Color tier,
            string caption, bool hover, bool price)
        {
            if (Event.current.type != EventType.Repaint) return;
            ArtAt(r, "Tile");
            ArtAt(r, "Rim", Color.Lerp(tier, Color.white, hover ? .6f : 0) *
                new Color(1,1,1,hover ? 1 : .68f));
            Vector2 center = new Vector2(r.center.x, r.y + r.height * .31f);
            var glow = tier;
            glow.a = hover ? .65f : .30f;
            ArtAt(Square(center, r.height * .74f), "Glow", glow);
            Icon(Square(center, r.height * (hover ? .44f : .38f)), icon);
            Text(new Rect(r.x+6, r.y+r.height*.52f, r.width-12, r.height*.30f),
                def.DisplayName, 15, Cream, bold:true, wrap:true);
            float y = r.y + r.height * .89f;
            if (price) ArtAt(new Rect(r.center.x-26, y-10, 20, 20), "Coin");
            Text(new Rect(r.x + (price ? 12 : 0), y-12, r.width, 24), caption,
                15, price ? Gold : tier, bold:true);
        }
    }
}
