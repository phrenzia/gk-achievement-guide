using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>Board E: the full "Keeper's Journal", opened with a hotkey (J by default).</summary>
    public class Journal
    {
        public const float VW = 1280, VH = 880;
        public bool Open;
        public int Tab;
        public string SelId;
        Vector2 _listScroll, _detailScroll;
        string _noteFor, _noteText = "";

        static readonly string[] Tabs = { "Quests", "Heard", "Do Next", "Research", "Achievements" };

        List<Entry> ListFor(Snapshot s, int t)
        {
            switch (t)
            {
                case 1: return s.Heard;
                case 2: return s.DoNext;
                case 3: return s.Research.OrderByDescending(e => e.Needs.All(n => n.Ok)).ThenBy(e => e.Title).ToList();
                case 4: return s.Achievements;
                default: return s.Quests;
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
            // dim the game behind the book
            Ledger.Fill(new Rect(-2000, -2000, 6000, 6000), new Color(0, 0, 0, 0.55f));
            var book = new Rect(80, 48, 1120, 784);
            Ledger.Card(book, Ledger.Dark);

            // header
            float hx = book.x + 20, hy = book.y + 14;
            Ledger.Label(new Rect(hx, hy, 260, 36), "Keeper's Journal", 26, Ledger.Parchment, FontStyle.Bold, TextAnchor.MiddleLeft);
            float tx = hx + 270;
            for (int i = 0; i < Tabs.Length; i++)
            {
                var label = Tabs[i] + " " + ListFor(s, i).Count;
                float w = Ledger.S(14, Color.white, FontStyle.Bold).CalcSize(new GUIContent(label)).x + 24;
                bool on = Tab == i;
                if (Ledger.Button(new Rect(tx, hy, w, 36), label, on ? Ledger.Parchment : Ledger.Hex("2A2118"), on ? Ledger.Ink : Ledger.Parchment, 14))
                { Tab = i; SelId = null; _listScroll = Vector2.zero; }
                tx += w + 4;
            }
            Ledger.Label(new Rect(book.xMax - 260, hy, 150, 36), "Day " + s.Day + " · " + Week.SinWords[Week.SinOfDay(s.Day)], 13, Ledger.Hex("CDBE9E"), FontStyle.Normal, TextAnchor.MiddleRight);
            if (Ledger.Button(new Rect(book.xMax - 100, hy, 80, 36), p.CfgJournalKey.Value + " / Esc", Ledger.Parchment, Ledger.Ink, 13)) Open = false;

            var list = ListFor(s, Tab);
            var sel = list.FirstOrDefault(e => e.Id == SelId) ?? list.FirstOrDefault();
            SelId = sel?.Id;

            float py = hy + 46, ph = book.yMax - 14 - py;
            DrawLeft(s, p, list, sel, new Rect(book.x + 14, py, 400, ph));
            DrawRight(s, p, sel, new Rect(book.x + 420, py, book.width - 434, ph));
            Click(new Rect(-2000, -2000, 6000, 6000)); // swallow leftover clicks so they don't reach the game
        }

        void DrawLeft(Snapshot s, Plugin p, List<Entry> list, Entry sel, Rect r)
        {
            Ledger.Fill(r, Ledger.Parchment);
            float calH = 128;
            var listRect = new Rect(r.x + 14, r.y + 14, r.width - 28, r.height - 28 - calH - 10);
            float rowH = 56, inner = Math.Max(listRect.height, list.Count * (rowH + 4));
            _listScroll = GUI.BeginScrollView(listRect, _listScroll, new Rect(0, 0, listRect.width - 16, inner), false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            if (list.Count == 0)
                Ledger.Label(new Rect(0, 4, listRect.width - 16, 60), EmptyText(), 13, Ledger.Ink2, FontStyle.Italic, TextAnchor.UpperLeft, true);
            float y = 0, w = listRect.width - 18;
            foreach (var e in list)
            {
                var row = new Rect(0, y, w, rowH);
                bool on = sel != null && e.Id == sel.Id;
                Ledger.Fill(row, on ? Ledger.Dark : Ledger.Rule);
                Ledger.Fill(new Rect(row.x + 1, row.y + 1, row.width - 2, row.height - 2), on ? Ledger.Hex("F7F0DF") : (row.Contains(Event.current.mousePosition) ? Ledger.Parchment2 : Ledger.Parchment));
                Ledger.Tint(new Rect(10, y + rowH / 2 - 5, 10, 10), Ledger.Circle, Ledger.KindColor(e.Kind, e.Tag));
                float bw = 0, gw = 0;
                bool goClicked = false;
                if (!string.IsNullOrEmpty(e.TechId))
                {
                    gw = 40;
                    var gr = new Rect(w - gw - 6, y + rowH / 2 - 13, gw, 26);
                    if (Ledger.Button(gr, "Go \u203A", Ledger.Blue, Ledger.Parchment2, 12)) goClicked = true;
                    gw += 6;
                }
                if (!string.IsNullOrEmpty(e.Badge))
                {
                    bw = Ledger.S(12, Color.white, FontStyle.Bold).CalcSize(new GUIContent(e.Badge)).x + 12;
                    var br = new Rect(w - gw - bw - 8, y + rowH / 2 - 10, bw, 20);
                    Ledger.Fill(br, e.Urgent ? Ledger.Red : Ledger.TabBg);
                    Ledger.Label(br, e.Badge, 12, e.Urgent ? Ledger.Parchment2 : Ledger.Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
                }
                string title = (Store.IsPinned(e.Id) ? "\u2605 " : "") + e.Title;
                Ledger.Label(new Rect(30, y + 8, w - 46 - bw - gw, 20), title, 15, Ledger.Ink, FontStyle.Bold);
                Ledger.Label(new Rect(30, y + 30, w - 46 - bw - gw, 18), e.Sub, 12, Ledger.Ink2);
                if (goClicked) p.GoToResearch(e);
                else if (Ledger.Click(row) > 0) { SelId = e.Id; _detailScroll = Vector2.zero; }
                y += rowH + 4;
            }
            GUI.EndScrollView();

            // this week: today + next 5 days, with heard events
            float cy = r.yMax - 14 - calH;
            Ledger.HLine(r.x + 14, cy, r.width - 28, Ledger.Rule);
            Ledger.Label(new Rect(r.x + 14, cy + 6, 200, 22), "This Week", 17, Ledger.Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            float cw = (r.width - 28 - 5 * 4) / 6f;
            for (int i = 0; i < 6; i++)
            {
                int day = s.Day + i;
                var cell = new Rect(r.x + 14 + i * (cw + 4), cy + 34, cw, calH - 38);
                Ledger.Fill(cell, i == 0 ? Ledger.Rust : Ledger.Rule);
                Ledger.Fill(new Rect(cell.x + 1, cell.y + 1, cell.width - 2, cell.height - 2), i == 0 ? Ledger.Hex("F7F0DF") : Ledger.Hex("E2D4B4"));
                Ledger.Label(new Rect(cell.x, cell.y + 4, cell.width, 16), i == 0 ? "Today" : Week.SinWords[Week.SinOfDay(day)], 11, Ledger.Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
                float ey = cell.y + 22;
                var items = new List<(string label, Color color, int tab, string id)>();
                foreach (var h in s.Heard.Where(h => h.DueDay == day)) items.Add((h.Title, Ledger.Purple, 1, h.Id));
                foreach (var q in s.Quests.Where(q => q.Kind == EntryKind.NpcTask))
                    if (q.Steps.Any(x => !x.Done && x.DueDay == day)) items.Add((q.Title, Ledger.Rust, 0, q.Id));
                foreach (var v in s.Visitors.Where(v => v.Sin == Week.SinOfDay(day)))
                    if (!items.Any(x => x.label == v.Name)) items.Add((v.Name, Ledger.Green, -1, null));
                foreach (var it in items.Take(3))
                {
                    var er = new Rect(cell.x + 3, ey, cell.width - 6, 18);
                    Ledger.Fill(er, it.color);
                    Ledger.Label(new Rect(er.x + 3, er.y, er.width - 4, er.height), it.label, 10, Ledger.Parchment2, FontStyle.Normal, TextAnchor.MiddleLeft);
                    if (it.tab >= 0 && Ledger.Click(er) > 0) { Tab = it.tab; SelId = it.id; }
                    ey += 21;
                }
            }
        }

        string EmptyText()
        {
            switch (Tab)
            {
                case 1: return "Nothing heard yet. When an NPC says something will happen on a certain day, it lands here.";
                case 2: return "No suggestions right now.";
                case 3: return "No research is open right now.";
                case 4: return "No achievements in progress.";
                default: return "No active quests or NPC tasks.";
            }
        }

        void DrawRight(Snapshot s, Plugin p, Entry e, Rect r)
        {
            Ledger.Fill(r, Ledger.PageRight);
            if (e == null) return;
            float x = r.x + 22, w = r.width - 44, y = r.y + 18;

            // kind chip + from
            float cw = Ledger.Chip(x, y, KindLabel(e), Ledger.KindColor(e.Kind, e.Tag), 12);
            Ledger.Label(new Rect(x + cw + 8, y, w - cw - 8, 18), e.From, 13, Ledger.Ink2, FontStyle.Normal, TextAnchor.MiddleLeft);
            y += 24;

            // buttons (right side of header)
            float bx = r.xMax - 22 - 170;
            float by = y;
            bool guided = p.GuideId == e.Id;
            if (!string.IsNullOrEmpty(e.TechId))
            {
                if (Ledger.Button(new Rect(bx, by, 170, 36), "Show in research \u203A", Ledger.Blue, Ledger.Parchment2, 14))
                    p.GoToResearch(e);
                by += 40;
            }
            if (!e.NoWalk && (!string.IsNullOrEmpty(e.TargetCustomTag) || !string.IsNullOrEmpty(e.TargetObjId)))
            {
                if (Ledger.Button(new Rect(bx, by, 170, 36), guided ? "Stop trail" : "Guide me (trail)", Ledger.Dark, Ledger.Parchment, 14))
                    p.SetGuide(guided ? null : e.Id);
                by += 40;
            }
            if (e.Kind == EntryKind.Quest || e.Kind == EntryKind.NpcTask || e.Kind == EntryKind.Heard)
            {
                if (Ledger.Button(new Rect(bx, by, 170, 36), Store.IsPinned(e.Id) ? "Unpin" : "Pin to overlay", Ledger.TabBg, Ledger.Ink, 14))
                    { Store.TogglePin(e.Id); p.RefreshSoon(); }
                by += 40;
            }
            if (e.Kind == EntryKind.Heard)
            {
                if (Ledger.Button(new Rect(bx, by, 170, 32), "Dismiss", Ledger.TabBg, Ledger.Ink, 13))
                {
                    var h = Store.Data.Heard.FirstOrDefault(x2 => x2.Id == e.Id);
                    if (h != null) { h.Dismissed = true; Store.MarkDirty(); p.RefreshSoon(); }
                }
                by += 36;
            }
            if (e.Kind == EntryKind.Advice)
            {
                if (Ledger.Button(new Rect(bx, by, 170, 32), "Skip for today", Ledger.TabBg, Ledger.Ink, 13))
                { Advisor.Skip(e); p.RefreshSoon(); }
                by += 36;
            }

            float titleW = w - 184;
            float th = Ledger.Height(e.Title, titleW, 26, FontStyle.Bold);
            Ledger.Label(new Rect(x, y, titleW, th), e.Title, 26, Ledger.Ink, FontStyle.Bold, TextAnchor.UpperLeft, true);
            y += th + 4;
            if (!string.IsNullOrEmpty(e.Where))
            {
                Ledger.Label(new Rect(x, y, titleW, 20), e.Where, 14, Ledger.Ink2);
                y += 22;
            }
            y = Math.Max(y, by) + 14;

            // two columns
            float rightW = 260, leftW = w - rightW - 24;
            float colTop = y;
            var leftRect = new Rect(x, colTop, leftW, r.yMax - 16 - colTop);
            float ly = 0;
            float contentH = MeasureLeft(e, leftW - 16);
            _detailScroll = GUI.BeginScrollView(leftRect, _detailScroll, new Rect(0, 0, leftW - 16, Math.Max(contentH, leftRect.height)), false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            float lw = leftW - 16;
            int done = e.Steps.Count(z => z.Done);
            ly = Heading(0, ly, lw, "Checklist · " + done + " of " + e.Steps.Count);
            if (e.Steps.Count == 0) { Ledger.Label(new Rect(0, ly, lw, 20), "No steps listed by the game for this one.", 14, Ledger.Ink2, FontStyle.Italic); ly += 24; }
            foreach (var st in e.Steps)
            {
                var box = new Rect(0, ly + 2, 18, 18);
                Ledger.Fill(box, st.Done ? Ledger.Green : Ledger.Ink2);
                if (!st.Done) Ledger.Fill(new Rect(box.x + 2, box.y + 2, 14, 14), Ledger.PageRight);
                else Ledger.Label(box, "\u2713", 13, Ledger.Parchment2, FontStyle.Bold, TextAnchor.MiddleCenter);
                float sh = Ledger.Height(st.Text, lw - 28, 15);
                Ledger.Label(new Rect(28, ly, lw - 28, sh), st.Text, 15, st.Done ? Ledger.Ink2 : Ledger.Ink, FontStyle.Normal, TextAnchor.UpperLeft, true);
                if (st.Done) Ledger.HLine(28, ly + 10, Math.Min(lw - 28, Ledger.S(15, Ledger.Ink).CalcSize(new GUIContent(st.Text)).x), Ledger.Ink2);
                ly += Math.Max(22, sh);
                if (!string.IsNullOrEmpty(st.Detail))
                {
                    float dh = Ledger.Height(st.Detail, lw - 28, 13);
                    Ledger.Label(new Rect(28, ly + 2, lw - 28, dh), st.Detail, 13, st.DueDay == s.Day ? Ledger.Red : Ledger.Rust, FontStyle.Bold, TextAnchor.UpperLeft, true);
                    ly += dh + 2;
                }
                ly += 8;
            }
            if (!string.IsNullOrEmpty(e.Why))
            {
                ly = Heading(0, ly + 8, lw, e.Kind == EntryKind.Heard ? "What they said" : "Why it matters");
                float wh = Ledger.Height(e.Why, lw, 14);
                Ledger.Label(new Rect(0, ly, lw, wh), e.Why, 14, Ledger.Ink, FontStyle.Normal, TextAnchor.UpperLeft, true);
                ly += wh;
            }
            GUI.EndScrollView();

            // right column
            float rx = x + leftW + 24, ry = colTop;
            ry = Heading(rx, ry, rightW, "You need");
            var needs = e.Needs.Count > 0 ? e.Needs : null;
            float boxH = (needs?.Count ?? 1) * 32 + 8;
            Ledger.Fill(new Rect(rx, ry, rightW, boxH), Ledger.Rule);
            Ledger.Fill(new Rect(rx + 1, ry + 1, rightW - 2, boxH - 2), Ledger.Hex("F7F0DF"));
            float ny = ry + 4;
            if (needs == null)
            {
                Ledger.Label(new Rect(rx + 10, ny, rightW - 20, 32), "Nothing to gather", 14, Ledger.Ink2, FontStyle.Normal, TextAnchor.MiddleLeft);
            }
            else foreach (var n in needs)
                {
                    Ledger.Label(new Rect(rx + 10, ny, rightW - 100, 32), n.Item, 14, Ledger.Ink, FontStyle.Normal, TextAnchor.MiddleLeft);
                    Ledger.Label(new Rect(rx + rightW - 100, ny, 90, 32), n.Have + " / " + n.Want, 14, n.Ok ? Ledger.Green : Ledger.Red, FontStyle.Bold, TextAnchor.MiddleRight);
                    ny += 32;
                }
            ry += boxH + 12;

            if (!string.IsNullOrEmpty(e.Reward))
            {
                ry = Heading(rx, ry, rightW, "Reward");
                float rh = Ledger.Height(e.Reward, rightW, 14);
                Ledger.Label(new Rect(rx, ry, rightW, rh), e.Reward, 14, Ledger.Ink, FontStyle.Normal, TextAnchor.UpperLeft, true);
                ry += rh + 12;
            }

            ry = Heading(rx, ry, rightW, "My notes");
            string noteId = BaseId(e.Id);
            if (_noteFor != noteId) { _noteFor = noteId; _noteText = Store.Note(noteId); }
            var area = new Rect(rx, ry, rightW, Math.Max(60, r.yMax - 16 - ry));
            Ledger.Fill(area, Ledger.Hex("A8916A"));
            var style = new GUIStyle(GUI.skin.textArea) { fontSize = 13, wordWrap = true };
            style.normal.background = Ledger.Solid(Ledger.Hex("F7F0DF"));
            style.focused.background = Ledger.Solid(Color.white);
            style.normal.textColor = style.focused.textColor = Ledger.Ink;
            GUI.SetNextControlName("gkqh_note");
            var nt = GUI.TextArea(new Rect(area.x + 1, area.y + 1, area.width - 2, area.height - 2), _noteText ?? "", 1000, style);
            if (nt != _noteText) { _noteText = nt; Store.SetNote(noteId, nt); }
            p.TypingInNotes = GUI.GetNameOfFocusedControl() == "gkqh_note";
        }

        static string BaseId(string id) => id != null && id.StartsWith("next_") ? id.Substring(5) : id;

        float MeasureLeft(Entry e, float w)
        {
            float h = 30;
            foreach (var st in e.Steps) h += Math.Max(22, Ledger.Height(st.Text, w - 28, 15)) + 8 + (string.IsNullOrEmpty(st.Detail) ? 0 : Ledger.Height(st.Detail, w - 28, 13) + 4);
            if (e.Steps.Count == 0) h += 24;
            if (!string.IsNullOrEmpty(e.Why)) h += 38 + Ledger.Height(e.Why, w, 14);
            return h + 10;
        }

        static float Heading(float x, float y, float w, string t)
        {
            Ledger.Label(new Rect(x, y, w, 18), t.ToUpperInvariant(), 13, Ledger.Ink2, FontStyle.Bold);
            return y + 26;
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
                default: return "Do next · " + (e.Tag ?? "");
            }
        }

        static void Click(Rect r) => Ledger.Click(r);
    }
}
