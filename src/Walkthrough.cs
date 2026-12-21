using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace GKQuestHelper
{
    /// <summary>One concrete action: where to go and what to do there.</summary>
    public class GStep
    {
        public string Text;      // "Talk to the Merchant at his barn"
        public string Detail;    // materials, tips
        public string Done;      // condition: when this step is complete ("manual" = you tick it)
        public string Target;    // obj id, "tag:custom_tag", or "npc:npc_id"
        public string Where;     // readable place name
        public int Sin;          // only possible on this day of the week (1..6), 0 = any day
    }

    /// <summary>One achievement (or a few earned together) as an ordered list of steps.</summary>
    public class Goal
    {
        public string Id, Title, Chain, Dlc;
        public string[] Ach = new string[0];
        public string Unlock;       // condition: when the story makes this possible (null = from the start)
        public string UnlockHint;   // shown while locked
        public string Warn;         // missable / choice warning
        public GStep[] Steps = new GStep[0];
    }

    /// <summary>Evaluates step and unlock conditions against the live save.</summary>
    public class Ctx
    {
        public HashSet<string> AchDone = new HashSet<string>();
        public Dictionary<string, int> AchHave = new Dictionary<string, int>();
        public Dictionary<string, KnownNPC.TaskState.State> Tasks = new Dictionary<string, KnownNPC.TaskState.State>();
        public HashSet<string> Npcs = new HashSet<string>(), Techs, Crafts, Zones, Phrases, OneTime;
        public HashSet<string> QuestsDone = new HashSet<string>(), QuestsOn = new HashSet<string>();
        public int Day;
        readonly Dictionary<string, bool> _objCache = new Dictionary<string, bool>();

        public static Ctx Read()
        {
            var save = MainGame.me.save;
            var c = new Ctx { Day = save.day };
            var sys = save.achievements;
            if (sys != null)
            {
                var done = AccessTools.Field(typeof(AchievementsSystem), "_completed_fully")?.GetValue(sys) as List<string>;
                var st = AccessTools.Field(typeof(AchievementsSystem), "_completed")?.GetValue(sys) as List<string>;
                var n = AccessTools.Field(typeof(AchievementsSystem), "_completed_n")?.GetValue(sys) as List<int>;
                if (done != null) c.AchDone.UnionWith(done);
                if (st != null && n != null) for (int i = 0; i < Math.Min(st.Count, n.Count); i++) c.AchHave[st[i]] = n[i];
            }
            foreach (var npc in save.known_npcs?.npcs ?? new List<KnownNPC>())
            {
                if (npc == null) continue;
                c.Npcs.Add(npc.npc_id);
                foreach (var t in npc.tasks) c.Tasks[npc.npc_id + "/" + t.id] = t.state;
            }
            c.Techs = new HashSet<string>(save.unlocked_techs);
            c.Crafts = new HashSet<string>(save.unlocked_crafts);
            c.Zones = new HashSet<string>(save.known_world_zones);
            c.Phrases = new HashSet<string>(save.unlocked_phrases);
            c.OneTime = new HashSet<string>(save.completed_one_time_crafts);
            try
            {
                var qs = save.quests;
                if (AccessTools.Field(typeof(QuestSystem), "_succed_quests")?.GetValue(qs) is List<string> ok) c.QuestsDone.UnionWith(ok);
                foreach (var q in qs.GetCurrentQuests()) if (q?.definition != null) c.QuestsOn.Add(q.definition.id);
            }
            catch { }
            return c;
        }

        KnownNPC.TaskState.State TaskState(string key)
        {
            if (Tasks.TryGetValue(key, out var s)) return s;
            // task ids are unique enough: also accept a bare task id
            var hit = Tasks.FirstOrDefault(kv => kv.Key.EndsWith("/" + key));
            return hit.Key != null ? hit.Value : KnownNPC.TaskState.State.Unknown;
        }

        /// <summary>
        /// Terms joined by '&amp;' (and) and '|' (or, lower precedence); '!' negates a term.
        /// ach:ID  task:NPC/TASK (complete)  taskon:TASK (open)  taskseen:TASK (open or complete)  tech:ID  craft:ID
        /// zone:ID  phrase:ID  quest:ID  queston:ID  met:NPC  obj:OBJ_ID (exists in the world)  item:ID>=N  day>=N
        /// onetime:ID  manual (ticked by you)  true / false
        /// </summary>
        public bool Eval(string cond, string manualKey = null)
        {
            if (string.IsNullOrEmpty(cond)) return true;
            foreach (var any in cond.Split('|'))
            {
                bool all = true;
                foreach (var raw in any.Split('&'))
                {
                    var t = raw.Trim();
                    bool neg = t.StartsWith("!");
                    if (neg) t = t.Substring(1).Trim();
                    bool v = Term(t, manualKey);
                    if (neg) v = !v;
                    if (!v) { all = false; break; }
                }
                if (all) return true;
            }
            return false;
        }

        bool Term(string t, string manualKey)
        {
            if (t == "true") return true;
            if (t == "false") return false;
            if (t == "manual") return manualKey != null && Store.Data.DoneAdvice.Contains(manualKey);
            int c = t.IndexOf(':');
            string k = c < 0 ? t : t.Substring(0, c), v = c < 0 ? "" : t.Substring(c + 1);
            try
            {
                switch (k)
                {
                    case "ach": return AchDone.Contains(v);
                    case "task": return TaskState(v) == KnownNPC.TaskState.State.Complete;
                    case "taskon": return TaskState(v) == KnownNPC.TaskState.State.Visible;
                    case "taskseen": return TaskState(v) != KnownNPC.TaskState.State.Unknown;
                    case "tech": return Techs.Contains(v);
                    case "craft": return Crafts.Contains(v);
                    case "zone": return Zones.Contains(v);
                    case "phrase": return Phrases.Contains(v);
                    case "quest": return QuestsDone.Contains(v);
                    case "queston": return QuestsOn.Contains(v);
                    case "met": return Npcs.Contains(v);
                    case "onetime": return OneTime.Contains(v);
                    case "obj":
                        if (!_objCache.TryGetValue(v, out var has))
                            _objCache[v] = has = (WorldMap.GetWorldGameObjectsByObjId(v)?.Any(o => o != null && !o.is_removed) ?? false);
                        return has;
                    case "item":
                        {
                            var p = v.Split(new[] { ">=" }, StringSplitOptions.None);
                            int want = p.Length > 1 ? int.Parse(p[1]) : 1;
                            return MainGame.me.player.data.GetTotalCount(p[0], true) >= want;
                        }
                }
                if (t.StartsWith("day>=")) return Day >= int.Parse(t.Substring(5));
            }
            catch { }
            return false;
        }
    }

    /// <summary>Turns the goal list into what the panels show: the active goal and its current step, the rest, and the locked ones.</summary>
    public static class Walkthrough
    {
        public static string ManualKey(Goal g, int i) => "step:" + g.Id + ":" + i;

        public static bool IsDone(Goal g, Ctx c)
            => g.Ach.Length > 0 ? g.Ach.All(c.AchDone.Contains) : g.Steps.Select((s, i) => c.Eval(s.Done, ManualKey(g, i))).All(x => x);

        /// <summary>Index of the step to do now: the one after the last finished step.</summary>
        public static int CurrentStep(Goal g, Ctx c)
        {
            // story progress (tasks, achievements, buildings) on a later step means the earlier ones are behind you;
            // an item in your bag only ticks its own step
            int last = -1;
            for (int i = 0; i < g.Steps.Length; i++)
                if (Store.Data.DoneAdvice.Contains(ManualKey(g, i)) || (!string.IsNullOrEmpty(g.Steps[i].Done) && c.Eval(Strong(g.Steps[i].Done), ManualKey(g, i)))) last = i;
            for (int i = last + 1; i < g.Steps.Length; i++)
                if (!StepDone(g, i, c)) return i;
            return Math.Max(0, g.Steps.Length - 1);
        }

        public static bool StepDone(Goal g, int i, Ctx c)
            => Store.Data.DoneAdvice.Contains(ManualKey(g, i)) || (!string.IsNullOrEmpty(g.Steps[i].Done) && c.Eval(g.Steps[i].Done, ManualKey(g, i)));

        /// <summary>The condition with item checks taken out.</summary>
        static string Strong(string cond)
        {
            if (cond.IndexOf("item:", StringComparison.Ordinal) < 0) return cond;
            var any = cond.Split('|').Select(a => string.Join("&", a.Split('&').Select(t => t.Trim().TrimStart('!').StartsWith("item:") ? "false" : t)));
            return string.Join("|", any);
        }

        /// <summary>The first open task the game lists for each NPC (Gerry is "crafting_skull_3").</summary>
        static Dictionary<string, Step> _live = new Dictionary<string, Step>();

        /// <summary>Replaces "@live:npc_id" with that NPC's current task from the game.</summary>
        static string Live(string text, out string npc)
        {
            npc = null;
            if (string.IsNullOrEmpty(text)) return text;
            int i = text.IndexOf("@live:");
            if (i < 0) return text;
            int end = i + 6;
            while (end < text.Length && !char.IsWhiteSpace(text[end]) && text[end] != ',' && text[end] != ')') end++;
            var id = text.Substring(i + 6, end - i - 6);
            string task;
            if (_live.TryGetValue(id, out var st)) { task = st.Text; npc = st.NpcId ?? id; }
            else task = "follow " + Text.LOr(id, Text.Humanize(id)) + "'s tasks as they come";
            return (text.Substring(0, i) + task + text.Substring(end)).Trim();
        }

        public static void Build(Snapshot s)
        {
            var c = Ctx.Read();
            _live = new Dictionary<string, Step>();
            foreach (var q in s.Quests.Where(q => q.Kind == EntryKind.NpcTask))
            {
                var first = q.Steps.FirstOrDefault(x => !x.Done);
                if (first != null) _live[q.Id.Substring(4)] = first;
            }
            var goals = AchievementRoute.Goals;
            var active = Store.Data.ActiveGoal;
            Goal activeGoal = null;

            foreach (var g in goals)
            {
                bool done = IsDone(g, c);
                bool open = !done && c.Eval(g.Unlock);
                var e = ToEntry(g, c, s.Day, done, open);
                s.Route.Add(e);
                if (open)
                {
                    s.DoNext.Add(e);
                    if (g.Id == active) activeGoal = g;
                }
            }
            // nothing picked (or the pick is finished): the first open goal on the route
            if (activeGoal == null)
            {
                var first = s.DoNext.FirstOrDefault(x => x.DueDay < 0 || x.DueDay == s.Day) ?? s.DoNext.FirstOrDefault(); // something you can do today
                activeGoal = first == null ? null : goals.First(g => "g_" + g.Id == first.Id);
            }
            if (activeGoal != null)
            {
                s.Active = s.DoNext.First(e => e.Id == "g_" + activeGoal.Id);
                s.ActiveGoal = activeGoal;
                s.ActiveStep = CurrentStep(activeGoal, c);
            }
            // the goal you're on goes first; things that can only be done today next
            s.DoNext = s.DoNext.OrderByDescending(e => e == s.Active).ThenByDescending(e => e.Urgent).ToList();
        }

        static Entry ToEntry(Goal g, Ctx c, int today, bool done, bool open)
        {
            int cur = done ? g.Steps.Length : CurrentStep(g, c);
            var e = new Entry
            {
                Id = "g_" + g.Id,
                Kind = EntryKind.Achievement,
                Tag = "Achv",
                Title = g.Title,
                From = g.Chain + (g.Dlc == null ? "" : " (" + g.Dlc + ")"),
                Reward = string.Join(", ", g.Ach.Select(Route.Name)),
                Why = g.Warn != null ? "Heads up: " + g.Warn : "",
            };
            for (int i = 0; i < g.Steps.Length; i++)
            {
                var st = g.Steps[i];
                bool sd = done || i < cur || (i > cur && StepDone(g, i, c));
                var text = Live(st.Text, out var liveNpc);
                var det = Live(st.Detail, out var liveNpc2);
                var step = new Step(text, sd) { Detail = sd ? null : Where(st, today), NpcId = NpcOf(st.Target) ?? liveNpc ?? liveNpc2 };
                if (!sd && !string.IsNullOrEmpty(det)) step.Detail = (step.Detail != null ? step.Detail + "\n" : "") + det;
                if (!sd && st.Sin > 0) step.DueDay = Week.NextDayWithSin(today, st.Sin);
                e.Steps.Add(step);
            }
            foreach (var a in g.Ach)
            {
                int want = 1;
                try { want = Math.Max(1, GameBalance.me.GetDataOrNull<AchievementDefinition>(a)?.counter ?? 1); } catch { }
                c.AchHave.TryGetValue(a, out var have);
                e.Needs.Add(new Need { Item = Route.Name(a), Have = c.AchDone.Contains(a) ? want : have, Want = want });
            }

            if (done) { e.Badge = "done"; e.Sub = "Done"; e.Progress = 1f; return e; }
            if (!open) { e.Badge = "locked"; e.Sub = "Opens: " + (g.UnlockHint ?? "later in the story"); e.Progress = -1f; e.NoWalk = true; return e; }

            var now = g.Steps.Length > 0 ? g.Steps[cur] : null;
            e.Badge = "step " + (cur + 1) + "/" + g.Steps.Length;
            e.Progress = g.Steps.Length == 0 ? -1f : cur / (float)g.Steps.Length;
            string liveA = null, liveB = null;
            e.StepText = now == null ? "" : Live(now.Text, out liveA);
            e.StepDetail = now == null ? null : Live(now.Detail, out liveB);
            e.Sub = e.StepText;
            e.Where = now == null ? "" : Where(now, today) ?? "";
            if (now != null)
            {
                var live = liveA ?? liveB;
                SetTarget(e, now.Target ?? (live != null ? "npc:" + live : null));
                int sin = EffectiveSin(now);
                if (sin > 0)
                {
                    e.DueDay = Week.NextDayWithSin(today, sin);
                    e.Urgent = e.DueDay == today;
                }
            }
            if (e.Why.Length == 0) e.Why = "Earns: " + e.Reward + ".";
            return e;
        }

        static string Where(GStep st, int today)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(st.Where)) parts.Add(st.Where);
            int sin = st.Sin;
            var npc = NpcOf(st.Target);
            if (sin == 0 && npc != null && Schedule.IsWeeklyVisitor(npc)) sin = Schedule.For(npc)?.Sin ?? 0;
            if (sin > 0)
            {
                int d = Week.NextDayWithSin(today, sin);
                parts.Add(Week.NameOfSin(sin) + (d == today ? " (today)" : " (" + Week.RelDays(d, today) + ")"));
            }
            return parts.Count == 0 ? null : string.Join(" · ", parts);
        }

        /// <summary>The step's own day, or the day its weekly visitor comes.</summary>
        static int EffectiveSin(GStep st)
        {
            if (st.Sin > 0) return st.Sin;
            var npc = NpcOf(st.Target);
            return npc != null && Schedule.IsWeeklyVisitor(npc) ? (Schedule.For(npc)?.Sin ?? 0) : 0;
        }

        static string NpcOf(string target) => target != null && target.StartsWith("npc:") ? target.Substring(4) : null;

        static void SetTarget(Entry e, string target)
        {
            if (string.IsNullOrEmpty(target)) { e.NoWalk = true; return; }
            if (target.StartsWith("tag:")) e.TargetCustomTag = target.Substring(4);
            else if (target.StartsWith("npc:")) e.TargetObjId = target.Substring(4);
            else if (target.StartsWith("tech:")) { e.TechId = target.Substring(5); e.NoWalk = true; }
            else e.TargetObjId = target;
        }
    }
}
