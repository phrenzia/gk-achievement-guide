using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>Board E: the full "Keeper's Journal", opened with a hotkey (J by default). Dark game window, parchment page.</summary>
    public class Journal
    {
        public const float VW = 1280, VH = 880;
        public bool Open;
        public int Tab;
        public string SelId;
        Vector2 _listScroll, _detailScroll;
        string _noteFor, _noteText = "";

        static readonly string[] Tabs = { "Guide", "Route", "Ongoing", "Achievements" };
        Entry _calSel; // a This Week item that was clicked (not in any list)

        List<Entry> ListFor(Snapshot s, int t)
        {
            switch (t)
            {
                case 1: return s.Route;
                case 2: return s.Ongoing;
                case 3: return s.AllAch;
                default: return s.DoNext;
            }
        }

        public void Show(Snapshot s, Entry e)
        {
            Open = true;
            if (e == null) return;
            for (int t = 0; t < Tabs.Length; t++)
                if (ListFor(s, t).Any(x => x.Id == e.Id)) { Tab = t; break; }
            SelId = e.Id;
        }

        /// <summary>Draws in a 1280x880 virtual canvas; the caller sets GUI.matrix.</summary>
        public void Draw(Snapshot s, Plugin p)
        {
            // dim the game behind the window
            Ledger.Fill(new Rect(-2000, -2000, 6000, 6000), new Color(0, 0, 0, 0.6f));
            var book = new Rect(80, 48, 1120, 784);
            Ledger.Window(book);
            // the game's little ornament on the top edge
            var deco = GameArt.SpriteSize("main_window_decore") * GameArt.Unit;
            if (deco.x > 0) GameArt.Whole(new Rect(book.center.x - deco.x / 2f, book.y - deco.y * 0.45f, deco.x, deco.y), "main_window_decore");

            float pad = Mathf.Max(14f, Ledger.Margin + 6f);
            float hx = book.x + pad, hy = book.y + pad;
            float bw = book.width - pad * 2;

            // header bar: title, tabs, day, close
            var bar = new Rect(hx, hy, bw, 42);
            Ledger.Strip(bar);
            const string jt = "Keeper's Journal";
            float jw = Ledger.TextW(jt, 24, FontStyle.Bold) + 8;
            Ledger.Label(new Rect(hx + 14, hy, jw, 42), jt, 24, Ledger.Title, FontStyle.Bold, TextAnchor.MiddleLeft);
            // the tabs share what is left between the title and the day; long counts shrink the gaps, then the text
            string day = "Day " + s.Day + "  -  " + Week.SinWords[Week.SinOfDay(s.Day)];
            float dayW = Ledger.TextW(day, 13, FontStyle.Bold) + 6, closeX = bar.xMax - 108;
            float tx = hx + 14 + jw + 10, room = closeX - 12 - tx;
            int ts = 14; float tp = 26;
            float TabsW() => Tabs.Select((t, i) => Ledger.TextW(t + " " + ListFor(s, i).Count, ts, FontStyle.Bold) + tp + 4).Sum();
            if (TabsW() + dayW + 10 > room) tp = 14;
            if (TabsW() + dayW + 10 > room) { day = "Day " + s.Day; dayW = Ledger.TextW(day, 13, FontStyle.Bold) + 6; }
            while (TabsW() + dayW + 10 > room && ts > 9) ts--;
            for (int i = 0; i < Tabs.Length; i++)
            {
                var label = Tabs[i] + " " + ListFor(s, i).Count;
                float w = Ledger.TextW(label, ts, FontStyle.Bold) + tp;
                if (Ledger.Tab(new Rect(tx, hy + 5, w, 32), label, Tab == i, ts))
                { Tab = i; SelId = null; _calSel = null; _listScroll = Vector2.zero; }
                tx += w + 4;
            }
            Ledger.Label(new Rect(closeX - 12 - dayW, hy, dayW, 42), day, 13, Ledger.Hex("F1E2C2"), FontStyle.Bold, TextAnchor.MiddleRight);
            if (Ledger.Button(new Rect(bar.xMax - 108, hy + 6, 100, 30), "Close (" + p.CfgJournalKey.Value + ")", Ledger.Red, Ledger.Text, 13)) Open = false;

            var list = ListFor(s, Tab);
            var sel = _calSel ?? list.FirstOrDefault(e => e.Id == SelId) ?? (Tab == 0 ? s.Active : null) ?? list.FirstOrDefault();
            if (_calSel == null) SelId = sel?.Id;

            float py = hy + 52, ph = book.yMax - pad - py;
            DrawLeft(s, p, list, sel, new Rect(hx, py, 400, ph));
            DrawRight(s, p, sel, new Rect(hx + 410, py, bw - 410, ph));
            Click(new Rect(-2000, -2000, 6000, 6000)); // swallow leftover clicks so they don't reach the game
        }

        void DrawLeft(Snapshot s, Plugin p, List<Entry> list, Entry sel, Rect r)
        {
            float calH = 134;
            var listRect = new Rect(r.x, r.y, r.width, r.height - calH - 10);
            float rowH = 58, inner = Math.Max(listRect.height, list.Count * (rowH + 4));
            _listScroll = Ledger.BeginScroll(listRect, _listScroll, new Rect(0, 0, listRect.width - 14, inner));
            if (list.Count == 0)
                Ledger.Label(new Rect(6, 6, listRect.width - 24, 60), EmptyText(), 13, Ledger.Text2, FontStyle.Normal, TextAnchor.UpperLeft, true);
            float y = 0, w = listRect.width - 14;
            foreach (var e in list)
            {
                var row = new Rect(0, y, w, rowH);
                bool on = sel != null && e.Id == sel.Id;
                bool hover = row.Contains(Event.current.mousePosition);
                Ledger.Inset(row, on);
                if (hover && !on) Ledger.Fill(new Rect(row.x + 2, row.y + 2, row.width - 4, row.height - 4), new Color(1, 1, 1, 0.05f));
                var kc = Ledger.KindColor(e.Kind, e.Tag);
                var dot = new Rect(12, y + rowH / 2 - 6, 12, 12);
                Ledger.Fill(dot, Ledger.Outline);
                Ledger.Fill(new Rect(dot.x + 1, dot.y + 1, 10, 10), kc);
                Ledger.Fill(new Rect(dot.x + 1, dot.y + 1, 10, 1), Color.Lerp(kc, Color.white, 0.35f));
                float bw = 0, gw = 0;
                bool goClicked = false;
                if (!string.IsNullOrEmpty(e.TechId))
                {
                    gw = 62;
                    var gr = new Rect(w - gw - 8, y + rowH / 2 - 15, gw, 30);
                    if (Ledger.GoButton(gr, "Go", 12)) goClicked = true;
                    gw += 6;
                }
                if (!string.IsNullOrEmpty(e.Badge))
                {
                    bw = Ledger.TextW(e.Badge, 11, FontStyle.Bold) + 14;
                    Ledger.Chip(w - gw - bw - 10, y + rowH / 2 - Ledger.ChipH(11) / 2, e.Badge, e.Urgent ? Ledger.Red : Ledger.Hex("3A3B44"), 11);
                }
                string title = (Store.IsPinned(e.Id) ? "* " : "") + e.Title;
                Ledger.Marquee(new Rect(34, y + 9, w - 50 - bw - gw, 20), title, 14, on ? Ledger.Yellow : Ledger.Text, FontStyle.Bold, hover, "jt:" + e.Id);
                Ledger.Marquee(new Rect(34, y + 32, w - 50 - bw - gw, 18), e.Sub, 12, Ledger.Text2, FontStyle.Normal, hover, "js:" + e.Id);
                if (goClicked) p.GoToResearch(e);
                else if (Ledger.Click(row) > 0) { SelId = e.Id; _calSel = null; _detailScroll = Vector2.zero; }
                y += rowH + 4;
            }
            GUI.EndScrollView();

            // this week: today + next 5 days, with heard events
            float cy = r.yMax - calH;
            Ledger.Sep(r.x, cy - 4, r.width);
            Ledger.Label(new Rect(r.x + 2, cy + 2, 200, 26), "This Week", 17, Ledger.Title, FontStyle.Bold, TextAnchor.MiddleLeft);
            float cw = (r.width - 5 * 4) / 6f;
            for (int i = 0; i < 6; i++)
            {
                int day = s.Day + i;
                var cell = new Rect(r.x + i * (cw + 4), cy + 32, cw, calH - 34);
                Ledger.Inset(cell, i == 0);
                Ledger.Label(new Rect(cell.x, cell.y + 5, cell.width, 16), i == 0 ? "Today" : Week.SinWords[Week.SinOfDay(day)], 11, i == 0 ? Ledger.Yellow : Ledger.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
                float ey = cell.y + 25;
                var items = new List<(string label, Color color, Entry entry)>();
                // guide steps that can only be done on this day come first
                foreach (var g in s.DoNext.Where(g => g.DueDay == day)) items.Add(("* " + g.Title, Ledger.Title, g));
                foreach (var h in s.Heard.Where(h => h.DueDay == day)) items.Add((h.Title, Ledger.KindColor(EntryKind.Heard), h));
                foreach (var q in s.Quests.Where(q => q.Kind == EntryKind.NpcTask))
                    if (q.Steps.Any(x => !x.Done && x.DueDay == day)) items.Add((q.Title, Ledger.KindColor(EntryKind.NpcTask), q));
                foreach (var v in s.Visitors.Where(v => v.Sin == Week.SinOfDay(day)))
                    if (!items.Any(x => x.label == v.Name)) items.Add((v.Name, Ledger.KindColor(EntryKind.Quest), VisitorEntry(s, v, day)));
                foreach (var it in items.Take(3))
                {
                    var er = new Rect(cell.x + 4, ey, cell.width - 8, 19);
                    bool on = _calSel != null && it.entry != null && _calSel.Id == it.entry.Id;
                    Ledger.Fill(er, on ? Ledger.Yellow : Ledger.Outline);
                    Ledger.Fill(new Rect(er.x + 1, er.y + 1, er.width - 2, er.height - 2), it.color == Ledger.Title ? Ledger.Hex("6B4A1E") : it.color);
                    Ledger.Label(new Rect(er.x + 4, er.y, er.width - 6, er.height), it.label, 10, Ledger.Text, FontStyle.Normal, TextAnchor.MiddleLeft);
                    if (it.entry != null && Ledger.Click(er) > 0) { _calSel = it.entry; _detailScroll = Vector2.zero; }
                    ey += 22;
                }
                if (items.Count > 3) Ledger.Label(new Rect(cell.x, cell.yMax - 16, cell.width - 4, 14), "+" + (items.Count - 3) + " more", 9, Ledger.Text2, FontStyle.Normal, TextAnchor.MiddleRight);
            }
        }

        /// <summary>A weekly visitor in the calendar: where they'll be, and which guide goals need them that day.</summary>
        static Entry VisitorEntry(Snapshot s, VisitorInfo v, int day)
        {
            var visit = Schedule.For(v.NpcId);
            var e = new Entry
            {
                Id = "visit_" + v.NpcId + "_" + day,
                Kind = EntryKind.Quest,
                Tag = "Talk",
                Title = v.Name + " visits",
                From = "This Week",
                Where = (visit != null && !string.IsNullOrEmpty(visit.Note) ? v.Name + " is " + visit.Note : "Weekly visitor") + " on " + Week.NameOfDay(day) + " (" + Week.RelDays(day, s.Day) + ")",
                TargetObjId = v.NpcId,
                Why = v.Name + " only comes on " + Week.NameOfSin(v.Sin) + ", so anything you need from them has to happen that day.",
            };
            foreach (var g in s.DoNext.Where(g => g.TargetObjId == v.NpcId || g.Steps.Any(x => !x.Done && x.NpcId == v.NpcId)))
                e.Steps.Add(new Step(g.Title + ": " + (g.Steps.FirstOrDefault(x => !x.Done && x.NpcId == v.NpcId)?.Text ?? g.Sub), false));
            foreach (var q in s.Quests.Where(q => q.Id == "npc_" + v.NpcId))
                foreach (var t in q.Steps.Where(x => !x.Done)) e.Steps.Add(new Step("Their task: " + t.Text, false));
            if (e.Steps.Count == 0) e.Steps.Add(new Step("Nothing on your guide needs " + v.Name + " this week.", false));
            return e;
        }

        string EmptyText()
        {
            switch (Tab)
            {
                case 1: return "The route is loading.";
                case 2: return "Nothing running alongside right now.";
                case 3: return "No achievements found.";
                default: return "Nothing is open right now. New goals appear here as the story unlocks them.";
            }
        }

        void DrawRight(Snapshot s, Plugin p, Entry e, Rect r)
        {
            Ledger.Paper(r);
            if (e == null) return;
            float x = r.x + 28, w = r.width - 56, y = r.y + 24;

            // kind chip + from
            float cw = Ledger.Chip(x, y, KindLabel(e), Ledger.KindColor(e.Kind, e.Tag), 12);
            Ledger.Label(new Rect(x + cw + 10, y, w - cw - 10, Ledger.ChipH(12)), e.From, 13, Ledger.PInk2, FontStyle.Normal, TextAnchor.MiddleLeft);
            y += Ledger.ChipH(12) + 12;

            // buttons (right side of header)
            float bx = r.xMax - 28 - 176;
            float by = y;
            bool guided = p.GuideId == e.Id;
            if (!string.IsNullOrEmpty(e.TechId))
            {
                if (Ledger.GoButton(new Rect(bx, by, 176, 34), "Show in research", 13))
                    p.GoToResearch(e);
                by += 40;
            }
            bool isGoal = e.Id != null && e.Id.StartsWith("g_") && e.Badge != "done" && e.Badge != "locked";
            if (isGoal)
            {
                bool cur = s.Active != null && s.Active.Id == e.Id;
                if (Ledger.GoButton(new Rect(bx, by, 176, 34), cur ? "Guiding you now" : "Guide me through this", 13) && !cur)
                { Store.Data.ActiveGoal = e.Id.Substring(2); Store.MarkDirty(); p.SetGuide(Plugin.ActiveGuideId); p.RefreshSoon(); }
                by += 40;
            }
            else if (!e.NoWalk && (!string.IsNullOrEmpty(e.TargetCustomTag) || !string.IsNullOrEmpty(e.TargetObjId) || e.Targets.Count > 0))
            {
                if (Ledger.Button(new Rect(bx, by, 176, 34), guided ? "Stop trail" : "Guide me (trail)", guided ? Ledger.Gold : Ledger.Green, Ledger.Text, 13))
                    p.SetGuide(guided ? null : e.Id);
                by += 40;
            }
            if (e.Kind == EntryKind.Quest || e.Kind == EntryKind.NpcTask || e.Kind == EntryKind.Heard)
            {
                if (Ledger.Button(new Rect(bx, by, 176, 34), Store.IsPinned(e.Id) ? "Unpin" : "Pin to overlay", Ledger.Dark, Ledger.Text, 13))
                    { Store.TogglePin(e.Id); p.RefreshSoon(); }
                by += 40;
            }
            if (e.Kind == EntryKind.Heard)
            {
                if (Ledger.Button(new Rect(bx, by, 176, 30), "Dismiss", Ledger.Dark, Ledger.Text, 12))
                {
                    var h = Store.Data.Heard.FirstOrDefault(x2 => x2.Id == e.Id);
                    if (h != null) { h.Dismissed = true; Store.MarkDirty(); p.RefreshSoon(); }
                }
                by += 36;
            }
            if (e.Kind == EntryKind.Advice)
            {
                if (Ledger.Button(new Rect(bx, by, 176, 30), "Skip for today", Ledger.Dark, Ledger.Text, 12))
                { Advisor.Skip(e); p.RefreshSoon(); }
                by += 36;
            }

            float titleW = w - 192;
            // plain bold for the entry name: the gothic face is hard to read at length
            float th = Ledger.Height(e.Title, titleW, 22, FontStyle.BoldAndItalic);
            Ledger.Label(new Rect(x, y, titleW, th), e.Title, 22, Ledger.PInk, FontStyle.BoldAndItalic, TextAnchor.UpperLeft, true);
            y += th + 8;
            if (!string.IsNullOrEmpty(e.Where))
            {
                Ledger.Label(new Rect(x, y, titleW, 20), e.Where, 13, Ledger.PInk2);
                y += 24;
            }
            y = Math.Max(y, by) + 10;
            Ledger.Sep(x, y, w, true);
            y += 12;

            // two columns
            float rightW = 260, leftW = w - rightW - 28;
            float colTop = y;
            var leftRect = new Rect(x, colTop, leftW, r.yMax - 24 - colTop);
            float ly = 0;
            float contentH = MeasureLeft(e, leftW - 16);
            _detailScroll = Ledger.BeginScroll(leftRect, _detailScroll, new Rect(0, 0, leftW - 16, Math.Max(contentH, leftRect.height)));
            float lw = leftW - 16;
            int done = e.Steps.Count(z => z.Done);
            ly = Heading(0, ly, lw, "Checklist  -  " + done + " of " + e.Steps.Count);
            if (e.Steps.Count == 0) { Ledger.Label(new Rect(0, ly, lw, 20), "No steps listed by the game for this one.", 13, Ledger.PInk2); ly += 24; }
            foreach (var st in e.Steps)
            {
                var box = new Rect(0, ly + 1, 16, 16);
                Ledger.Fill(box, Ledger.PInk2);
                Ledger.Fill(new Rect(box.x + 2, box.y + 2, 12, 12), st.Done ? Ledger.Green : Ledger.Hex("EADBB8"));
                if (st.Done) Ledger.Fill(new Rect(box.x + 5, box.y + 5, 6, 6), Ledger.Hex("CFE6A8"));
                float sh = Ledger.Height(st.Text, lw - 28, 14);
                Ledger.Label(new Rect(28, ly, lw - 28, sh), st.Text, 14, st.Done ? Ledger.PInk2 : Ledger.PInk, FontStyle.Normal, TextAnchor.UpperLeft, true);
                if (st.Done) Ledger.Fill(new Rect(28, ly + Ledger.Height("A", 999, 14) / 2f, Math.Min(lw - 28, Ledger.TextW(st.Text, 14)), 1), Ledger.PInk2);
                ly += Math.Max(22, sh + 4);
                if (!string.IsNullOrEmpty(st.Detail))
                {
                    float dh = Ledger.Height(st.Detail, lw - 28, 12, FontStyle.Bold);
                    Ledger.Label(new Rect(28, ly, lw - 28, dh), st.Detail, 12, st.DueDay == s.Day ? Ledger.Red : Ledger.Rust, FontStyle.Bold, TextAnchor.UpperLeft, true);
                    ly += dh + 4;
                }
                ly += 8;
            }
            if (!string.IsNullOrEmpty(e.Waiting))
            {
                ly = Heading(0, ly + 8, lw, "Not yet");
                float wh = Ledger.Height(e.Waiting, lw, 13);
                Ledger.Label(new Rect(0, ly, lw, wh), e.Waiting, 13, Ledger.Rust, FontStyle.Bold, TextAnchor.UpperLeft, true);
                ly += wh + 4;
            }
            if (e.Subs.Count > 0)
            {
                ly = Heading(0, ly + 8, lw, "How to do the current step");
                foreach (var sb in e.Subs)
                {
                    float ind = 4 + Math.Min(sb.Depth, 2) * 16;
                    string line = (sb.Done ? "[x] " : sb.TechId != null ? "[R] " : "[ ] ") + sb.Text;
                    float sh = Ledger.Height(line, lw - ind, 13);
                    var row = new Rect(ind, ly, lw - ind, sh);
                    bool hov = sb.TechId != null && row.Contains(Event.current.mousePosition);
                    Ledger.Label(row, line, 13, sb.Done ? Ledger.PInk2 : hov ? Ledger.Rust : Ledger.PInk, sb.Done ? FontStyle.Normal : FontStyle.Bold, TextAnchor.UpperLeft, true);
                    if (sb.TechId != null && Ledger.Click(row) > 0) p.GoToResearch(new Entry { TechId = sb.TechId });
                    ly += sh + 2;
                    if (!sb.Done && !string.IsNullOrEmpty(sb.Detail))
                    {
                        float dh = Ledger.Height(sb.Detail, lw - ind - 24, 12);
                        Ledger.Label(new Rect(ind + 24, ly, lw - ind - 24, dh), sb.Detail, 12, Ledger.PInk2, FontStyle.Normal, TextAnchor.UpperLeft, true);
                        ly += dh + 2;
                    }
                    ly += 4;
                }
            }
            if (!string.IsNullOrEmpty(e.Why))
            {
                ly = Heading(0, ly + 8, lw, e.Kind == EntryKind.Heard ? "What they said" : "Why it matters");
                float wh = Ledger.Height(e.Why, lw, 13);
                Ledger.Label(new Rect(0, ly, lw, wh), e.Why, 13, Ledger.PInk, FontStyle.Normal, TextAnchor.UpperLeft, true);
                ly += wh;
            }
            GUI.EndScrollView();

            // right column
            float rx = x + leftW + 28, ry = colTop;
            ry = Heading(rx, ry, rightW, "You need");
            var needs = e.Needs.Count > 0 ? e.Needs : null;
            float boxH = (needs?.Count ?? 1) * 30 + 10;
            var nb = new Rect(rx, ry, rightW, boxH);
            Ledger.Fill(nb, new Color(0.35f, 0.24f, 0.12f, 0.12f));
            Ledger.Frame(nb, Ledger.PRule);
            float ny = ry + 5;
            if (needs == null)
            {
                Ledger.Label(new Rect(rx + 10, ny, rightW - 20, 30), "Nothing to gather", 13, Ledger.PInk2, FontStyle.Normal, TextAnchor.MiddleLeft);
            }
            else foreach (var n in needs)
                {
                    Ledger.Marquee(new Rect(rx + 10, ny, rightW - 104, 30), n.Item, 13, Ledger.PInk, FontStyle.Normal, new Rect(rx, ny, rightW, 30).Contains(Event.current.mousePosition), "need:" + e.Id + n.Item, TextAnchor.MiddleLeft);
                    Ledger.Label(new Rect(rx + rightW - 96, ny, 86, 30), n.Have + " / " + n.Want, 13, n.Ok ? Ledger.Green : Ledger.Red, FontStyle.Bold, TextAnchor.MiddleRight);
                    ny += 30;
                }
            ry += boxH + 14;

            if (!string.IsNullOrEmpty(e.Reward))
            {
                ry = Heading(rx, ry, rightW, "Reward");
                float rh = Ledger.Height(e.Reward, rightW, 13);
                Ledger.Label(new Rect(rx, ry, rightW, rh), e.Reward, 13, Ledger.PInk, FontStyle.Normal, TextAnchor.UpperLeft, true);
                ry += rh + 14;
            }

            ry = Heading(rx, ry, rightW, "My notes");
            string noteId = BaseId(e.Id);
            if (_noteFor != noteId) { _noteFor = noteId; _noteText = Store.Note(noteId); }
            var area = new Rect(rx, ry, rightW, Math.Max(60, r.yMax - 24 - ry));
            Ledger.Fill(area, Ledger.PRule);
            var style = new GUIStyle(GUI.skin.textArea) { fontSize = 13, wordWrap = true, padding = new RectOffset(6, 6, 5, 5) };
            style.normal.background = Ledger.Solid(Ledger.Hex("EFE2C2"));
            style.hover.background = style.normal.background;
            style.focused.background = Ledger.Solid(Ledger.Hex("F7EED8"));
            style.normal.textColor = style.hover.textColor = style.focused.textColor = Ledger.PInk;
            GUI.SetNextControlName("gkqh_note");
            var nt = GUI.TextArea(new Rect(area.x + 1, area.y + 1, area.width - 2, area.height - 2), _noteText ?? "", 1000, style);
            if (nt != _noteText) { _noteText = nt; Store.SetNote(noteId, nt); }
            p.TypingInNotes = GUI.GetNameOfFocusedControl() == "gkqh_note";
        }

        static string BaseId(string id) => id != null && id.StartsWith("next_") ? id.Substring(5) : id;

        float MeasureLeft(Entry e, float w)
        {
            float h = 34;
            foreach (var st in e.Steps) h += Math.Max(22, Ledger.Height(st.Text, w - 28, 14) + 4) + 8 + (string.IsNullOrEmpty(st.Detail) ? 0 : Ledger.Height(st.Detail, w - 28, 12, FontStyle.Bold) + 4);
            if (e.Steps.Count == 0) h += 24;
            if (!string.IsNullOrEmpty(e.Waiting)) h += 42 + Ledger.Height(e.Waiting, w, 13);
            if (e.Subs.Count > 0)
            {
                h += 42;
                foreach (var sb in e.Subs)
                {
                    float ind = 4 + Math.Min(sb.Depth, 2) * 16;
                    h += Ledger.Height("[ ] " + sb.Text, w - ind, 13) + 6;
                    if (!sb.Done && !string.IsNullOrEmpty(sb.Detail)) h += Ledger.Height(sb.Detail, w - ind - 24, 12) + 2;
                }
            }
            if (!string.IsNullOrEmpty(e.Why)) h += 42 + Ledger.Height(e.Why, w, 13);
            return h + 10;
        }

        static float Heading(float x, float y, float w, string t)
        {
            Ledger.Label(new Rect(x, y, w, 20), t, 13, Ledger.Rust, FontStyle.Bold);
            Ledger.Sep(x, y + 22, Math.Min(w, Ledger.TextW(t, 13, FontStyle.Bold) + 30), true);
            return y + 32;
        }

        static string KindLabel(Entry e)
        {
            switch (e.Kind)
            {
                case EntryKind.Quest: return "Quest";
                case EntryKind.NpcTask: return "NPC tasks";
                case EntryKind.Heard: return "Heard";
                case EntryKind.Research: return "Research";
                case EntryKind.Achievement: return "Achievement";
                default: return "Do next - " + (e.Tag ?? "");
            }
        }

        static void Click(Rect r) => Ledger.Click(r);
    }
}
