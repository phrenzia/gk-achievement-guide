using System;
using System.Collections.Generic;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>
    /// Colours and drawing helpers. Panels, buttons, paper and text use the game's own art and pixel fonts
    /// (see GameArt); flat colours and Unity's font are only a fallback.
    /// </summary>
    public static class Ledger
    {
        // older parchment palette, still used by the trail and the fallbacks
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

        // the game's own window colours: dark slate panels, cream pixel text, gold titles
        public static readonly Color Slate = Hex("1E1F25");
        public static readonly Color Slate2 = Hex("2A2B33");
        public static readonly Color Text = Hex("E6DCC6");
        public static readonly Color Text2 = Hex("9C968A");
        public static readonly Color Title = Hex("E9BE81");
        public static readonly Color Yellow = Hex("FFE35A");
        public static readonly Color Outline = Hex("120F0C");
        public static readonly Color PInk = Hex("3B2A1A");   // ink on parchment
        public static readonly Color PInk2 = Hex("6E5638");
        public static readonly Color PRule = Hex("B89C6E");
        public static readonly Color Good = Hex("8FC45A");
        public static readonly Color Bad = Hex("E0584A");

        // kind plates, a touch brighter so they read on the dark panels
        static readonly Color KGreen = Hex("4E7A34"), KPurple = Hex("6A4890"), KRust = Hex("9C4A1C"), KBlue = Hex("2F5E9E");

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
                case "Research": return KBlue;
                case "Talk": return KRust;
                case "Event": return KPurple;
                case "Achv": return KPurple;
                case "Quest": return KGreen;
            }
            switch (k)
            {
                case EntryKind.Heard: return KPurple;
                case EntryKind.Research: return KBlue;
                case EntryKind.Achievement: return KPurple;
                case EntryKind.NpcTask: return KRust;
                default: return KGreen;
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
            var sol = Solid(c);
            if (!Defer.Draw(r, sol, new Rect(0, 0, 1, 1))) GUI.DrawTexture(r, sol);
            GUI.color = old;
        }

        public static void Tint(Rect r, Texture2D t, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            if (!Defer.Draw(r, t, new Rect(0, 0, 1, 1))) GUI.DrawTexture(r, t);
            GUI.color = old;
        }

        // ---------- panels ----------

        /// <summary>Flat card: only used if the game's art can't be found.</summary>
        public static void Card(Rect r, Color fill, bool shadow = true)
        {
            if (shadow) Fill(new Rect(r.x, r.y + 4, r.width, r.height), Shadow);
            Fill(r, Edge);
            Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), fill);
        }

        /// <summary>The game's dark window with the steel frame and corner brackets.</summary>
        public static void Window(Rect r)
        {
            if (!GameArt.Sliced(r, "main_window", 26, 24, 26, 24)) Card(r, Slate);
        }

        /// <summary>Inner window margin in virtual units (the steel frame's width).</summary>
        public static float Margin => GameArt.Sprite("main_window") != null ? 9 * GameArt.Unit : 8;

        /// <summary>Brown leather header strip, like "Inventory" / "Buffs" in the character window.</summary>
        public static void Strip(Rect r)
        {
            if (!GameArt.Sliced(r, "char_wndw_header_back_up", 4, 4, 4, 4)) { Fill(r, Hex("1A120B")); Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Hex("6E5234")); }
        }

        /// <summary>Darker inset panel (list items, the Do Next card). Lit = gold frame.</summary>
        public static void Inset(Rect r, bool lit = false)
        {
            if (!GameArt.Sliced(r, "char_wndw_journal_frame_bg", 6, 6, 6, 6)) { Fill(r, Hex("101116")); Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Slate2); }
            if (lit) Frame(r, Title, 0.9f);
        }

        /// <summary>Parchment page, the game's description paper.</summary>
        public static void Paper(Rect r)
        {
            if (!GameArt.Sliced(r, "paper_1", 14, 14, 14, 14)) { Fill(r, Hex("8A6A44")); Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), Hex("E4CE9C")); }
        }

        public static void Frame(Rect r, Color c, float a = 1f)
        {
            float u = Mathf.Max(1f, GameArt.Unit / 2f);
            c.a *= a;
            Fill(new Rect(r.x, r.y, r.width, u), c);
            Fill(new Rect(r.x, r.yMax - u, r.width, u), c);
            Fill(new Rect(r.x, r.y, u, r.height), c);
            Fill(new Rect(r.xMax - u, r.y, u, r.height), c);
        }

        /// <summary>Engraved separator: a dark line with a light line under it (or a brown rule on paper).</summary>
        public static void Sep(float x, float y, float w, bool paper = false)
        {
            float u = Mathf.Max(1f, GameArt.Unit / 2f);
            Fill(new Rect(x, y, w, u), paper ? PRule : Hex("0D0D11"));
            Fill(new Rect(x, y + u, w, u), paper ? new Color(1, 1, 1, 0.25f) : Hex("3A3C46"));
        }

        public static void HLine(float x, float y, float w, Color c) => Fill(new Rect(x, y, w, 1), c);

        // ---------- text ----------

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

        // Bold at 17+ is the gothic title font; BoldAndItalic means "big but plain bold" (easier to read for entry names)
        static GameArt.Face FaceOf(int size, FontStyle fs) => fs == FontStyle.BoldAndItalic ? GameArt.Face.Bold : fs == FontStyle.Bold ? (size >= 17 ? GameArt.Face.Title : GameArt.Face.Bold) : GameArt.Face.Regular;

        public static float LineH(int size, FontStyle fs = FontStyle.Normal) => GameArt.FontsReady ? GameArt.LineH(size, FaceOf(size, fs)) : size + 4;

        /// <summary>Largest size up to <paramref name="size"/> whose text fits inside r with a little padding.</summary>
        static int Fit(Rect r, string text, int size, FontStyle fs)
        {
            while (size > 8 && (TextW(text, size, fs) > r.width - 10 || LineH(size, fs) > r.height - 6)) size--;
            return size;
        }

        static bool Light(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 0.45f;

        /// <summary>Text in the game's pixel font. Light text gets the game's dark outline.</summary>
        public static void Label(Rect r, string text, int size, Color color, FontStyle fs = FontStyle.Normal, TextAnchor a = TextAnchor.UpperLeft, bool wrap = false)
        {
            if (GameArt.FontsReady) { GameArt.Text(r, text, size, color, FaceOf(size, fs), a, wrap, Light(color) ? Outline : (Color?)null); return; }
            GUI.Label(r, text ?? "", S(size, color, fs, a, wrap));
        }

        public static float Height(string text, float width, int size, FontStyle fs = FontStyle.Normal)
            => GameArt.FontsReady ? GameArt.Height(text, width, size, FaceOf(size, fs)) : S(size, Ink, fs, TextAnchor.UpperLeft, true).CalcHeight(new GUIContent(text ?? ""), width);

        public static float TextW(string text, int size, FontStyle fs = FontStyle.Normal)
            => GameArt.FontsReady ? GameArt.Width(text, size, FaceOf(size, fs)) : S(size, Ink, fs).CalcSize(new GUIContent(text ?? "")).x;

        // ---------- buttons and tabs ----------

        /// <summary>Button in the game's style. The colour picks the plate: Blue, Red, Green, Gold (selected) or dark.</summary>
        public static bool Button(Rect r, string text, Color bg, Color fg, int size = 13, bool enabled = true)
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            var old = GUI.color;
            if (!enabled) GUI.color = new Color(1, 1, 1, 0.45f);
            bool drawn;
            if (bg == Blue) drawn = GameArt.Sliced(r, "main_window_hat_frame", 12, 5, 12, 5);
            else if (bg == Red) drawn = GameArt.Sliced(r, "button_red_thin", 3, 3, 3, 3);
            else if (bg == Green) drawn = GameArt.Sliced(r, "trade_wndw_button_green", 4, 4, 4, 4);
            else if (bg == Gold) drawn = GameArt.Sliced(r, "char_wndw_header_back_up", 4, 4, 4, 4);
            else drawn = GameArt.Sliced(r, "button_border", 3, 3, 3, 3);
            if (!drawn) Fill(r, bg);
            if (hover) Fill(r, new Color(1, 1, 1, 0.09f));
            Color tc = Light(fg) ? fg : Text;
            if (bg == Gold) tc = Yellow;
            if (hover) tc = Color.Lerp(tc, Color.white, 0.35f);
            Label(r, text, Fit(r, text, size, FontStyle.Bold), tc, FontStyle.Bold, TextAnchor.MiddleCenter);
            GUI.color = old;
            if (!enabled) return false;
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>A "takes you somewhere" button: blue plate, label and a pixel arrow that nudges right on hover.</summary>
        public static bool GoButton(Rect r, string text, int size = 13)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (!GameArt.Sliced(r, "main_window_hat_frame", 12, 5, 12, 5)) Fill(r, Blue);
            if (hover) { Fill(r, new Color(1, 1, 1, 0.12f)); Frame(r, Title, 0.9f); }
            float u = Mathf.Max(1f, GameArt.Unit / 2f);
            float ah = Mathf.Min(r.height - 10, 7 * u * 2), aw = ah * 0.55f;
            float tw = string.IsNullOrEmpty(text) ? 0 : TextW(text, size, FontStyle.Bold);
            float gap = tw > 0 ? 6 : 0;
            float sx = r.center.x - (tw + gap + aw) / 2f;
            Color c = hover ? Color.white : Text;
            if (tw > 0) Label(new Rect(sx, r.y, tw + 4, r.height), text, size, c, FontStyle.Bold, TextAnchor.MiddleLeft);
            // arrow: stacked rows forming a right-pointing triangle, with a dark outline
            float ax = sx + tw + gap + (hover ? 2 : 0), ay = r.center.y - ah / 2f;
            int rows = Mathf.Max(3, Mathf.RoundToInt(ah / u));
            float rh = ah / rows;
            for (int i = 0; i < rows; i++)
            {
                float t = 1f - Mathf.Abs((i + 0.5f) / rows * 2f - 1f);
                float w = Mathf.Max(u, aw * t);
                Fill(new Rect(ax - u, ay + i * rh - (i == 0 ? u : 0), w + u * 2, rh + (i == 0 || i == rows - 1 ? u : 0)), Outline);
            }
            for (int i = 0; i < rows; i++)
            {
                float t = 1f - Mathf.Abs((i + 0.5f) / rows * 2f - 1f);
                Fill(new Rect(ax, ay + i * rh, Mathf.Max(u, aw * t), rh), hover ? Yellow : Title);
            }
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>A tab on a brown header bar: the selected tab gets the dark plate and yellow text.</summary>
        public static bool Tab(Rect r, string text, bool on, int size = 13)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (on)
            {
                if (!GameArt.Sliced(r, "char_wndw_bag_inventory_header_bg", 6, 4, 6, 6)) Fill(r, Hex("2A1E14"));
                Frame(r, Title, 0.8f);
            }
            else if (hover) Fill(r, new Color(0, 0, 0, 0.18f));
            Label(r, text, size, on ? Yellow : (hover ? Color.white : Hex("F1E2C2")), FontStyle.Bold, TextAnchor.MiddleCenter);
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

        // ---------- scroll views in the game's colours ----------

        static GUIStyle _vbar, _vthumb;

        public static Vector2 BeginScroll(Rect r, Vector2 pos, Rect inner)
        {
            var skin = GUI.skin;
            if (_vbar == null)
            {
                _vbar = new GUIStyle(skin.verticalScrollbar) { name = "gkqhbar", fixedWidth = 8, border = new RectOffset(0, 0, 0, 0), margin = new RectOffset(4, 0, 0, 0), padding = new RectOffset(0, 0, 0, 0) };
                _vbar.normal.background = Solid(new Color(0, 0, 0, 0.35f));
                _vthumb = new GUIStyle(skin.verticalScrollbarThumb) { name = "gkqhbarthumb", fixedWidth = 8, border = new RectOffset(0, 0, 0, 0), padding = new RectOffset(0, 0, 0, 0) };
                _vthumb.normal.background = Solid(Hex("8D8A84"));
                _vthumb.hover.background = _vthumb.active.background = Solid(Hex("B8B2A6"));
            }
            // the thumb style is looked up by name in the current skin
            var customs = skin.customStyles ?? new GUIStyle[0];
            if (Array.IndexOf(customs, _vthumb) < 0)
            {
                var list = new List<GUIStyle>(customs) { _vthumb };
                skin.customStyles = list.ToArray();
            }
            return GUI.BeginScrollView(r, pos, inner, false, false, GUIStyle.none, _vbar);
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

        /// <summary>Footsteps toggle. Bright when tracked, dim when not. Returns true when clicked.</summary>
        public static bool FeetToggle(Rect r, bool on, ref string tip)
        {
            var ev = Event.current;
            bool hover = r.Contains(ev.mousePosition);
            if (hover) Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1, 1, 1, on ? 0.14f : 0.08f));
            Color fill, line;
            if (on) { fill = Hex("F0A63A"); line = Outline; }
            else if (hover) { fill = Hex("C9BFAE"); line = Outline; }
            else { fill = new Color(0.55f, 0.53f, 0.50f, 0.55f); line = new Color(0.05f, 0.05f, 0.06f, 0.6f); }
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

        /// <summary>One line of text. If it doesn't fit, it ends in "..."; while <paramref name="active"/> it scrolls slowly
        /// to the end, holds, eases back, and repeats. When no longer active it scrolls back to the start.</summary>
        public static void Marquee(Rect r, string text, int size, Color color, FontStyle fs, bool active, string key, TextAnchor a = TextAnchor.UpperLeft)
        {
            text = text ?? "";
            float tw = TextW(text, size, fs);
            float over = tw - r.width;
            if (over <= 0.5f) { Label(r, text, size, color, fs, a); return; }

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
                Label(r, Ellipsize(text, r.width, size, fs), size, color, fs, a);
                return;
            }
            if (GameArt.FontsReady)
            {
                bool mid = a == TextAnchor.MiddleLeft || a == TextAnchor.MiddleCenter || a == TextAnchor.MiddleRight;
                GameArt.Text(r, text, size, color, FaceOf(size, fs), mid ? TextAnchor.MiddleLeft : TextAnchor.UpperLeft, false, Light(color) ? Outline : (Color?)null, s.Offset);
                return;
            }
            GUI.BeginGroup(r);
            GUI.Label(new Rect(-s.Offset, 0, tw + 4, r.height), text, S(size, color, fs, a));
            GUI.EndGroup();
        }

        static string Ellipsize(string text, float width, int size, FontStyle fs)
        {
            string key = size + "|" + fs + "|" + (int)width + "|" + GameArt.FontsReady + "|" + GameArt.Scale(size, GameArt.Face.Regular) + "|" + text;
            if (Ellipses.TryGetValue(key, out var cached)) return cached;
            int lo = 0, hi = text.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (TextW(text.Substring(0, mid).TrimEnd() + "...", size, fs) <= width) lo = mid; else hi = mid - 1;
            }
            string res = text.Substring(0, lo).TrimEnd(' ', '\u00B7', ',', '.') + "...";
            if (Ellipses.Count > 2000) Ellipses.Clear();
            Ellipses[key] = res;
            return res;
        }

        /// <summary>Small dark tooltip box at the mouse.</summary>
        public static void Tooltip(string tip)
        {
            if (string.IsNullOrEmpty(tip)) return;
            float w = TextW(tip, 12, FontStyle.Bold);
            var m = Event.current.mousePosition;
            var gm = GUI.matrix;
            float right = (Screen.width - gm.m03) / gm.m00, bottom = (Screen.height - gm.m13) / gm.m11;
            bool wrap = w > 420; // long ones flow over several lines
            if (wrap) w = 420;
            var r = new Rect(m.x + 14, m.y + 16, w + 18, wrap ? Height(tip, w, 12, FontStyle.Bold) + 14 : 24);
            if (r.xMax > right - 2) r.x = Mathf.Max(2, right - r.width - 2);
            if (r.yMax > bottom - 2) r.y = m.y - r.height - 6;
            if (!GameArt.Sliced(r, "button_border", 3, 3, 3, 3)) { Fill(r, Edge); Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Dark); }
            if (wrap) Label(new Rect(r.x + 9, r.y + 7, w, r.height - 14), tip, 12, Text, FontStyle.Bold, TextAnchor.UpperLeft, true);
            else Label(r, tip, 12, Text, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        public static float ChipH(int size = 11) => Mathf.Max(size + 8, LineH(size, FontStyle.Bold) + 8);

        /// <summary>Small coloured plate with light text, e.g. "Research".</summary>
        public static float Chip(float x, float y, string text, Color bg, int size = 11)
        {
            float w = TextW(text, size, FontStyle.Bold) + 14;
            var r = new Rect(x, y, w, ChipH(size));
            Fill(r, Outline);
            Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), bg);
            Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, 1), Color.Lerp(bg, Color.white, 0.25f));
            Label(r, text, size, Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            return w;
        }

        /// <summary>The game's tech point icon (red, green or blue) followed by a number. Returns the width used.</summary>
        public static float Points(float right, float y, float h, int value, Color want)
        {
            string icon = TechIcon(want);
            string t = value.ToString();
            float tw = TextW(t, 13, FontStyle.Bold);
            float iw = 0;
            if (icon != null)
            {
                var sz = GameArt.IconSize(icon) * GameArt.Unit;
                iw = sz.x + 3;
                GameArt.Icon(new Rect(right - tw - iw, y + (h - sz.y) / 2f, sz.x, sz.y), icon);
            }
            else
            {
                iw = 12;
                Tint(new Rect(right - tw - iw, y + h / 2f - 4, 8, 8), Circle, want);
            }
            Label(new Rect(right - tw, y, tw + 2, h), t, 13, Text, FontStyle.Bold, TextAnchor.MiddleLeft);
            return tw + iw;
        }

        static readonly Dictionary<int, string> TechIcons = new Dictionary<int, string>();

        static string TechIcon(Color want)
        {
            int ch = want.r >= want.g && want.r >= want.b ? 0 : want.g >= want.b ? 1 : 2;
            if (TechIcons.TryGetValue(ch, out var n)) return n;
            // pick the icon whose colour is closest to the one we want (blue, not purple)
            string best = null; float bestD = float.MaxValue;
            foreach (var name in new[] { "techno_point_icon01", "techno_point_icon02", "techno_point_icon03", "techno_point_icon04" })
            {
                var c = GameArt.IconTint(name);
                if (c.a <= 0) continue;
                float tot = Mathf.Max(0.01f, c.r + c.g + c.b), wt = Mathf.Max(0.01f, want.r + want.g + want.b);
                float d = Mathf.Abs(c.r / tot - want.r / wt) + Mathf.Abs(c.g / tot - want.g / wt) + Mathf.Abs(c.b / tot - want.b / wt);
                if (d < bestD) { bestD = d; best = name; }
            }
            if (best != null) TechIcons[ch] = best;
            return best;
        }
    }
}
