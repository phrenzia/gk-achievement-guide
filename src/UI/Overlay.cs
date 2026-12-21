using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>Board A: the quest panel under the day tracker (5 per page) plus Do Next, in the game's window style.</summary>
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

        static float Pad => Mathf.Max(12f, Ledger.Margin + 5f);

        public void Draw(Snapshot s, Plugin p)
        {
            float x = p.CfgX.Value, y = p.PanelY;

            if (p.Folded)
            {
                var r = new Rect(x, y, W, 40);
                Ledger.Window(r);
                var next = s.DoNext.FirstOrDefault();
                Ledger.Label(new Rect(x + Pad, y, W - Pad * 2, 40), "> Quests " + s.Quests.Count + (s.Heard.Count > 0 ? "  -  Heard " + s.Heard.Count : "")
                    + (next != null ? "  -  Next: " + next.Title : ""), 13, Ledger.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
                if (Ledger.Click(r) == 1) p.Folded = false;
                LastRect = r;
                return;
            }

            _tip = null;
            float top = y;
            y = DrawQuests(s, p, x, y);
            if (p.CfgShowDoNext.Value) y = DrawDoNext(s, p, x, y + 8);
            LastRect = new Rect(x, top, W, y - top + 4);
            Ledger.Tooltip(_tip);
        }

        float DrawQuests(Snapshot s, Plugin p, float x, float y)
        {
            var list = ListFor(s, Tab);
            int pages = Math.Max(1, (list.Count + PerPage - 1) / PerPage);
            Page = Mathf.Clamp(Page, 0, pages - 1);
            int shown = Math.Min(PerPage, Math.Max(0, list.Count - Page * PerPage));
            float pad = Pad;
            float h = pad + 30 + 6 + 30 + 8 + Math.Max(1, shown) * RowH + 8 + 30 + pad;
            var card = new Rect(x, y, W, h);
            Ledger.Window(card);
            float ix = x + pad, iw = W - pad * 2, cy = y + pad;

            // header (drag handle): gold title, count, fold button
            var head = new Rect(ix, cy, iw - 30, 30);
            Ledger.Label(new Rect(ix + 2, cy, iw - 36, 30), "Quests & Tasks", 18, Ledger.Title, FontStyle.Bold, TextAnchor.MiddleLeft);
            if (Ledger.Button(new Rect(ix + iw - 26, cy + 4, 26, 22), "-", Ledger.Dark, Ledger.Text, 14)) p.Folded = true;
            HandleDrag(head, p);
            cy += 36;

            // tabs on a brown header strip, like the game's character window
            Ledger.Strip(new Rect(ix, cy, iw, 30));
            float tw = (iw - 6) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var tr = new Rect(ix + 3 + i * tw, cy + 3, tw - (i < 2 ? 2 : 0), 24);
                int n = ListFor(s, i).Count;
                if (Ledger.Tab(tr, Tabs[i] + " " + n, Tab == i, 13)) { Tab = i; Page = 0; }
            }
            cy += 38;

            // rows
            if (shown == 0)
            {
                Ledger.Label(new Rect(ix + 4, cy + 8, iw - 8, RowH - 12), Tab == 2
                    ? "Nothing heard yet. When an NPC mentions a day, it shows up here."
                    : "No active quests.", 12, Ledger.Text2, FontStyle.Normal, TextAnchor.UpperLeft, true);
                cy += RowH;
            }
            for (int i = 0; i < shown; i++)
            {
                var e = list[Page * PerPage + i];
                DrawRow(e, p, ix, cy, iw, i > 0);
                cy += RowH;
            }

            // pager
            Ledger.Sep(ix, cy + 2, iw);
            cy += 10;
            if (Ledger.Button(new Rect(ix, cy, 40, 26), "<", Ledger.Dark, Ledger.Text, 14, Page > 0)) Page--;
            if (Ledger.Button(new Rect(ix + iw - 40, cy, 40, 26), ">", Ledger.Dark, Ledger.Text, 14, Page < pages - 1)) Page++;
            float dotsW = Math.Min(pages, 8) * 12;
            float labelW = Ledger.TextW("Page " + (Page + 1) + " of " + pages, 12) + 4;
            float startX = ix + iw / 2f - (dotsW + 6 + labelW) / 2f;
            for (int d = 0; d < Math.Min(pages, 8); d++)
            {
                var dr = new Rect(startX + d * 12, cy + 9, 8, 8);
                Ledger.Fill(dr, Ledger.Outline);
                Ledger.Fill(new Rect(dr.x + 1, dr.y + 1, 6, 6), d == Page ? Ledger.Title : Ledger.Hex("4A4A52"));
            }
            Ledger.Label(new Rect(startX + dotsW + 6, cy, labelW, 26), "Page " + (Page + 1) + " of " + pages, 12, Ledger.Text2, FontStyle.Normal, TextAnchor.MiddleLeft);
            return y + h;
        }

        public static bool CanTrack(Entry e) => e != null && !e.NoWalk && (!string.IsNullOrEmpty(e.TargetCustomTag) || !string.IsNullOrEmpty(e.TargetObjId));

        const float FeetW = 27, FeetH = 27, FeetCol = 34;

        void DrawRow(Entry e, Plugin p, float x, float y, float w, bool sep)
        {
            var row = new Rect(x, y, w, RowH);
            bool guided = p.GuideId == e.Id;
            bool hover = row.Contains(Event.current.mousePosition);
            if (sep) Ledger.Sep(x, y, w);
            if (guided)
            {
                Ledger.Fill(new Rect(x, y + 2, w, RowH - 2), new Color(0.91f, 0.75f, 0.5f, 0.10f));
                Ledger.Fill(new Rect(x, y + 4, 3, RowH - 6), Ledger.Title);
            }
            else if (hover) Ledger.Fill(new Rect(x, y + 2, w, RowH - 2), new Color(1, 1, 1, 0.05f));

            var c = Ledger.KindColor(e.Kind);
            var icon = new Rect(x + 6, y + 9, 22, 22);
            Ledger.Fill(icon, Ledger.Outline);
            Ledger.Fill(new Rect(icon.x + 1, icon.y + 1, icon.width - 2, icon.height - 2), c);
            Ledger.Fill(new Rect(icon.x + 1, icon.y + 1, icon.width - 2, 1), Color.Lerp(c, Color.white, 0.3f));
            string glyph = e.Kind == EntryKind.Heard ? "!" : e.Kind == EntryKind.NpcTask ? "?" : "Q";
            Ledger.Label(icon, glyph, 13, Ledger.Text, FontStyle.Bold, TextAnchor.MiddleCenter);

            // right column: footsteps (track / untrack)
            float textRight = x + w - FeetCol;
            if (CanTrack(e))
            {
                var feet = new Rect(x + w - FeetW - 2, y + (RowH - FeetH) / 2f, FeetW, FeetH);
                if (Ledger.FeetToggle(feet, guided, ref _tip)) p.SetGuide(guided ? null : e.Id);
            }

            // badge, left of the footsteps
            float bw = 0;
            if (!string.IsNullOrEmpty(e.Badge))
            {
                bw = Ledger.TextW(e.Badge, 11, FontStyle.Bold) + 14;
                bool timed = e.Kind == EntryKind.Heard;
                Ledger.Chip(textRight - bw, y + 8, e.Badge, timed ? (e.Urgent ? Ledger.Red : Ledger.Hex("4A3A5E")) : Ledger.Hex("3A3B44"), 11);
            }

            float tx = x + 36;
            string title = (Store.IsPinned(e.Id) ? "* " : "") + e.Title;
            Ledger.Marquee(new Rect(tx, y + 7, textRight - bw - 6 - tx, 18), title, 14, guided ? Ledger.Yellow : Ledger.Text, FontStyle.Bold, hover, "t:" + e.Id);
            Ledger.Marquee(new Rect(tx, y + 27, textRight - 4 - tx, 16), e.Sub, 12, Ledger.Text2, FontStyle.Normal, hover, "s:" + e.Id);
            if (e.Progress >= 0)
            {
                float pw = textRight - 4 - tx;
                Ledger.Fill(new Rect(tx, y + 44, pw, 4), Ledger.Outline);
                Ledger.Fill(new Rect(tx + 1, y + 45, (pw - 2) * Mathf.Clamp01(e.Progress), 2), Ledger.Good);
            }

            // anywhere else on the row: open the details
            if (Ledger.Click(row) > 0) p.OpenJournalAt(e);
        }

        float DrawDoNext(Snapshot s, Plugin p, float x, float y)
        {
            var items = s.DoNext;
            var top = items.FirstOrDefault();
            float pad = Pad;
            float ix = x + pad, iw = W - pad * 2;

            float whyH = 0;
            if (top != null) whyH = Mathf.Min(Ledger.Height(top.Why, iw - 20, 12), 48);
            float titleH = top != null ? Mathf.Min(Ledger.Height(top.Title, iw - 20, 14, FontStyle.Bold), 44) : 0;
            float topCard = top != null ? 10 + Ledger.ChipH() + 6 + titleH + 4 + whyH + 10 : 40;
            int rest = Math.Min(3, Math.Max(0, items.Count - 1));
            float h = pad + 30 + 6 + topCard + 8 + rest * 24 + 22 + pad - 4;
            Ledger.Window(new Rect(x, y, W, h));
            float cy = y + pad;

            Ledger.Label(new Rect(ix + 2, cy, 140, 30), "Do Next", 18, Ledger.Title, FontStyle.Bold, TextAnchor.MiddleLeft);
            // tech points, with the game's own icons
            float px = ix + iw;
            foreach (var pt in new[] { (s.Blue, Ledger.Hex("3C7BE0")), (s.Green, Ledger.Hex("5FB83C")), (s.Red, Ledger.Hex("D23C2E")) })
                px -= Ledger.Points(px, cy, 30, pt.Item1, pt.Item2) + 10;
            cy += 36;

            if (top == null)
            {
                Ledger.Label(new Rect(ix + 4, cy, iw - 8, 40), "Nothing to suggest yet. Keep playing and this fills in.", 12, Ledger.Text2, FontStyle.Normal, TextAnchor.UpperLeft, true);
                return y + h;
            }

            var tc = new Rect(ix, cy, iw, topCard);
            bool tcHover = tc.Contains(Event.current.mousePosition);
            Ledger.Inset(tc, p.GuideId == top.Id || tcHover);
            float ty = cy + 10;
            float cw = Ledger.Chip(ix + 10, ty, top.Tag ?? "Next", Ledger.KindColor(top.Kind, top.Tag));
            if (top.NoWalk) Ledger.Label(new Rect(ix + 18 + cw, ty, iw - cw - 26, 19), string.IsNullOrEmpty(top.TechId) ? "no walk needed" : "click to open in research", 11, Ledger.Text2, FontStyle.Normal, TextAnchor.MiddleLeft);
            if (CanTrack(top) && Ledger.FeetToggle(new Rect(ix + iw - 10 - 24, ty - 3, 24, 24), p.GuideId == top.Id, ref _tip))
                p.SetGuide(p.GuideId == top.Id ? null : top.Id);
            ty += Ledger.ChipH() + 6;
            Ledger.Label(new Rect(ix + 10, ty, iw - 20, titleH), top.Title, 14, Ledger.Yellow, FontStyle.Bold, TextAnchor.UpperLeft, true);
            ty += titleH + 4;
            Ledger.Label(new Rect(ix + 10, ty, iw - 20, whyH), top.Why, 12, Ledger.Text, FontStyle.Normal, TextAnchor.UpperLeft, true);
            if (Ledger.Click(tc) > 0) { if (!string.IsNullOrEmpty(top.TechId)) p.GoToResearch(top); else p.OpenJournalAt(top); }
            cy += topCard + 8;

            for (int i = 1; i <= rest; i++)
            {
                var e = items[i];
                var rr = new Rect(ix, cy, iw, 22);
                bool hov = rr.Contains(Event.current.mousePosition);
                if (hov || p.GuideId == e.Id) Ledger.Fill(new Rect(ix, cy, iw, 22), new Color(1, 1, 1, p.GuideId == e.Id ? 0.08f : 0.05f));
                float w = Ledger.Chip(ix + 2, cy + 11 - Ledger.ChipH() / 2, ShortTag(e.Tag), Ledger.KindColor(e.Kind, e.Tag));
                if (CanTrack(e) && Ledger.FeetToggle(new Rect(ix + iw - 22, cy + 1, 20, 20), p.GuideId == e.Id, ref _tip))
                    p.SetGuide(p.GuideId == e.Id ? null : e.Id);
                Ledger.Marquee(new Rect(ix + w + 10, cy, iw - w - 10 - 26, 22), e.Title, 13, Ledger.Text, FontStyle.Normal, hov, "n:" + e.Id, TextAnchor.MiddleLeft);
                if (Ledger.Click(rr) > 0) { if (!string.IsNullOrEmpty(e.TechId)) p.GoToResearch(e); else p.OpenJournalAt(e); }
                cy += 24;
            }
            Ledger.Label(new Rect(ix + 2, cy + 2, iw - 4, 18), p.CfgJournalKey.Value + " journal  -  " + p.CfgGuideKey.Value + " trail  -  " + p.CfgFoldKey.Value + " hide", 11, Ledger.Text2, FontStyle.Normal, TextAnchor.MiddleLeft);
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
