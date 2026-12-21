using System;
using System.Collections.Generic;
using System.Linq;

namespace GKQuestHelper
{
    /// <summary>
    /// Ranks "what should I do next". It is a scoring heuristic over the live save:
    /// time-limited things first, then research you can afford (it unlocks the most),
    /// then NPC tasks and quests, then near-finished achievements.
    /// </summary>
    public static class Advisor
    {
        public static List<Entry> Build(Snapshot s)
        {
            var list = new List<Entry>();
            int today = s.Day;

            foreach (var h in s.Heard)
            {
                int d = h.DueDay - today;
                if (d > 1) continue;
                var e = From(h, d == 0 ? 100 : 80);
                e.Title = (d == 0 ? "Today: " : "Tomorrow: ") + h.Title;
                e.Why = (d == 0 ? "It happens today only. " : "It happens tomorrow, so get ready now. ") + h.Why;
                list.Add(e);
            }

            foreach (var r in s.Research)
            {
                bool affordable = r.Needs.All(n => n.Ok);
                var tech = r.Id.Substring("tech_".Length);
                int kids = 0, crafts = 0;
                try
                {
                    var def = GameBalance.me.GetDataOrNull<TechDefinition>(tech);
                    kids = def?.children?.Count ?? 0;
                    crafts = def?.crafts?.Count ?? 0;
                }
                catch { }
                if (affordable)
                {
                    var e = From(r, 52 + Math.Min(12, 2 * kids + crafts));
                    e.Title = "Research " + Quote(r.Title);
                    e.Sub = "You can afford it now";
                    e.Why = r.Reward + " Points sitting unspent don't help you.";
                    list.Add(e);
                }
                else
                {
                    // how close are we? 0..1
                    float ratio = r.Needs.Count == 0 ? 0 : r.Needs.Min(n => n.Want > 0 ? Math.Min(1f, n.Have / (float)n.Want) : 1f);
                    if (ratio < 0.5f) continue;
                    var miss = r.Needs.Where(n => !n.Ok).Select(n => (n.Want - n.Have) + " " + n.Item);
                    var e = From(r, 20 + 15 * ratio);
                    e.Title = "Get " + string.Join(" + ", miss) + " points";
                    e.Sub = "for " + Quote(r.Title);
                    e.Why = "You're close to " + Quote(r.Title) + ". " + r.Reward;
                    list.Add(e);
                }
            }

            int npcRank = 0;
            foreach (var q in s.Quests)
            {
                if (q.Kind == EntryKind.NpcTask)
                {
                    bool pinned = Store.IsPinned(q.Id);
                    int i = 0;
                    foreach (var st in q.Steps.Where(x => !x.Done).Take(3))
                    {
                        var e = From(q, 0);
                        e.Id = "next_" + q.Id + "_" + i++;
                        e.Title = Text.Short(st.Text, 60);
                        e.Sub = q.Title;
                        e.TargetObjId = st.NpcId ?? q.TargetObjId;
                        e.Steps = new List<Step> { st };
                        e.DueDay = st.DueDay;
                        int d = st.DueDay < 0 ? -1 : st.DueDay - today;
                        string where = string.IsNullOrEmpty(st.Detail) ? "" : st.Detail + ". ";
                        if (d == 0)
                        {
                            e.Score = 92;
                            e.Urgent = true;
                            e.Title = "Today only: " + Text.Short(st.Text, 48);
                            e.Why = where + "This can only be done today; the next chance is 6 days away.";
                        }
                        else if (d == 1)
                        {
                            e.Score = 68;
                            e.Title = "Tomorrow: " + Text.Short(st.Text, 50);
                            e.Why = where + "Plan tomorrow around it.";
                        }
                        else if (d > 1)
                        {
                            e.Score = 28 - d;
                            e.Title = Week.NameOfDay(st.DueDay).Replace("Day of ", "") + ": " + Text.Short(st.Text, 48);
                            e.Why = where + "Can't be done until " + Week.NameOfDay(st.DueDay) + " (" + Week.RelDays(st.DueDay, today) + ").";
                        }
                        else
                        {
                            e.Score = 62 - npcRank * 3 - (i - 1) * 4;
                            e.Why = where + "Open task for " + q.Title + " (" + q.Badge + " done). No set day, so it can be done any time.";
                        }
                        if (pinned) e.Score += 30;
                        list.Add(e);
                    }
                    npcRank++;
                }
                else
                {
                    var e = From(q, 55 + (Store.IsPinned(q.Id) ? 30 : 0));
                    e.Why = "Active story quest. Story quests open new areas and NPCs.";
                    list.Add(e);
                }
            }

            foreach (var a in s.Achievements)
            {
                if (a.Progress < 0.5f) continue;
                var e = From(a, 30 + 20 * a.Progress);
                e.Title = "Achievement: " + a.Title;
                e.Why = "You're " + a.Badge + " of the way there.";
                list.Add(e);
            }

            var skipped = new HashSet<string>(Store.Data.SkippedAdvice.Where(x => x.EndsWith("@" + today)).Select(x => x.Substring(0, x.LastIndexOf('@'))));
            var ordered = list.Where(e => !skipped.Contains(e.Id)).OrderByDescending(e => e.Score).ToList();
            // keep the list varied: at most 2 research items
            var result = new List<Entry>();
            int research = 0;
            foreach (var e in ordered)
            {
                if (e.Tag == "Research" && ++research > 2) continue;
                result.Add(e);
                if (result.Count >= 12) break;
            }
            return result;
        }

        public static void Skip(Entry e)
        {
            if (e == null) return;
            Store.Data.SkippedAdvice.RemoveAll(x => !x.EndsWith("@" + Week.Today)); // forget old days
            Store.Data.SkippedAdvice.Add(e.Id + "@" + Week.Today);
            Store.MarkDirty();
        }

        static string Quote(string s) => "\u201C" + s + "\u201D";

        static Entry From(Entry src, float score) => new Entry
        {
            Id = "next_" + src.Id,
            Kind = EntryKind.Advice,
            Title = src.Title,
            Sub = src.Sub,
            Badge = src.Badge,
            Urgent = src.Urgent,
            Progress = src.Progress,
            From = "Progression helper",
            Where = src.Where,
            Why = src.Why,
            Reward = src.Reward,
            Tag = src.Tag,
            Steps = src.Steps,
            Needs = src.Needs,
            TargetCustomTag = src.TargetCustomTag,
            TargetObjId = src.TargetObjId,
            NoWalk = src.NoWalk,
            TechId = src.TechId,
            DueDay = src.DueDay,
            Score = score,
        };
    }
}
