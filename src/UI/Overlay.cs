using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>Board A: the ledger panel under the day tracker (5 per page) plus Do Next.</summary>
    public class Overlay
    {
        public const float W = 316;
        const int PerPage = 5;
        const float RowH = 50;

        public int Tab;    // 0 all, 1 quests, 2 heard
        public int Page;
        public Rect LastRect; // in virtual units, for mouse-over checks
        bool _drag;
        string _tip;
        Vector2 _dragOff;

        static readonly string[] Tabs = { "All", "Quests", "Heard" };

        List<Entry> ListFor(Snapshot s, int tab)
        {
            switch (tab)
            {
                case 1: return s.Quests;
                case 2: return s.Heard;
                default:
                    var soon = s.Heard.Where(h => h.DueDay - s.Day <= 1);
                    var later = s.Heard.Where(h => h.DueDay - s.Day > 1);
                    return soon.Concat(s.Quests).Concat(later).ToList();
            }
        }

        public void Draw(Snapshot s, Plugin p)
        {
            float x = p.CfgX.Value, y = p.PanelY;

            if (p.Folded)
            {
                var r = new Rect(x, y, W, 36);
                Ledger.Card(r, Ledger.Parchment);
                var next = s.DoNext.FirstOrDefault();
                Ledger.Label(new Rect(x + 12, y + 2, W - 24, 32), "\u25B8  Quests " + s.Quests.Count + (s.Heard.Count > 0 ? " · Heard " + s.Heard.Count : "")
                    + (next != null ? "  ·  Next: " + next.Title : ""), 13, Ledger.Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
                if (Ledger.Click(r) == 1) p.Folded = false;
                LastRect = r;
                return;
            }

            _tip = null;
            float top = y;
            y = DrawQuests(s, p, x, y);
            if (p.CfgShowDoNext.Value) y = DrawDoNext(s, p, x, y + 10);
            LastRect = new Rect(x, top, W, y - top + 4);
            Ledger.Tooltip(_tip);
        }

        float DrawQuests(Snapshot s, Plugin p, float x, float y)
        {
            var list = ListFor(s, Tab);
            int pages = Math.Max(1, (list.Count + PerPage - 1) / PerPage);
            Page = Mathf.Clamp(Page, 0, pages - 1);
            int shown = Math.Min(PerPage, Math.Max(0, list.Count - Page * PerPage));
            float h = 12 + 26 + 6 + 30 + 8 + Math.Max(1, shown) * RowH + 8 + 34 + 10;
            var card = new Rect(x, y, W, h);
            Ledger.Card(card, Ledger.Parchment);
            float ix = x + 12, iw = W - 24, cy = y + 10;

            // header (drag handle)
            var head = new Rect(ix, cy, iw - 30, 26);
            Ledger.Label(head, "Quests & Tasks", 18, Ledger.Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            Ledger.Label(new Rect(ix, cy, iw - 34, 26), list.Count + " active", 12, Ledger.Ink2, FontStyle.Normal, TextAnchor.MiddleRight);
            if (Ledger.Button(new Rect(ix + iw - 26, cy + 2, 26, 22), "\u2013", Ledger.Dark, Ledger.Parchment, 14)) p.Folded = true;
            HandleDrag(head, p);
            cy += 32;

            // tabs
            Ledger.Fill(new Rect(ix, cy, iw, 30), Ledger.TabBg);
            float tw = (iw - 6) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var tr = new Rect(ix + 3 + i * tw, cy + 3, tw - (i < 2 ? 3 : 0), 24);
                bool on = Tab == i;
                int n = ListFor(s, i).Count;
                if (Ledger.Button(tr, Tabs[i] + " " + n, on ? Ledger.Dark : Ledger.TabBg, on ? Ledger.Parchment : Ledger.Dark, 13))
                { Tab = i; Page = 0; }
            }
            cy += 38;

            // rows
            if (shown == 0)
            {
                Ledger.HLine(ix, cy, iw, Ledger.Rule);
                Ledger.Label(new Rect(ix, cy + 8, iw, RowH - 12), Tab == 2
                    ? "Nothing heard yet. When an NPC mentions a day, it shows up here."
                    : "No active quests.", 12, Ledger.Ink2, FontStyle.Italic, TextAnchor.UpperLeft, true);
                cy += RowH;
            }
            for (int i = 0; i < shown; i++)
            {
                var e = list[Page * PerPage + i];
                DrawRow(e, p, ix, cy, iw);
                cy += RowH;
            }

            // pager
            Ledger.HLine(ix, cy + 2, iw, Ledger.Rule);
            cy += 10;
            if (Ledger.Button(new Rect(ix, cy, 44, 30), "\u2039", Ledger.Dark, Ledger.Parchment, 20, Page > 0)) Page--;
            if (Ledger.Button(new Rect(ix + iw - 44, cy, 44, 30), "\u203A", Ledger.Dark, Ledger.Parchment, 20, Page < pages - 1)) Page++;
            float dotsW = Math.Min(pages, 8) * 12;
            float labelW = 92;
            float startX = ix + iw / 2f - (dotsW + labelW) / 2f;
            for (int d = 0; d < Math.Min(pages, 8); d++)
                Ledger.Tint(new Rect(startX + d * 12, cy + 11, 8, 8), Ledger.Circle, d == Page ? Ledger.Dark : Ledger.Hex("BFAE88"));
            Ledger.Label(new Rect(startX + dotsW + 4, cy, labelW, 30), "Page " + (Page + 1) + " of " + pages, 12, Ledger.Ink2, FontStyle.Normal, TextAnchor.MiddleLeft);
            cy += 34;
            return y + h;
        }

        public static bool CanTrack(Entry e) => e != null && !e.NoWalk && (!string.IsNullOrEmpty(e.TargetCustomTag) || !string.IsNullOrEmpty(e.TargetObjId));

        const float FeetW = 27, FeetH = 27, FeetCol = 34;

        void DrawRow(Entry e, Plugin p, float x, float y, float w)
        {
            var row = new Rect(x, y, w, RowH);
            bool guided = p.GuideId == e.Id;
            bool hover = row.Contains(Event.current.mousePosition);
            if (guided) Ledger.Fill(new Rect(x - 4, y + 1, w + 8, RowH - 1), Ledger.Parchment2);
            else if (hover) Ledger.Fill(new Rect(x - 4, y + 1, w + 8, RowH - 1), Color.Lerp(Ledger.Parchment, Ledger.Parchment2, 0.5f));
            Ledger.HLine(x, y, w, Ledger.Rule);

            var c = Ledger.KindColor(e.Kind);
            var icon = new Rect(x, y + 8, 24, 24);
            Ledger.Fill(icon, c);
            string glyph = e.Kind == EntryKind.Heard ? "!" : e.Kind == EntryKind.NpcTask ? "\u263A" : "Q";
            Ledger.Label(icon, glyph, 14, Ledger.Parchment2, FontStyle.Bold, TextAnchor.MiddleCenter);

            // right column: footsteps (track / untrack)
            float textRight = x + w - FeetCol;
            if (CanTrack(e))
            {
                var feet = new Rect(x + w - FeetW, y + (RowH - FeetH) / 2f, FeetW, FeetH);
                if (Ledger.FeetToggle(feet, guided, ref _tip)) p.SetGuide(guided ? null : e.Id);
            }

            // badge, left of the footsteps
            float bw = 0;
            if (!string.IsNullOrEmpty(e.Badge))
            {
                var st = Ledger.S(12, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
                bw = st.CalcSize(new GUIContent(e.Badge)).x + 12;
                var br = new Rect(textRight - bw, y + 8, bw, 20);
                bool timed = e.Kind == EntryKind.Heard;
                Ledger.Fill(br, timed ? (e.Urgent ? Ledger.Red : Ledger.Dark) : Ledger.TabBg);
                Ledger.Label(br, e.Badge, 12, timed ? Ledger.Parchment2 : Ledger.Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            float tx = x + 33;
            string title = (Store.IsPinned(e.Id) ? "\u2605 " : "") + e.Title;
            Ledger.Marquee(new Rect(tx, y + 6, textRight - bw - 6 - tx, 18), title, 14, Ledger.Ink, FontStyle.Bold, hover, "t:" + e.Id);
            Ledger.Marquee(new Rect(tx, y + 25, textRight - 4 - tx, 16), e.Sub, 12, Ledger.Ink2, FontStyle.Normal, hover, "s:" + e.Id);
            if (e.Progress >= 0)
            {
                float pw = textRight - 4 - tx;
                Ledger.Fill(new Rect(tx, y + 42, pw, 4), Ledger.Rule);
                Ledger.Fill(new Rect(tx, y + 42, pw * Mathf.Clamp01(e.Progress), 4), Ledger.Green);
            }

            // anywhere else on the row: open the details
            if (Ledger.Click(row) > 0) p.OpenJournalAt(e);
        }
        float DrawDoNext(Snapshot s, Plugin p, float x, float y)
        {
            var items = s.DoNext;
            var top = items.FirstOrDefault();
            float ix = x + 12, iw = W - 24;

            float whyH = 0;
            if (top != null) whyH = Mathf.Min(Ledger.Height(top.Why, iw - 20, 12), 44);
            float titleH = top != null ? Mathf.Min(Ledger.Height(top.Title, iw - 20, 15, FontStyle.Bold), 40) : 0;
            float topCard = top != null ? 10 + 18 + 4 + titleH + 2 + whyH + 10 : 40;
            int rest = Math.Min(3, Math.Max(0, items.Count - 1));
            float h = 10 + 26 + 6 + topCard + 8 + rest * 24 + 22 + 8;
            Ledger.Card(new Rect(x, y, W, h), Ledger.Parchment);
            float cy = y + 10;

            Ledger.Label(new Rect(ix, cy, 120, 26), "Do Next", 18, Ledger.Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            // tech points
            float px = ix + iw;
            foreach (var pt in new[] { (s.Blue, Ledger.Blue), (s.Green, Ledger.Green), (s.Red, Ledger.Red) })
            {
                string t = "\u25CF " + pt.Item1;
                var st = Ledger.S(12, pt.Item2, FontStyle.Bold, TextAnchor.MiddleRight);
                float tw = st.CalcSize(new GUIContent(t)).x;
                px -= tw;
                GUI.Label(new Rect(px, cy, tw, 26), t, st);
                px -= 8;
            }
            cy += 32;

            if (top == null)
            {
                Ledger.Label(new Rect(ix, cy, iw, 40), "Nothing to suggest yet. Keep playing and this fills in.", 12, Ledger.Ink2, FontStyle.Italic, TextAnchor.UpperLeft, true);
                return y + h;
            }

            var tc = new Rect(ix, cy, iw, topCard);
            Ledger.Fill(tc, Ledger.Rule);
            Ledger.Fill(new Rect(tc.x + 1, tc.y + 1, tc.width - 2, tc.height - 2), p.GuideId == top.Id ? Ledger.Cream : Ledger.Parchment2);
            float ty = cy + 10;
            float cw = Ledger.Chip(ix + 10, ty, top.Tag ?? "Next", Ledger.KindColor(top.Kind, top.Tag));
            if (top.NoWalk) Ledger.Label(new Rect(ix + 16 + cw, ty, iw - cw - 26, 17), string.IsNullOrEmpty(top.TechId) ? "no walk needed" : "click to open in research", 11, Ledger.Ink2, FontStyle.Normal, TextAnchor.MiddleLeft);
            if (CanTrack(top) && Ledger.FeetToggle(new Rect(ix + iw - 8 - 24, ty - 3, 24, 24), p.GuideId == top.Id, ref _tip))
                p.SetGuide(p.GuideId == top.Id ? null : top.Id);
            ty += 22;
            Ledger.Label(new Rect(ix + 10, ty, iw - 20, titleH), top.Title, 15, Ledger.Ink, FontStyle.Bold, TextAnchor.UpperLeft, true);
            ty += titleH + 2;
            Ledger.Label(new Rect(ix + 10, ty, iw - 20, whyH), top.Why, 12, Ledger.Ink2, FontStyle.Normal, TextAnchor.UpperLeft, true);
            if (Ledger.Click(tc) > 0) { if (!string.IsNullOrEmpty(top.TechId)) p.GoToResearch(top); else p.OpenJournalAt(top); }
            cy += topCard + 8;

            for (int i = 1; i <= rest; i++)
            {
                var e = items[i];
                var rr = new Rect(ix, cy, iw, 22);
                if (rr.Contains(Event.current.mousePosition) || p.GuideId == e.Id) Ledger.Fill(new Rect(ix - 4, cy, iw + 8, 22), Ledger.Parchment2);
                float w = Ledger.Chip(ix, cy + 2, ShortTag(e.Tag), Ledger.KindColor(e.Kind, e.Tag));
                if (CanTrack(e) && Ledger.FeetToggle(new Rect(ix + iw - 20, cy + 1, 20, 20), p.GuideId == e.Id, ref _tip))
                    p.SetGuide(p.GuideId == e.Id ? null : e.Id);
                Ledger.Marquee(new Rect(ix + w + 8, cy, iw - w - 8 - 24, 22), e.Title, 13, Ledger.Ink, FontStyle.Normal, rr.Contains(Event.current.mousePosition), "n:" + e.Id, TextAnchor.MiddleLeft);
                if (Ledger.Click(rr) > 0) { if (!string.IsNullOrEmpty(e.TechId)) p.GoToResearch(e); else p.OpenJournalAt(e); }
                cy += 24;
            }
            Ledger.Label(new Rect(ix, cy + 2, iw, 18), p.CfgJournalKey.Value + " journal · " + p.CfgGuideKey.Value + " trail · " + p.CfgFoldKey.Value + " hide · click a row for details", 11, Ledger.Ink2, FontStyle.Normal, TextAnchor.MiddleLeft);
            return y + h;
        }

        static string ShortTag(string t) => t == "Research" ? "Rsch" : t == "Achievement" ? "Achv" : (t ?? "Next");

        void HandleDrag(Rect head, Plugin p)
        {
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0 && head.Contains(ev.mousePosition))
            {
                _drag = true;
                _dragOff = ev.mousePosition - new Vector2(p.CfgX.Value, p.PanelY);
                p.CfgY.Value = p.PanelY;
                p.CfgAnchor.Value = false; // moved by hand: stop following the tracker
                ev.Use();
            }
            else if (_drag && ev.type == EventType.MouseDrag)
            {
                var np = ev.mousePosition - _dragOff;
                p.CfgX.Value = Mathf.Max(0, np.x);
                p.CfgY.Value = Mathf.Max(0, np.y);
                ev.Use();
            }
            else if (_drag && ev.rawType == EventType.MouseUp)
            {
                _drag = false;
                p.Config.Save();
            }
        }
    }
}
