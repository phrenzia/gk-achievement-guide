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

        // ---------- footsteps (track / untrack) ----------

        // Pixel-art footprints. '#' = fill; a 1px outline is added around them. Top row first.
        static readonly string[] FeetArt =
        {
            "..........#.#.#.",
            "................",
            "..........####..",
            ".........######.",
            ".........######.",
            "..........####..",
            "..........####..",
            ".#.#.#....####..",
            "...........##...",
            "..####..........",
            ".######.........",
            ".######.........",
            "..####..........",
            "..####..........",
            "..####..........",
            "...##...........",
        };
        static Texture2D _feetFill, _feetLine;

        static bool FeetAt(int col, int row) => row >= 0 && row < FeetArt.Length && col >= 0 && col < FeetArt[0].Length && FeetArt[row][col] == '#';

        static Texture2D MakeFeet(bool outline)
        {
            int h = FeetArt.Length + 2, w = FeetArt[0].Length + 2;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int col = x - 1, row = (h - 1 - y) - 1; // texture y grows upward
                    bool fill = FeetAt(col, row);
                    bool edge = !fill && (FeetAt(col - 1, row) || FeetAt(col + 1, row) || FeetAt(col, row - 1) || FeetAt(col, row + 1));
                    t.SetPixel(x, y, (outline ? edge : fill) ? Color.white : new Color(0, 0, 0, 0));
                }
            t.Apply();
            return t;
        }

        public static Texture2D FeetFill => _feetFill != null ? _feetFill : (_feetFill = MakeFeet(false));
        static Texture2D FeetLine => _feetLine != null ? _feetLine : (_feetLine = MakeFeet(true));

        /// <summary>Footsteps toggle. Coloured when tracked, greyed out when not. Returns true when clicked.</summary>
        public static bool FeetToggle(Rect r, bool on, ref string tip)
        {
            var ev = Event.current;
            bool hover = r.Contains(ev.mousePosition);
            if (hover) Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), on ? Gold : TabBg);
            Color fill, line;
            if (on) { fill = Hex("B4561F"); line = Edge; }
            else if (hover) { fill = Hex("8C7A60"); line = Dark; }
            else { fill = new Color(0.62f, 0.56f, 0.47f, 0.75f); line = new Color(0.36f, 0.30f, 0.24f, 0.55f); }
            Tint(r, FeetLine, line);
            Tint(r, FeetFill, fill);
            if (hover) tip = on ? "Tracking. Click to stop." : "Click to track (trail + marker)";
            return Click(r) == 1;
        }
        // ---------- marquee text ----------

        class Scroll { public float Offset, Wait; public int Phase; } // 0 wait at start, 1 forward, 2 wait at end, 3 back
        static readonly Dictionary<string, Scroll> Scrolls = new Dictionary<string, Scroll>();
        static readonly Dictionary<string, string> Ellipses = new Dictionary<string, string>();
        const float ScrollSpeed = 26f, ReturnSpeed = 34f, StartDelay = 0.6f, EndHold = 1.4f;

        /// <summary>One line of text. If it doesn't fit, it ends in "…"; while <paramref name="active"/> it scrolls slowly
        /// to the end, holds, eases back, and repeats. When no longer active it scrolls back to the start.</summary>
        public static void Marquee(Rect r, string text, int size, Color color, FontStyle fs, bool active, string key, TextAnchor a = TextAnchor.UpperLeft)
        {
            text = text ?? "";
            var st = S(size, color, fs, a);
            float tw = st.CalcSize(new GUIContent(text)).x;
            float over = tw - r.width;
            if (over <= 0.5f) { GUI.Label(r, text, st); return; }

            if (!Scrolls.TryGetValue(key, out var s)) Scrolls[key] = s = new Scroll();
            if (Event.current.type == EventType.Repaint)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                float end = over + 8f;
                if (!active)
                {
                    s.Offset = Mathf.MoveTowards(s.Offset, 0, ReturnSpeed * dt);
                    s.Phase = 0; s.Wait = 0;
                }
                else switch (s.Phase)
                {
                    case 0: s.Wait += dt; if (s.Wait >= StartDelay) { s.Phase = 1; s.Wait = 0; } break;
                    case 1: s.Offset = Mathf.MoveTowards(s.Offset, end, ScrollSpeed * dt); if (s.Offset >= end) s.Phase = 2; break;
                    case 2: s.Wait += dt; if (s.Wait >= EndHold) { s.Phase = 3; s.Wait = 0; } break;
                    case 3: s.Offset = Mathf.MoveTowards(s.Offset, 0, ReturnSpeed * dt); if (s.Offset <= 0) s.Phase = 0; break;
                }
            }

            if (s.Offset <= 0.01f)
            {
                GUI.Label(r, Ellipsize(text, r.width, st), st);
                return;
            }
            GUI.BeginGroup(r);
            GUI.Label(new Rect(-s.Offset, 0, tw + 4, r.height), text, st);
            GUI.EndGroup();
        }

        static string Ellipsize(string text, float width, GUIStyle st)
        {
            string key = st.fontSize + "|" + st.fontStyle + "|" + (int)width + "|" + text;
            if (Ellipses.TryGetValue(key, out var cached)) return cached;
            int lo = 0, hi = text.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (st.CalcSize(new GUIContent(text.Substring(0, mid).TrimEnd() + "\u2026")).x <= width) lo = mid; else hi = mid - 1;
            }
            string res = text.Substring(0, lo).TrimEnd(' ', '·', ',', '.') + "\u2026";
            if (Ellipses.Count > 2000) Ellipses.Clear();
            Ellipses[key] = res;
            return res;
        }

        /// <summary>Small dark tooltip box at the mouse.</summary>
        public static void Tooltip(string tip)
        {
            if (string.IsNullOrEmpty(tip)) return;
            var st = S(12, Parchment2, FontStyle.Bold, TextAnchor.MiddleCenter);
            var size = st.CalcSize(new GUIContent(tip));
            var m = Event.current.mousePosition;
            var r = new Rect(m.x + 14, m.y + 16, size.x + 14, 22);
            Fill(r, Edge);
            Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Dark);
            GUI.Label(r, tip, st);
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
