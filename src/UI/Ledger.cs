using System.Collections.Generic;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>Colours, textures and drawing helpers for the parchment "ledger" look.</summary>
    public static class Ledger
    {
        public static readonly Color Parchment = Hex("E9DCBF");
        public static readonly Color Parchment2 = Hex("F4EBD6");
        public static readonly Color PageRight = Hex("EFE4CB");
        public static readonly Color Rule = Hex("CDBB94");
        public static readonly Color TabBg = Hex("D9C9A6");
        public static readonly Color Ink = Hex("2B2118");
        public static readonly Color Ink2 = Hex("5C4A36");
        public static readonly Color Dark = Hex("3A2E22");
        public static readonly Color Edge = Hex("1A140E");
        public static readonly Color Shadow = Hex("0F0C08");
        public static readonly Color Green = Hex("3F5A3A");
        public static readonly Color Purple = Hex("5B3F7A");
        public static readonly Color Rust = Hex("8A3B12");
        public static readonly Color Blue = Hex("2D4E86");
        public static readonly Color Red = Hex("9B2C1E");
        public static readonly Color Gold = Hex("F4D58A");
        public static readonly Color Cream = Hex("FFF3C4");

        static readonly Dictionary<Color, Texture2D> Tex = new Dictionary<Color, Texture2D>();
        static Texture2D _circle, _ring;
        static readonly Dictionary<string, GUIStyle> Styles = new Dictionary<string, GUIStyle>();

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        public static Color KindColor(EntryKind k, string tag = null)
        {
            switch (tag)
            {
                case "Research": return Blue;
                case "Talk": return Rust;
                case "Event": return Purple;
                case "Achv": return Purple;
                case "Quest": return Green;
            }
            switch (k)
            {
                case EntryKind.Heard: return Purple;
                case EntryKind.Research: return Blue;
                case EntryKind.Achievement: return Purple;
                case EntryKind.NpcTask: return Rust;
                default: return Green;
            }
        }

        public static Texture2D Solid(Color c)
        {
            if (Tex.TryGetValue(c, out var t) && t != null) return t;
            t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            Tex[c] = t;
            return t;
        }

        /// <summary>Soft round dot, used for breadcrumbs and markers.</summary>
        public static Texture2D Circle
        {
            get
            {
                if (_circle != null) return _circle;
                const int n = 64;
                _circle = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                        float a = Mathf.Clamp01((1f - d) * 6f);
                        _circle.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                _circle.Apply();
                return _circle;
            }
        }

        /// <summary>Soft glowing ring, drawn around the thing you need to use.</summary>
        public static Texture2D Ring
        {
            get
            {
                if (_ring != null) return _ring;
                const int n = 128;
                _ring = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                        float core = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.05f);
                        float halo = Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.2f) * 0.45f;
                        _ring.SetPixel(x, y, new Color(1, 1, 1, Mathf.Max(core, halo)));
                    }
                _ring.Apply();
                return _ring;
            }
        }

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(r, Solid(c));
            GUI.color = old;
        }

        public static void Tint(Rect r, Texture2D t, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, t);
            GUI.color = old;
        }

        /// <summary>Parchment card with dark edge and a drop shadow, like the mockup.</summary>
        public static void Card(Rect r, Color fill, bool shadow = true)
        {
            if (shadow) Fill(new Rect(r.x, r.y + 4, r.width, r.height), Shadow);
            Fill(r, Edge);
            Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), fill);
        }

        public static void HLine(float x, float y, float w, Color c) => Fill(new Rect(x, y, w, 1), c);

        public static GUIStyle S(int size, Color color, FontStyle fs = FontStyle.Normal, TextAnchor a = TextAnchor.UpperLeft, bool wrap = false)
        {
            string key = size + "|" + ColorUtility.ToHtmlStringRGBA(color) + "|" + fs + "|" + a + "|" + wrap;
            if (Styles.TryGetValue(key, out var st)) return st;
            st = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = fs,
                alignment = a,
                wordWrap = wrap,
                clipping = TextClipping.Clip,
                richText = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
            };
            st.normal.textColor = color;
            st.hover.textColor = color;
            Styles[key] = st;
            return st;
        }

        public static void Label(Rect r, string text, int size, Color color, FontStyle fs = FontStyle.Normal, TextAnchor a = TextAnchor.UpperLeft, bool wrap = false)
            => GUI.Label(r, text ?? "", S(size, color, fs, a, wrap));

        public static float Height(string text, float width, int size, FontStyle fs = FontStyle.Normal)
            => S(size, Ink, fs, TextAnchor.UpperLeft, true).CalcHeight(new GUIContent(text ?? ""), width);

        /// <summary>Flat button drawn by us. Returns true when clicked.</summary>
        public static bool Button(Rect r, string text, Color bg, Color fg, int size = 13, bool enabled = true)
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            Fill(r, hover ? Color.Lerp(bg, Color.white, 0.12f) : bg);
            var old = GUI.color;
            if (!enabled) GUI.color = new Color(1, 1, 1, 0.4f);
            Label(r, text, size, fg, FontStyle.Bold, TextAnchor.MiddleCenter);
            GUI.color = old;
            if (!enabled) return false;
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>Mouse-down inside r: 1 = left, 2 = right, 0 = none. Consumes the event.</summary>
        public static int Click(Rect r)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition))
            {
                int b = e.button;
                e.Use();
                return b == 1 ? 2 : b == 0 ? 1 : 0;
            }
            return 0;
        }

        /// <summary>Small coloured chip with white text, e.g. "Research".</summary>
        public static float Chip(float x, float y, string text, Color bg, int size = 11)
        {
            var st = S(size, Parchment2, FontStyle.Bold, TextAnchor.MiddleCenter);
            float w = st.CalcSize(new GUIContent(text)).x + 10;
            var r = new Rect(x, y, w, size + 6);
            Fill(r, bg);
            GUI.Label(r, text, st);
            return w;
        }
    }
}
