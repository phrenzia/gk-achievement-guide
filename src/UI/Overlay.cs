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
        public bool Holding => _pressed || _drag || _barHeld; // the title is held: the panel keeps the mouse until it is let go
        const int MaxRows = 5;    // "You can also do now": rows on show, the wheel reaches the rest
        int _first;               // first row on show
        float _wheel;             // part of a wheel step, for touchpads
        bool _barHeld;            // the list's scrollbar is being dragged
        string _tip;
        float _room = 9999; // tallest the panel may be here
        bool _pressed;           // the title is held down, but the mouse hasn't moved far enough to count as a drag yet
        Vector2 _dragOff, _pressAt;
        const float DragStart = 8f, SnapRange = 40f;

        static readonly string[] Tabs = { "Next", "Ongoing", "Route" };

        List<Entry> ListFor(Snapshot s, int tab)
        {
            switch (tab)
            {
                case 1: return s.Ongoing;
                case 2: return s.Route.Where(e => e.Badge != "done").ToList();
                default: return s.DoNext;
            }
        }

        static float Pad => Mathf.Max(12f, Ledger.Margin + 5f);

        public void Draw(Snapshot s, Plugin p)
        {
            if (Holding && Event.current.type == EventType.Layout && !Input.GetMouseButton(0)) _pressed = _drag = _barHeld = false; // let go while the panel was hidden
            // stay on the screen, also after switching to a smaller resolution
            float sw = Screen.width / p.UiScale, sh = Screen.height / p.UiScale;
            float x = Mathf.Clamp(p.CfgX.Value, 0, Mathf.Max(0, sw - W)), y = Mathf.Clamp(p.PanelY, 0, Mathf.Max(0, sh - 60));
            // under the day tracker the panel never goes higher than the tracker's bottom edge, wherever it was dropped
            float limit = p.TopLimit(x);
            if (!p.CfgAnchor.Value && !_drag && p.OverTracker(x) && p.CfgY.Value < limit + SnapRange) p.CfgAnchor.Value = true; // dropped back in its place
            y = Mathf.Max(y, Mathf.Min(limit, Mathf.Max(0, sh - 60)));
            _room = Mathf.Max(260, sh - (p.CfgAnchor.Value ? y : limit) - 6);
            if (!p.Folded && LastRect.height > 60) y = Mathf.Max(limit, Mathf.Min(y, sh - LastRect.height - 2));

            if (p.Folded)
            {
                var r = new Rect(x, y, W, 40);
                Ledger.Window(r);
                Entry next = null;
                Ledger.Label(new Rect(x + Pad, y, W - Pad * 2, 40), "> " + (s.Active != null ? s.Active.Title + ": " + s.Active.Sub : "Achievement Guide")
                    + (next != null ? "  -  Next: " + next.Title : ""), 13, Ledger.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
                if (Ledger.Click(r) == 1) p.Folded = false;
                LastRect = r;
                return;
            }

            _tip = null;
            float top = y;
            y = DrawGuide(s, p, x, y);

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
            Ledger.Label(new Rect(ix + 2, cy, iw - 36, 30), "Achievement Route", 18, Ledger.Title, FontStyle.Bold, TextAnchor.MiddleLeft);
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
                Ledger.Label(new Rect(ix + 4, cy + 8, iw - 8, RowH - 12), Tab == 1
                    ? "Nothing running alongside right now."
                    : "Every achievement is done.", 12, Ledger.Text2, FontStyle.Normal, TextAnchor.UpperLeft, true);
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

        /// <summary>The Questie-style card: the goal you're on, the one thing to do now, where and when, and the other open goals.</summary>
        float DrawGuide(Snapshot s, Plugin p, float x, float y)
        {
            float pad = Pad, ix = x + pad, iw = W - pad * 2, tw = iw - 20;
            var e = s.Active;
            var g = e != null && e.Id.StartsWith("g_") ? s.ActiveGoal : null;
            var st = e != null && !string.IsNullOrEmpty(e.StepText) ? new GStep { Text = e.StepText, Detail = e.StepDetail } : null;
            string where = e?.Where;
            float titleH = e == null ? 0 : Ledger.Height(e.Title, tw, 15, FontStyle.Bold);
            float stepH = st == null ? 0 : Ledger.Height(st.Text, tw, 14, FontStyle.Bold);
            float detH = string.IsNullOrEmpty(st?.Detail) ? 0 : Mathf.Min(Ledger.Height(st.Detail, tw, 12), 120);
            float whereH = string.IsNullOrEmpty(where) ? 0 : Ledger.Height(where, tw, 12, FontStyle.Bold);
            // the how-to: the open lines first, a couple of finished ones for context
            var subs = e?.Subs ?? new List<Sub>();
            if (subs.All(o => o.Done)) subs = new List<Sub>(); // you have it all: nothing left to explain
            var shownSubs = subs.Where(o => !o.Done).Take(7).ToList();
            int doneCount = subs.Count(x => x.Done);
            var nowSub = shownSubs.FirstOrDefault();
            float subDetH = nowSub == null || string.IsNullOrEmpty(nowSub.Detail) ? 0 : Mathf.Min(Ledger.Height(nowSub.Detail, tw - 10, 11), 64);
            float SubsH() => subs.Count == 0 ? 0 : 20 + shownSubs.Count * 19 + (doneCount > 0 ? 17 : 0) + (subDetH > 0 ? subDetH + 6 : 0) + 6;
            var others = s.DoNext.Where(o => o != e).ToList();
            int rows = Math.Min(MaxRows, others.Count);
            float Card() => e == null ? 48 : 10 + 16 + 4 + titleH + 8 + (g != null ? 14 : 0) + stepH + 6 + (detH > 0 ? detH + 6 : 0) + (whereH > 0 ? whereH + 6 : 0) + SubsH() + 4 + 28 + 10;
            float waitH = s.Waiting.Count > 0 ? 22 : 0;
            float H() => pad + 30 + 6 + Card() + (rows > 0 ? 10 + 20 + rows * 24 : 0) + waitH + 24 + pad;
            // on a short screen, show fewer rows at a time instead of running off the bottom (the list scrolls)
            while (H() > _room && rows > 2) rows--;
            while (H() > _room && shownSubs.Count > 1) shownSubs.RemoveAt(shownSubs.Count - 1);
            if (H() > _room) subDetH = 0;
            if (H() > _room) detH = 0;
            while (H() > _room && rows > 1) rows--;
            float card = Card(), h = H();
            var win = new Rect(x, y, W, h);
            Ledger.Window(win);
            float cy = y + pad;

            var head = new Rect(ix, cy, iw - 30, 30);
            Ledger.Label(new Rect(ix + 2, cy, iw - 36, 30), "Achievement Guide", 18, Ledger.Title, FontStyle.Bold, TextAnchor.MiddleLeft);
            if (Ledger.Button(new Rect(ix + iw - 26, cy + 4, 26, 22), "-", Ledger.Dark, Ledger.Text, 14)) p.Folded = true;
            HandleDrag(head, p);
            cy += 36;

            if (e == null)
            {
                Ledger.Label(new Rect(ix + 4, cy + 4, iw - 8, 40), "Nothing you can do right now. New steps appear here as the story and the week move on.", 12, Ledger.Text2, FontStyle.Normal, TextAnchor.UpperLeft, true);
                return y + h;
            }

            var cr = new Rect(ix, cy, iw, card);
            Ledger.Inset(cr, true);
            float ty = cy + 10;
            Ledger.Label(new Rect(ix + 10, ty, tw, 16), e.From, 11, Ledger.Text2, FontStyle.Normal, TextAnchor.MiddleLeft);
            ty += 20;
            Ledger.Label(new Rect(ix + 10, ty, tw, titleH), e.Title, 15, Ledger.Yellow, FontStyle.Bold, TextAnchor.UpperLeft, true);
            ty += titleH + 8;
            // step progress: one pip per step
            if (g != null)
            {
                int n = Math.Max(1, g.Steps.Length);
                float pipW = (tw - (n - 1) * 3) / n;
                for (int i = 0; i < n; i++)
                {
                    var pr = new Rect(ix + 10 + i * (pipW + 3), ty, pipW, 6);
                    Ledger.Fill(pr, Ledger.Outline);
                    Ledger.Fill(new Rect(pr.x + 1, pr.y + 1, pr.width - 2, 4), i == s.ActiveStep ? Ledger.Title : i < e.Steps.Count && e.Steps[i].Done ? Ledger.Good : Ledger.Hex("4A4A52"));
                }
                ty += 14;
            }
            if (st != null)
            {
                Ledger.Label(new Rect(ix + 10, ty, tw, stepH), st.Text, 14, Ledger.Text, FontStyle.Bold, TextAnchor.UpperLeft, true);
                ty += stepH + 6;
                if (detH > 0) { Ledger.Label(new Rect(ix + 10, ty, tw, detH), st.Detail, 12, Ledger.Text2, FontStyle.Normal, TextAnchor.UpperLeft, true); ty += detH + 6; }
                if (whereH > 0) { Ledger.Label(new Rect(ix + 10, ty, tw, whereH), where, 12, e.Urgent ? Ledger.Yellow : Ledger.Hex("E0A060"), FontStyle.Bold, TextAnchor.UpperLeft, true); ty += whereH + 6; }
            }
            float clickBottom = ty;
            if (subs.Count > 0)
            {
                Ledger.Label(new Rect(ix + 10, ty, tw, 18), "How to do it", 12, Ledger.Title, FontStyle.Bold, TextAnchor.MiddleLeft);
                ty += 20;
                if (doneCount > 0)
                {
                    Ledger.Label(new Rect(ix + 12, ty, tw, 16), "+ " + doneCount + " already done", 11, Ledger.Good, FontStyle.Normal, TextAnchor.MiddleLeft);
                    ty += 17;
                }
                foreach (var sb in shownSubs)
                {
                    bool now = sb == nowSub;
                    float indent = 12 + Math.Min(sb.Depth, 2) * 12;
                    var rr = new Rect(ix + 4, ty, iw - 8, 19);
                    bool hov = rr.Contains(Event.current.mousePosition);
                    if (now) Ledger.Fill(rr, new Color(1, 0.85f, 0.3f, 0.10f));
                    else if (hov) Ledger.Fill(rr, new Color(1, 1, 1, 0.05f));
                    string mark = sb.TechId != null ? "R" : sb.Target != null ? ">" : "-";
                    Ledger.Label(new Rect(ix + indent - 4, ty, 12, 19), mark, 11, now ? Ledger.Yellow : Ledger.Text2, FontStyle.Bold, TextAnchor.MiddleLeft);
                    Ledger.Marquee(new Rect(ix + indent + 8, ty, iw - indent - 16, 19), sb.Text, 12, now ? Ledger.Yellow : Ledger.Text, now ? FontStyle.Bold : FontStyle.Normal, hov, "sub:" + sb.Text, TextAnchor.MiddleLeft);
                    if (Ledger.Click(rr) > 0)
                    {
                        if (sb.TechId != null) p.GoToResearch(new Entry { TechId = sb.TechId });
                        else p.SetGuide(Plugin.ActiveGuideId);
                    }
                    if (hov) _tip = sb.TechId != null ? "Click to open this research in the tech tree" : sb.Detail;
                    ty += 19;
                }
                if (subDetH > 0)
                {
                    Ledger.Label(new Rect(ix + 16, ty + 2, tw - 10, subDetH), nowSub.Detail, 11, Ledger.Text2, FontStyle.Normal, TextAnchor.UpperLeft, true);
                    ty += subDetH + 6;
                }
                ty += 6;
            }
            ty += 4;
            // controls: trail, back, done, next goal
            bool trailing = p.GuideId == Plugin.ActiveGuideId && p.TrailOn;
            bool research = !string.IsNullOrEmpty(e.TechId);
            float bx = ix + 10;
            if (!e.NoWalk && Ledger.FeetToggle(new Rect(bx, ty + 1, 26, 26), trailing, ref _tip))
            { if (trailing) p.TrailOn = false; else p.SetGuide(Plugin.ActiveGuideId); }
            bx += 32;
            if (research)
            {
                var rb = new Rect(bx, ty, 26, 28);
                if (Ledger.Button(rb, "R", Ledger.Dark, Ledger.Yellow, 13)) p.GoToResearch(e);
                if (rb.Contains(Event.current.mousePosition)) _tip = "Open the research you need in the tech tree";
            }
            bx = ix + 44 + (research ? 26 : 0);
            bool canBack = g != null && s.ActiveStep > 0 && Store.Data.DoneAdvice.Contains(Walkthrough.ManualKey(g, s.ActiveStep - 1));
            if (Ledger.Button(new Rect(bx, ty, research ? 30 : 40, 28), "<", Ledger.Dark, Ledger.Text, 13, canBack))
            { Store.Data.DoneAdvice.Remove(Walkthrough.ManualKey(g, s.ActiveStep - 1)); Store.MarkDirty(); p.RefreshSoon(); }
            bx += research ? 34 : 44;
            if (Ledger.Button(new Rect(bx, ty, research ? 80 : 96, 28), "Step done", Ledger.Green, Ledger.Text, 12, st != null && g != null))
            { Store.Data.DoneAdvice.Add(Walkthrough.ManualKey(g, s.ActiveStep)); Store.MarkDirty(); p.RefreshSoon(); }
            bx += research ? 84 : 100;
            var goalsNow = s.DoNext.Where(o => o.Id.StartsWith("g_")).ToList();
            if (Ledger.Button(new Rect(bx, ty, ix + iw - 10 - bx, 28), "Next goal >", Ledger.Dark, Ledger.Text, 12, goalsNow.Count > 1 || (g == null && goalsNow.Count > 0)))
            {
                int i = goalsNow.IndexOf(e);
                var nx = goalsNow[(i + 1) % goalsNow.Count];
                Store.Data.ActiveGoal = nx.Id.Substring(2); Store.MarkDirty(); p.SetGuide(Plugin.ActiveGuideId); p.RefreshSoon();
            }
            if (Ledger.Click(new Rect(ix, cy, iw, clickBottom - cy)) > 0) p.OpenJournalAt(e);
            cy += card;

            if (others.Count > 0)
            {
                cy += 10;
                Ledger.Label(new Rect(ix + 2, cy, iw, 20), "You can also do now" + (others.Count > rows ? " (" + others.Count + ")" : ""), 13, Ledger.Title, FontStyle.Bold, TextAnchor.MiddleLeft);
                cy += 20;
                float listW = ScrollRows(new Rect(ix, cy, iw, rows * 24 - 2), others.Count, rows);
                foreach (var o in others.Skip(_first).Take(rows))
                {
                    var rr = new Rect(ix, cy, listW, 22);
                    bool hov = rr.Contains(Event.current.mousePosition);
                    if (hov) Ledger.Fill(rr, new Color(1, 1, 1, 0.05f));
                    float bw = Ledger.TextW(o.Badge, 11, FontStyle.Bold) + 14;
                    Ledger.Chip(ix + listW - bw - 2, cy + 11 - Ledger.ChipH(11) / 2, o.Badge, o.Urgent ? Ledger.Red : Ledger.Hex("3A3B44"), 11);
                    Ledger.Marquee(new Rect(ix + 4, cy, listW - bw - 12, 22), o.Title + ": " + o.Sub, 13, o.Urgent ? Ledger.Yellow : Ledger.Text, FontStyle.Normal, hov, "o:" + o.Id, TextAnchor.MiddleLeft);
                    if (Ledger.Click(rr) > 0)
                    {
                        if (o.Id.StartsWith("g_")) { Store.Data.ActiveGoal = o.Id.Substring(2); Store.MarkDirty(); p.SetGuide(Plugin.ActiveGuideId); p.RefreshSoon(); }
                        else p.OpenJournalAt(o);
                    }
                    cy += 24;
                }
            }
            if (s.Waiting.Count > 0)
            {
                var wr = new Rect(ix, cy + 2, iw, 20);
                bool hov = wr.Contains(Event.current.mousePosition);
                Ledger.Label(new Rect(ix + 4, cy + 2, iw - 8, 20), s.Waiting.Count + " more waiting on a day or the story (journal)", 11, hov ? Ledger.Text : Ledger.Text2, FontStyle.Normal, TextAnchor.MiddleLeft);
                if (Ledger.Click(wr) > 0) p.OpenJournalAt(s.Waiting[0]);
                cy += waitH;
            }
            Ledger.Label(new Rect(ix + 2, y + h - pad - 20, iw - 4, 18), p.CfgJournalKey.Value + " journal  -  " + p.CfgGuideKey.Value + " trail  -  " + p.CfgFoldKey.Value + " hide", 11, Ledger.Text2, FontStyle.Normal, TextAnchor.MiddleLeft);
            return y + h;
        }

        /// <summary>Wheel and scrollbar for a list that shows whole rows. Sets the first row on show and returns the width left for the rows.</summary>
        float ScrollRows(Rect area, int total, int shown)
        {
            int last = Math.Max(0, total - shown);
            _first = Mathf.Clamp(_first, 0, last);
            if (last == 0) { _barHeld = false; return area.width; }
            var ev = Event.current;
            if (ev.type == EventType.ScrollWheel && area.Contains(ev.mousePosition))
            {
                if (_wheel * ev.delta.y < 0) _wheel = 0; // turned the other way
                _wheel += ev.delta.y / 3f;              // one notch is 3
                int by = Mathf.Abs(ev.delta.y) >= 3f ? Math.Sign(ev.delta.y) : (int)_wheel;
                if (by != 0) { _first = Mathf.Clamp(_first + by, 0, last); _wheel = 0; }
                ev.Use();
            }
            const float barW = 8;
            var track = new Rect(area.xMax - barW, area.y, barW, area.height);
            float thumbH = Mathf.Max(18, track.height * shown / total);
            if (ev.type == EventType.MouseDown && ev.button == 0 && track.Contains(ev.mousePosition)) { _barHeld = true; ev.Use(); }
            if (_barHeld) _first = Mathf.Clamp(Mathf.RoundToInt((ev.mousePosition.y - track.y - thumbH / 2f) / (track.height - thumbH) * last), 0, last);
            var thumb = new Rect(track.x, track.y + (track.height - thumbH) * _first / last, barW, thumbH);
            Ledger.Fill(track, Ledger.Outline);
            Ledger.Fill(new Rect(thumb.x + 1, thumb.y + 1, barW - 2, thumbH - 2), _barHeld || track.Contains(ev.mousePosition) ? Ledger.Yellow : Ledger.Title);
            return area.width - barW - 4;
        }

        public static bool CanTrack(Entry e) => e != null && !e.NoWalk && (!string.IsNullOrEmpty(e.TargetCustomTag) || !string.IsNullOrEmpty(e.TargetObjId) || e.Targets.Count > 0);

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
                // a plain click changes nothing: the panel only moves once the mouse has really dragged it
                _pressed = true;
                _pressAt = ev.mousePosition;
                _dragOff = ev.mousePosition - LastRect.position; // where it really is, which can differ from the saved spot
                ev.Use();
            }
            else if (_pressed && !_drag && ev.type == EventType.MouseDrag)
            {
                if ((ev.mousePosition - _pressAt).magnitude >= DragStart)
                {
                    _drag = true;
                    p.CfgX.Value = LastRect.x;
                    p.CfgY.Value = LastRect.y;
                    p.CfgAnchor.Value = false; // moved by hand: stop following the tracker
                }
                ev.Use();
            }
            else if (_drag && ev.type == EventType.MouseDrag)
            {
                var np = ev.mousePosition - _dragOff;
                p.CfgX.Value = Mathf.Clamp(np.x, 0, Mathf.Max(0, Screen.width / p.UiScale - W));
                p.CfgY.Value = Mathf.Clamp(np.y, 0, Mathf.Max(0, Screen.height / p.UiScale - 60));
                ev.Use();
            }
            else if (_pressed && ev.rawType == EventType.MouseUp)
            {
                _pressed = false;
                if (!_drag) return;
                _drag = false;
                p.Config.Save();
            }
        }
    }
}
