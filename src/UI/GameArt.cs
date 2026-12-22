using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>
    /// Borrows the game's own UI art at runtime: window frames, header strips, buttons, parchment,
    /// and the bitmap pixel fonts. Nothing is shipped with the mod; if something can't be found
    /// the caller falls back to flat colours and Unity's font.
    /// </summary>
    public static class GameArt
    {
        // ---------------- sprites ----------------

        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static float _nextSpriteScan;
        static readonly HashSet<string> NoSprite = new HashSet<string>();

        public static Sprite Sprite(string name)
        {
            if (Sprites.TryGetValue(name, out var s) && s != null) return s;
            // scanning every sprite in the game is slow (a visible hitch): never rescan for a name a full in-game scan missed
            if (NoSprite.Contains(name) || Time.unscaledTime < _nextSpriteScan) return null;
            _nextSpriteScan = Time.unscaledTime + 5f;
            foreach (var sp in Resources.FindObjectsOfTypeAll<Sprite>())
                if (sp != null && !Sprites.ContainsKey(sp.name)) Sprites[sp.name] = sp;
            if (Sprites.TryGetValue(name, out s)) return s;
            if (GameData.InGame) NoSprite.Add(name);
            return null;
        }

        /// <summary>Size of small panels and slots. The game draws its own HUD at the same pixel size at every resolution
        /// it offers (up to 1440p), so ours stays 1 there too and only grows, in whole steps, on 4K and up.</summary>
        public static int UiK => Mathf.Max(1, Mathf.Min(Screen.height / 1080, Screen.width / 1280));

        /// <summary>Screen pixels per art pixel for panels: matches the game's own UI.</summary>
        public static int ArtPx => 2 * UiK;

        /// <summary>The scale a window was designed at. Text and frames keep the proportions they have there, so a layout that
        /// fits once fits at any resolution. 0 = drawing in real screen pixels.</summary>
        public static float RefK = 0f;

        /// <summary>Virtual units per art pixel under the current GUI.matrix.</summary>
        public static float Unit => RefK > 0 ? 2f / RefK : ArtPx / Mathf.Max(0.01f, GUI.matrix.m00);

        /// <summary>Nine-slice a sprite into r. Borders are in art pixels.</summary>
        public static bool Sliced(Rect r, string sprite, int l, int t, int rt, int b, Color? tint = null, float unit = -1)
        {
            var sp = Sprite(sprite);
            if (sp == null) return false;
            if (Event.current.type != EventType.Repaint) return true;
            float u = unit > 0 ? unit : Unit;
            var tex = sp.texture;
            var tr = sp.textureRect;
            float tw = tex.width, th = tex.height;

            // never let the corners overlap on small rects
            float L = l * u, R = rt * u, T = t * u, B = b * u;
            if (L + R > r.width) { float f = r.width / (L + R); L *= f; R *= f; }
            if (T + B > r.height) { float f = r.height / (T + B); T *= f; B *= f; }

            float[] xs = { r.x, r.x + L, r.xMax - R, r.xMax };
            float[] ys = { r.y, r.y + T, r.yMax - B, r.yMax };
            float[] us = { tr.x, tr.x + l, tr.xMax - rt, tr.xMax };
            float[] vs = { tr.yMax, tr.yMax - t, tr.y + b, tr.y }; // texture v grows upward

            var old = GUI.color;
            GUI.color = tint ?? Color.white;
            for (int iy = 0; iy < 3; iy++)
                for (int ix = 0; ix < 3; ix++)
                {
                    var dst = new Rect(xs[ix], ys[iy], xs[ix + 1] - xs[ix], ys[iy + 1] - ys[iy]);
                    if (dst.width <= 0 || dst.height <= 0) continue;
                    var uv = new Rect(us[ix] / tw, vs[iy + 1] / th, (us[ix + 1] - us[ix]) / tw, (vs[iy] - vs[iy + 1]) / th);
                    if (!Defer.Draw(dst, tex, uv)) GUI.DrawTextureWithTexCoords(dst, tex, uv);
                }
            GUI.color = old;
            return true;
        }

        /// <summary>Draw a whole sprite stretched into r.</summary>
        public static bool Whole(Rect r, string sprite, Color? tint = null)
        {
            var sp = Sprite(sprite);
            if (sp == null) return false;
            if (Event.current.type != EventType.Repaint) return true;
            var tex = sp.texture; var tr = sp.textureRect;
            var old = GUI.color; GUI.color = tint ?? Color.white;
            var wuv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            if (!Defer.Draw(r, tex, wuv)) GUI.DrawTextureWithTexCoords(r, tex, wuv);
            GUI.color = old;
            return true;
        }

        public static Vector2 SpriteSize(string sprite)
        {
            var sp = Sprite(sprite);
            return sp == null ? Vector2.zero : sp.textureRect.size;
        }

        // ---------------- atlas icons (NGUI gui_atlas) ----------------

        static UIAtlas _atlas;
        static float _nextAtlasScan;

        static UIAtlas Atlas
        {
            get
            {
                if (_atlas != null) return _atlas;
                if (Time.unscaledTime < _nextAtlasScan) return null;
                _nextAtlasScan = Time.unscaledTime + 2f;
                _atlas = Resources.FindObjectsOfTypeAll<UIAtlas>().FirstOrDefault(a => a.name == "gui_atlas");
                return _atlas;
            }
        }

        /// <summary>Draws an icon from the game's GUI atlas (e.g. tech point icons). Returns false if missing.</summary>
        public static bool Icon(Rect r, string name, Color? tint = null)
        {
            var a = Atlas;
            var sd = a?.GetSprite(name);
            var tex = a?.texture;
            if (sd == null || tex == null) return false;
            if (Event.current.type != EventType.Repaint) return true;
            var uv = new Rect(sd.x / (float)tex.width, 1f - (sd.y + sd.height) / (float)tex.height, sd.width / (float)tex.width, sd.height / (float)tex.height);
            var old = GUI.color; GUI.color = tint ?? Color.white;
            if (!Defer.Draw(r, tex, uv)) GUI.DrawTextureWithTexCoords(r, tex, uv);
            GUI.color = old;
            return true;
        }

        public static Vector2 IconSize(string name)
        {
            var sd = Atlas?.GetSprite(name);
            return sd == null ? Vector2.zero : new Vector2(sd.width, sd.height);
        }

        static Color32[] _atlasPx;
        static int _atlasW, _atlasH;

        /// <summary>Readable copy of the GUI atlas (the original isn't CPU-readable).</summary>
        static bool AtlasPixels()
        {
            if (_atlasPx != null) return true;
            var tex = Atlas?.texture;
            if (tex == null) return false;
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            try
            {
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                copy.Apply();
                _atlasPx = copy.GetPixels32();
                _atlasW = tex.width; _atlasH = tex.height;
                UnityEngine.Object.Destroy(copy);
            }
            finally { RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
            return true;
        }

        /// <summary>Average colour of an atlas icon, used to tell the tech point icons apart.</summary>
        public static Color IconTint(string name)
        {
            var sd = Atlas?.GetSprite(name);
            if (sd == null || !AtlasPixels()) return Color.clear;
            float r = 0, g = 0, b = 0, n = 0;
            for (int y = 0; y < sd.height; y++)
                for (int x = 0; x < sd.width; x++)
                {
                    int ty = _atlasH - 1 - (sd.y + y);
                    var c = _atlasPx[ty * _atlasW + sd.x + x];
                    if (c.a < 200) continue;
                    r += c.r; g += c.g; b += c.b; n++;
                }
            return n == 0 ? Color.clear : new Color(r / n / 255f, g / n / 255f, b / n / 255f);
        }

        // ---------------- bitmap fonts ----------------

        public enum Face { Regular, Bold, Title }

        static readonly Dictionary<Face, UIFont> Fonts = new Dictionary<Face, UIFont>();
        static float _nextFontScan;

        static readonly string[] FontNames = { "small_font", "small_font_bold", "gothic_font" };

        static UIFont Font(Face f)
        {
            if (Fonts.TryGetValue(f, out var u) && u != null) return u;
            if (Time.unscaledTime < _nextFontScan) return null;
            _nextFontScan = Time.unscaledTime + 2f;
            var all = Resources.FindObjectsOfTypeAll<UIFont>();
            for (int i = 0; i < FontNames.Length; i++)
            {
                var found = all.FirstOrDefault(x => x.name == FontNames[i] && x.bmFont != null && x.bmFont.isValid);
                if (found != null) Fonts[(Face)i] = found;
            }
            return Fonts.TryGetValue(f, out u) ? u : null;
        }

        public static bool FontsReady => Font(Face.Regular) != null && Font(Face.Bold) != null && AtlasPixels();

        class Metrics { public int Top, Height, Space; }
        static readonly Dictionary<Face, Metrics> Metric = new Dictionary<Face, Metrics>();

        static Metrics M(Face f)
        {
            if (Metric.TryGetValue(f, out var m)) return m;
            var bm = Font(f).bmFont;
            int top = int.MaxValue, bottom = int.MinValue;
            foreach (char c in "AQgjy|()[]Wq'")
            {
                var g = bm.GetGlyph(c);
                if (g == null) continue;
                top = Math.Min(top, g.offsetY);
                bottom = Math.Max(bottom, g.offsetY + g.height);
            }
            if (top == int.MaxValue) { top = 0; bottom = bm.charSize; }
            var sp = bm.GetGlyph(' ');
            var i = bm.GetGlyph('n');
            m = new Metrics { Top = top, Height = bottom - top, Space = sp != null && sp.advance > 0 ? sp.advance : (i != null ? i.advance / 2 + 1 : 3) };
            Metric[f] = m;
            return m;
        }

        static readonly Dictionary<char, string> Swaps = new Dictionary<char, string>
        {
            { '\u00B7', "-" }, { '\u2022', "-" }, { '\u203A', ">" }, { '\u2039', "<" }, { '\u2013', "-" }, { '\u2014', "-" },
            { '\u2026', "..." }, { '\u2605', "*" }, { '\u2713', "v" }, { '\u263A', "@" }, { '\u25CF', "o" }, { '\u25B8', ">" },
            { '\u2018', "'" }, { '\u2019', "'" }, { '\u201C', "\"" }, { '\u201D', "\"" }, { '\u00D7', "x" },
        };

        /// <summary>Picks the face to use for this text: gothic for titles only if it has every letter.</summary>
        public static Face Pick(Face want, string text)
        {
            if (want != Face.Title) return want;
            var f = Font(Face.Title);
            if (f == null) return Face.Bold;
            foreach (char c in text)
                if (c != ' ' && f.bmFont.GetGlyph(c) == null && !Swaps.ContainsKey(c)) return Face.Bold;
            return Face.Title;
        }

        static string Clean(Face f, string s)
        {
            var bm = Font(f).bmFont;
            System.Text.StringBuilder sb = null;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == ' ' || bm.GetGlyph(c) != null) { sb?.Append(c); continue; }
                if (sb == null) sb = new System.Text.StringBuilder(s.Substring(0, i));
                if (Swaps.TryGetValue(c, out var r)) sb.Append(r);
                else if (bm.GetGlyph(char.ToUpperInvariant(c)) != null) sb.Append(char.ToUpperInvariant(c));
                else if (bm.GetGlyph(char.ToLowerInvariant(c)) != null) sb.Append(char.ToLowerInvariant(c));
                else sb.Append('?');
            }
            return sb?.ToString() ?? s;
        }

        /// <summary>Extra font pixels between letters (the game's labels use 0 or 1).</summary>
        public static int Spacing = 0;

        /// <summary>Width in font pixels.</summary>
        public static int WidthPx(Face f, string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            s = Clean(f, s);
            var bm = Font(f).bmFont; var m = M(f);
            int w = 0, prev = -1;
            foreach (char c in s)
            {
                if (c == ' ') { w += m.Space; prev = -1; continue; }
                var g = bm.GetGlyph(c);
                if (g == null) continue;
                if (prev >= 0) w += g.GetKerning(prev);
                w += g.advance + Spacing;
                prev = c;
            }
            return Math.Max(0, w - Spacing);
        }

        public static int LineHeightPx(Face f) => M(f).Height;

        /// <summary>Screen pixels per font pixel for a requested size (old Arial sizes: 14 is body text).</summary>
        public static float TextBoost = 1f;

        public static int FontPx(int size, Face f)
        {
            // follow the panel's own scale, so text stays in proportion to it; big windows ask for a bigger size
            float want = (RefK > 0 ? RefK : GUI.matrix.m00) * TextBoost * size / 14f;
            return Mathf.Max(1, Mathf.RoundToInt(want));
        }

        // ---------- baked text ----------

        class Baked { public Texture2D Tex; public int W, H; public int Used; }
        static readonly Dictionary<string, Baked> Cache = new Dictionary<string, Baked>();

        static Baked Bake(Face f, string s, Color32 col, Color32 outline, bool hasOutline, int up)
        {
            string key = up + "|" + (int)f + "|" + col.r + "," + col.g + "," + col.b + "," + col.a + "|" + (hasOutline ? outline.r + "," + outline.g + "," + outline.b + "," + outline.a : "-") + "|" + s;
            if (Cache.TryGetValue(key, out var b) && b.Tex != null) { b.Used = Time.frameCount; return b; }

            s = Clean(f, s);
            var font = Font(f); var bm = font.bmFont; var m = M(f);
            var uv = font.uvRect;
            int sx = Mathf.RoundToInt(uv.xMin * _atlasW);
            int sTop = Mathf.RoundToInt((1f - uv.yMax) * _atlasH);
            int pad = hasOutline ? 1 : 0;
            int w = WidthPx(f, s) + pad * 2, h = m.Height + pad * 2;
            w = Math.Max(1, w);
            var px = new Color32[w * h]; // top-down
            int x = pad, prev = -1;
            foreach (char c in s)
            {
                if (c == ' ') { x += m.Space; prev = -1; continue; }
                var g = bm.GetGlyph(c);
                if (g == null) continue;
                if (prev >= 0) x += g.GetKerning(prev);
                int ox = x + g.offsetX, oy = pad + g.offsetY - m.Top;
                for (int gy = 0; gy < g.height; gy++)
                {
                    int dy = oy + gy;
                    if (dy < 0 || dy >= h) continue;
                    int ay = _atlasH - 1 - (sTop + g.y + gy);
                    if (ay < 0 || ay >= _atlasH) continue;
                    for (int gx = 0; gx < g.width; gx++)
                    {
                        int dx = ox + gx;
                        if (dx < 0 || dx >= w) continue;
                        int ax = sx + g.x + gx;
                        if (ax < 0 || ax >= _atlasW) continue;
                        var src = _atlasPx[ay * _atlasW + ax];
                        if (src.a < 8) continue;
                        px[dy * w + dx] = new Color32((byte)(src.r * col.r / 255), (byte)(src.g * col.g / 255), (byte)(src.b * col.b / 255), (byte)(src.a * col.a / 255));
                    }
                }
                x += g.advance + Spacing;
                prev = c;
            }
            if (hasOutline)
            {
                var o = new Color32[px.Length];
                for (int yy = 0; yy < h; yy++)
                    for (int xx = 0; xx < w; xx++)
                    {
                        if (px[yy * w + xx].a > 100) continue;
                        bool near = false;
                        for (int ny = -1; ny <= 1 && !near; ny++)
                            for (int nx = -1; nx <= 1 && !near; nx++)
                            {
                                int qx = xx + nx, qy = yy + ny;
                                if (qx >= 0 && qx < w && qy >= 0 && qy < h && px[qy * w + qx].a > 100) near = true;
                            }
                        if (near) o[yy * w + xx] = outline;
                    }
                for (int i = 0; i < px.Length; i++) if (o[i].a > 0) px[i] = o[i];
            }
            // "up": enlarged in whole steps first, so an in-between size can be smoothed down evenly
            int tw = w * up, th = h * up;
            var flipped = new Color32[tw * th];
            for (int yy = 0; yy < th; yy++)
                for (int xx = 0; xx < tw; xx++) flipped[(th - 1 - yy) * tw + xx] = px[yy / up * w + xx / up];
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = up > 1 ? FilterMode.Bilinear : FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(flipped);
            tex.Apply(false, true);

            if (Cache.Count > 1500) Trim();
            b = new Baked { Tex = tex, W = w, H = h, Used = Time.frameCount };
            Cache[key] = b;
            return b;
        }

        static void Trim()
        {
            int cutoff = Time.frameCount - 120;
            foreach (var k in Cache.Where(kv => kv.Value.Used < cutoff).Select(kv => kv.Key).ToList())
            {
                UnityEngine.Object.Destroy(Cache[k].Tex);
                Cache.Remove(k);
            }
        }

        // ---------- layout in virtual units ----------

        /// <summary>Virtual units per font pixel at this size.</summary>
        public static float Scale(int size, Face f) => FontPx(size, f) / (RefK > 0 ? RefK : Mathf.Max(0.01f, GUI.matrix.m00));

        public static float Width(string s, int size, Face f) { f = Pick(f, s ?? ""); return WidthPx(f, s ?? "") * Scale(size, f); }

        public static float LineH(int size, Face f) => M(f).Height * Scale(size, f);

        static float Gap(int size, Face f) => Mathf.Max(2, Mathf.RoundToInt(M(f).Height * 0.35f)) * Scale(size, f);

        public static List<string> Wrap(string s, float width, int size, Face f)
        {
            var lines = new List<string>();
            float sc = Scale(size, f);
            foreach (var para in (s ?? "").Replace("\r", "").Split('\n'))
            {
                var words = para.Split(' ');
                string cur = "";
                foreach (var word in words)
                {
                    string next = cur.Length == 0 ? word : cur + " " + word;
                    if (WidthPx(f, next) * sc <= width || cur.Length == 0) { cur = next; continue; }
                    lines.Add(cur);
                    cur = word;
                }
                // a single word wider than the line: cut it
                while (WidthPx(f, cur) * sc > width && cur.Length > 1)
                {
                    int n = cur.Length - 1;
                    while (n > 1 && WidthPx(f, cur.Substring(0, n)) * sc > width) n--;
                    lines.Add(cur.Substring(0, n));
                    cur = cur.Substring(n);
                }
                lines.Add(cur);
            }
            return lines;
        }

        public static float Height(string s, float width, int size, Face f)
        {
            f = Pick(f, s ?? "");
            int n = Wrap(s, width, size, f).Count;
            return n * LineH(size, f) + (n - 1) * Gap(size, f);
        }

        /// <summary>Draws pixel text. Single lines are clipped to the rect's width; wrapped text flows down.</summary>
        public static void Text(Rect r, string s, int size, Color color, Face f, TextAnchor a, bool wrap, Color? outline, float offsetX = 0)
        {
            if (string.IsNullOrEmpty(s) || Event.current.type != EventType.Repaint) return;
            f = Pick(f, s);
            float sc = Scale(size, f);
            var lines = wrap ? Wrap(s, r.width, size, f) : new List<string> { s };
            float lh = M(f).Height * sc, gap = Gap(size, f);
            float total = lines.Count * lh + (lines.Count - 1) * gap;
            float y;
            switch (a)
            {
                case TextAnchor.MiddleLeft: case TextAnchor.MiddleCenter: case TextAnchor.MiddleRight: y = r.y + (r.height - total) / 2f; break;
                case TextAnchor.LowerLeft: case TextAnchor.LowerCenter: case TextAnchor.LowerRight: y = r.yMax - total; break;
                default: y = r.y; break;
            }
            float pad = outline.HasValue ? sc : 0;
            float k = Mathf.Max(0.01f, GUI.matrix.m00);
            // whole-number sizes stay pixel-crisp; anything in between is drawn from an enlarged copy
            float real = sc * k;
            int up = Mathf.Abs(real - Mathf.Round(real)) < 0.02f && real > 0.9f ? 1 : Mathf.Clamp(Mathf.CeilToInt(real), 2, 6);
            float cx0 = r.x - pad, cx1 = r.xMax + pad; // single lines are cut off here
            foreach (var line in lines)
            {
                var b = Bake(f, line, color, outline ?? Color.clear, outline.HasValue, up);
                float w = b.W * sc, h = b.H * sc;
                float lw = w - pad * 2;
                float x;
                switch (a)
                {
                    case TextAnchor.UpperCenter: case TextAnchor.MiddleCenter: case TextAnchor.LowerCenter: x = (r.width - lw) / 2f; break;
                    case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight: x = r.width - lw; break;
                    default: x = 0; break;
                }
                float sxp = r.x + x - pad - offsetX;
                float syp = y - pad;
                // snap to whole screen pixels so the pixel font stays crisp
                sxp = Mathf.Round(sxp * k) / k; syp = Mathf.Round(syp * k) / k;
                var dst = new Rect(sxp, syp, w, h);
                var uv = new Rect(0, 0, 1, 1);
                if (!wrap && (dst.x < cx0 || dst.xMax > cx1))
                {
                    float a0 = Mathf.Max(dst.x, cx0), a1 = Mathf.Min(dst.xMax, cx1);
                    if (a1 <= a0) { y += lh + gap; continue; }
                    uv = new Rect((a0 - dst.x) / w, 0, (a1 - a0) / w, 1);
                    dst = new Rect(a0, dst.y, a1 - a0, h);
                }
                if (!Defer.Draw(dst, b.Tex, uv)) GUI.DrawTextureWithTexCoords(dst, b.Tex, uv);
                y += lh + gap;
            }
        }
    }
}
