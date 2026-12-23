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
        public string How;       // "item:ID xN; build:OBJ; craft:ID; tech:ID" -> research / build / gather / craft lines from the game data
        public string Avail;     // condition: when you can actually do this (null = the task in Done has been given to you)
        public bool Night;       // the person or thing is only there at night
        public string WaitText;  // what to tell you while Avail is not met (how the story gets you there)
    }

    /// <summary>One achievement (or a few earned together) as an ordered list of steps.</summary>
    public class Goal
    {
        public string Id, Title, Chain, Dlc;
        public string[] Ach = new string[0];
        public string Unlock;       // condition: when the story makes this possible (null = from the start)
        public string UnlockHint;   // shown while locked
        public string Warn;         // missable / choice warning
        public string Purpose;      // why it matters, for goals that earn nothing themselves
        public GStep[] Steps = new GStep[0];
    }

    /// <summary>Evaluates step and unlock conditions against the live save.</summary>
    public class Ctx
    {
        public HashSet<string> AchDone = new HashSet<string>();
        public Dictionary<string, int> AchHave = new Dictionary<string, int>();
        public Dictionary<string, KnownNPC.TaskState.State> Tasks = new Dictionary<string, KnownNPC.TaskState.State>();
        readonly Dictionary<string, KnownNPC.TaskState.State> _bareTasks = new Dictionary<string, KnownNPC.TaskState.State>();
        public HashSet<string> Npcs = new HashSet<string>(), Techs, Crafts, Zones, Phrases, OneTime;
        public HashSet<string> Said = new HashSet<string>();   // dialogue lines you've already used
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
                foreach (var t in npc.tasks) { c.Tasks[npc.npc_id + "/" + t.id] = t.state; if (!c._bareTasks.ContainsKey(t.id)) c._bareTasks[t.id] = t.state; }
            }
            c.Techs = new HashSet<string>(save.unlocked_techs);
            c.Crafts = new HashSet<string>(save.unlocked_crafts);
            c.Zones = new HashSet<string>(save.known_world_zones);
            c.Phrases = new HashSet<string>(save.unlocked_phrases);
            c.Said = new HashSet<string>(save.black_list_of_phrases);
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
            return _bareTasks.TryGetValue(key, out var b) ? b : KnownNPC.TaskState.State.Unknown;
        }

        /// <summary>
        /// Terms joined by '&amp;' (and) and '|' (or, lower precedence); '!' negates a term.
        /// ach:ID  task:NPC/TASK (complete)  taskon:TASK (open)  taskseen:TASK (open or complete)  tech:ID  craft:ID
        /// zone:ID  phrase:ID (line opened)  said:ID (line used)  quest:ID  queston:ID  met:NPC  obj:OBJ_ID (exists in the world)  item:ID>=N  day>=N
        /// zoneq:ZONE>=N (the zone's score)  onetime:ID  param:OBJ_ID/NAME>=N (a counter the game keeps on that object)  manual (ticked by you)  true / false
        /// </summary>
        public bool Eval(string cond, string manualKey = null)
        {
            if (string.IsNullOrEmpty(cond)) return true;
            string ck = manualKey == null ? cond : cond + "\u0001" + manualKey;
            if (_evalCache.TryGetValue(ck, out var known)) return known;
            bool r = EvalRaw(cond, manualKey);
            _evalCache[ck] = r;
            return r;
        }

        readonly Dictionary<string, bool> _evalCache = new Dictionary<string, bool>();

        bool EvalRaw(string cond, string manualKey)
        {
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
                    case "said": return Said.Contains(v);
                    case "quest": return QuestsDone.Contains(v);
                    case "queston": return QuestsOn.Contains(v);
                    case "met": return Npcs.Contains(v);
                    case "onetime": return OneTime.Contains(v);
                    case "obj":
                        if (!_objCache.TryGetValue(v, out var has))
                            _objCache[v] = has = (WorldMap.GetWorldGameObjectsByObjId(v)?.Any(o => o != null && !o.is_removed) ?? false);
                        return has;
                    case "param":
                        {
                            var p = v.Split(new[] { ">=" }, StringSplitOptions.None);
                            int slash = p[0].IndexOf('/');
                            var id = p[0].Substring(0, slash);
                            var o = id == "player" ? MainGame.me.player : WorldMap.GetWorldGameObjectByObjId(id, true);
                            return o != null && o.GetParamInt(p[0].Substring(slash + 1)) >= int.Parse(p[1]);
                        }
                    case "zoneq":
                        {
                            var p = v.Split(new[] { ">=" }, StringSplitOptions.None);
                            return Shrine.Score(p[0]) >= float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) - 0.01f;
                        }
                    case "item":
                        {
                            var p = v.Split(new[] { ">=" }, StringSplitOptions.None);
                            int want = p.Length > 1 ? int.Parse(p[1]) : 1;
                            return Math.Max(MainGame.me.player.data.GetTotalCount(p[0], true), Howto.Count(p[0])) >= want;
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
        /// <summary>Goals whose steps were renumbered: ticks saved under the old numbers no longer fit them.</summary>
        static readonly HashSet<string> Renumbered = new HashSet<string> { "shrine", "church1", "witchhill", "book", "gc_vampire", "gc_camp2", "darkorgans", "father", "family", "song", "mill", "portal", "gc_memory", "bss_therapy1", "bss_therapy2", "bss_therapy3", "bss_village", "bss_smiler", "fame", "brothers" };

        public static string ManualKey(Goal g, int i) => (Renumbered.Contains(g.Id) ? "step2:" : "step:") + g.Id + ":" + i;

        public static bool IsDone(Goal g, Ctx c)
            => g.Ach.Length > 0 ? g.Ach.All(c.AchDone.Contains) : g.Steps.Select((s, i) => StepDone(g, i, c)).All(x => x);

        /// <summary>Index of the step to do now: the one after the last finished step.</summary>
        public static int CurrentStep(Goal g, Ctx c)
        {
            // story progress (tasks, achievements, buildings) on a later step means the earlier ones are behind you;
            // an item in your bag only ticks its own step
            int last = -1;
            for (int i = 0; i < g.Steps.Length; i++)
                if (Store.Data.DoneAdvice.Contains(ManualKey(g, i)) || (!string.IsNullOrEmpty(g.Steps[i].Done) && c.Eval(Strong(g.Steps[i].Done), ManualKey(g, i)))) last = i;
            // a step that is nothing but one of this goal's own achievements can't be behind you while you haven't earned it
            for (int i = 0; i < last; i++)
                if ((g.Steps[i].Done ?? "").StartsWith("ach:") && g.Ach.Contains(g.Steps[i].Done.Substring(4)) && !StepDone(g, i, c)) return i;
            // nor can a step whose task the game still has open: some goals hand out several tasks at once, done in any order
            for (int i = 0; i < last; i++)
                if (!StepDone(g, i, c) && Given(g.Steps[i], c)) return i;
            for (int i = last + 1; i < g.Steps.Length; i++)
                if (!StepDone(g, i, c)) return i;
            return Math.Max(0, g.Steps.Length - 1);
        }

        /// <summary>The step finishes a task that the game has given you and that is still open.</summary>
        static bool Given(GStep st, Ctx c)
        {
            var ids = TaskIds((st.Done ?? "").Split('|')[0]).ToList();
            ids.AddRange(PartOf.Where(kv => Names(st.Done, kv.Value)).Select(kv => kv.Key));
            return ids.Any(id => c.Eval("taskon:" + id));
        }

        /// <summary>
        /// Later steps you could do right now even though the current one isn't finished: the game has given you their task, and
        /// you have the line (and what it costs). Looks no further than a step that has you fetch something for a later one.
        /// </summary>
        static List<int> Alongside(Goal g, Ctx c, int cur, int today)
        {
            var list = new List<int>();
            for (int i = cur; i < g.Steps.Length; i++)
            {
                var st = g.Steps[i];
                if (StepDone(g, i, c)) continue;
                if ((st.Done ?? "").Contains("item:")) break;
                if (i == cur) continue;
                bool talk = Lines.ByTalk(st, c);
                if (talk ? Lines.Ready(st, c) == null : !Given(st, c) || NpcOf(st.Target) != null) continue;
                if (!DoableNow(st, c, today) || HowSubs(st, c).Any(x => !x.Done) && talk) continue;
                list.Add(i);
            }
            return list;
        }

        static bool DoableNow(GStep st, Ctx c, int today)
        {
            var now = WithTalk(st, c, out var needRel);
            int sin = EffectiveSin(now);
            return needRel == null && c.Eval(AvailOf(now)) && (sin <= 0 || Week.NextDayWithSin(today, sin) == today) && (!now.Night || IsNight());
        }

        /// <summary>
        /// The step to show: the current one, unless it has to wait while another can be done, or another can only be done today.
        /// </summary>
        static int ShownStep(Goal g, Ctx c, int today, out List<int> more)
        {
            int cur = CurrentStep(g, c), shown = cur;
            more = Alongside(g, c, cur, today);
            if (more.Count == 0) return cur;
            bool can = DoableNow(g.Steps[cur], c, today);
            int timed = more.FindIndex(i => EffectiveSin(g.Steps[i]) > 0);
            if (!can) shown = timed >= 0 ? more[timed] : more[0];
            else if (timed >= 0 && EffectiveSin(g.Steps[cur]) <= 0) shown = more[timed];
            if (shown != cur) { more.Remove(shown); if (can) more.Add(cur); }
            return shown;
        }

        public static bool StepDone(Goal g, int i, Ctx c)
            => Store.Data.DoneAdvice.Contains(ManualKey(g, i)) || (!string.IsNullOrEmpty(g.Steps[i].Done) && c.Eval(g.Steps[i].Done, ManualKey(g, i)));

        /// <summary>The condition with item and zone score checks taken out: those say the step is ready, not that it was handed in.</summary>
        static string Strong(string cond)
        {
            if (cond.IndexOf("item:", StringComparison.Ordinal) < 0 && cond.IndexOf("zoneq:", StringComparison.Ordinal) < 0) return cond;
            var any = cond.Split('|').Select(a => string.Join("&", a.Split('&').Select(t => t.Trim().TrimStart('!').StartsWith("item:") || t.Trim().TrimStart('!').StartsWith("zoneq:") ? "false" : t)));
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

        static readonly Dictionary<string, KeyValuePair<float, List<Sub>>> _howCache = new Dictionary<string, KeyValuePair<float, List<Sub>>>();
        static string _freshFor, _lastActive;

        public static void Build(Snapshot s)
        {
            Howto.BeginRefresh();
            _freshFor = Store.Data.ActiveGoal ?? _lastActive;
            var c = Ctx.Read();
            Backups.Tick(c);
            if (!c.AchDone.Contains("decore_dtemple") && c.Eval("taskseen:snake_stars")) Shrine.Check();
            _live = new Dictionary<string, Step>();
            foreach (var q in s.Quests.Where(q => q.Kind == EntryKind.NpcTask))
            {
                var first = q.Steps.FirstOrDefault(x => !x.Done);
                if (first != null) _live[q.Id.Substring(4)] = first;
            }
            var goals = AchievementRoute.Goals;
            var active = Store.Data.ActiveGoal;
            Goal activeGoal = null;
            // Alaric's blood supply: the game never marks it done, and "Beatrice and the blood" has its own step for it
            var covered = new HashSet<string> { "s_ev_13_blood" };
            HashSet<string> also = new HashSet<string>(), onShow = new HashSet<string>();

            foreach (var g in goals)
            {
                bool done = IsDone(g, c);
                bool open = !done && c.Eval(g.Unlock);
                // a goal that isn't open yet can't stand in for the task the game has already given you
                if (open || done) foreach (var st in g.Steps) covered.UnionWith(TasksOf(st));
                if (open)
                {
                    // one goal shows one step: other steps of it that can be done now are listed as the game's own tasks
                    int shown = ShownStep(g, c, s.Day, out var more);
                    foreach (int i in more) also.UnionWith(TasksOf(g.Steps[i]));
                    onShow.UnionWith(TasksOf(g.Steps[shown]));
                }
                var e = ToEntry(g, c, s.Day, done, open);
                s.Route.Add(e);
                if (!open) continue;
                if (e.Waiting != null) { s.Waiting.Add(e); continue; }
                s.DoNext.Add(e);
                if (g.Id == active) activeGoal = g;
            }
            // nothing picked (or the pick can't be done right now): the first thing on the route you can do
            if (activeGoal == null && s.DoNext.Count > 0)
                activeGoal = goals.First(g => "g_" + g.Id == s.DoNext[0].Id);
            if (activeGoal != null)
            {
                s.Active = s.DoNext.First(e => e.Id == "g_" + activeGoal.Id);
                s.ActiveGoal = activeGoal;
                _lastActive = activeGoal.Id;
                s.ActiveStep = ShownStep(activeGoal, c, s.Day, out _);
            }
            // the goal you're on goes first; a visitor who is only here today next; then route order
            s.DoNext = s.DoNext.OrderByDescending(e => e == s.Active).ThenByDescending(e => e.Urgent).ToList();

            also.ExceptWith(onShow);
            covered.ExceptWith(also);
            // story tasks the game has given you that no goal covers yet: they move the story on, which opens goals
            foreach (var q in s.Quests.Where(q => q.Kind == EntryKind.NpcTask))
            {
                var all = q.Steps.Where(x => !x.Done && x.TaskId != null && !covered.Contains(x.TaskId)).ToList();
                // tasks the game shows early that only resolve much later: they wait, with the reason, instead of sitting in your queue
                var open = all.Where(x => !LateTasks.ContainsKey(x.TaskId)).ToList();
                if (open.Count == 0)
                {
                    var late = all.FirstOrDefault();
                    if (late == null) continue;
                    s.Waiting.Add(new Entry
                    {
                        Id = "story_" + q.Id, Kind = EntryKind.NpcTask, Tag = "Story", Badge = "later",
                        Title = q.Title == "Your own goals" ? "Your story" : q.Title,
                        From = "Story task", Sub = LateTasks[late.TaskId], StepText = late.Text, Waiting = LateTasks[late.TaskId],
                        Why = late.Text, NoWalk = true,
                    });
                    continue;
                }
                var e = new Entry
                {
                    Id = "story_" + q.Id,
                    Kind = EntryKind.NpcTask,
                    Tag = "Story",
                    Title = q.Title == "Your own goals" ? "Your story" : q.Title,
                    From = "Story task (opens later goals)",
                    Badge = "story",
                    Sub = open[0].Text,
                    StepText = open[0].Text,
                    StepDetail = open[0].Detail,
                    Where = q.Where,
                    TargetObjId = open[0].NpcId ?? q.TargetObjId,
                    NoWalk = (open[0].NpcId ?? q.TargetObjId) == null,
                    DueDay = open[0].DueDay,
                    Urgent = open[0].DueDay == s.Day,
                    Why = "Not an achievement itself, but finishing it moves the story on and opens new goals.",
                };
                foreach (var x in open) e.Steps.Add(new Step(x.Text, false) { Detail = x.Detail, NpcId = x.NpcId, DueDay = x.DueDay, TaskId = x.TaskId });
                if (e.DueDay >= 0 && e.DueDay != s.Day) { e.Waiting = "Can be done " + Week.RelDays(e.DueDay, s.Day); s.Waiting.Add(e); }
                else s.DoNext.Add(e);
            }
            // no achievement step can be done right now: walk the story task instead
            if (s.Active == null && s.DoNext.Count > 0) s.Active = s.DoNext[0];
        }

        /// <summary>Tasks the game lists early that can't be finished until much later, and why (from the game's dialogue).</summary>
        static readonly Dictionary<string, string> LateTasks = new Dictionary<string, string>
        {
            { "actress_necklace", "The Necklace turns up at the end of the Astrologer's story: nothing to do for it yet" },
            { "player_main", "The ending of the game: the portal on Witch Hill" },
            { "player_portal", "Needs the six magical items: the last part of the story" },
            { "player_laser", "Needs the six magical items: the last part of the story" },
        };

        /// <summary>
        /// Story tasks that finish together with a goal's step, though the step is tracked by something else (mostly its achievement).
        /// While that goal is open they'd only repeat it, so they aren't listed again. From the game's dialogue scripts.
        /// </summary>
        static readonly Dictionary<string, string> PartOf = new Dictionary<string, string>
        {
            { "dlc_souls_s1", "task:dlc_souls_s2" }, { "dlc_souls_s3", "ach:dlc_souls_s_s_4_3" }, { "dlc_souls_s6_a_1", "ach:dlc_souls_s_s_6b_2" },
            { "dlc_souls_s8_4", "ach:dlc_souls_s_s_16_1" }, { "dlc_souls_s12_1", "ach:dlc_souls_s_s_15" }, { "dlc_souls_s15", "ach:dlc_souls_s_s_16_1" },
            { "dlc_souls_s19_2", "ach:dlc_souls_s_s_25" }, { "dlc_souls_s21_2", "ach:dlc_souls_s_s_22" }, { "dlc_souls_s23_2", "ach:dlc_souls_s_s_24" },
            { "dlc_souls_s28_2", "ach:dlc_souls_s_s_34" }, { "dlc_souls_s29_1", "ach:dlc_souls_s_s_30" }, { "dlc_souls_s29_2", "ach:dlc_souls_s_s_31" }, { "dlc_souls_s29_3", "ach:dlc_souls_s_s_33" },
            { "dlc_souls_s40_4", "ach:dlc_souls_s_s_41" }, { "dlc_souls_s45", "ach:dlc_souls_s_s_46" },
            { "s_ev_5_find_the_vampire", "ach:dlc_refugees_s15_3" }, { "s_ev_13_lie", "ach:dlc_refugees_s15_3" }, { "s_ev_14_take_eye", "ach:dlc_refugees_city_1_fin" },
            { "s_ev_26_3_teodoro_ask", "task:s_ev_26_1_take_eye" }, { "dlc_refugees_city_und_3", "ach:dlc_refugees_undertaker" },
            { "snake_help", "task:snake_dark" }, { "snake_necronomicon", "ach:necronomicon" },
        };

        /// <summary>The condition mentions exactly this id ("ach:x" doesn't count for "ach:x_2").</summary>
        static bool Names(string cond, string token) => (cond ?? "").Split('|', '&').Any(t => t.Trim() == token);

        static IEnumerable<string> TasksOf(GStep st) => TaskIds(st.Done).Concat(PartOf.Where(kv => Names(st.Done, kv.Value)).Select(kv => kv.Key));

        static IEnumerable<string> TaskIds(string cond)
        {
            if (string.IsNullOrEmpty(cond)) yield break;
            foreach (var raw in cond.Split('|', '&'))
            {
                var t = raw.Trim().TrimStart('!');
                if (t.StartsWith("task:")) yield return t.Substring(5);
            }
        }

        /// <summary>When you can actually do a step: its own condition, or the task it finishes has been given to you.</summary>
        public static string AvailOf(GStep st)
        {
            if (st.Avail != null) return st.Avail;
            var first = (st.Done ?? "").Split('|')[0].Split('&')[0].Trim();
            return first.StartsWith("task:") ? "taskseen:" + first.Substring(5) : null;
        }

        /// <summary>Research / build / gather / craft lines for a step, from the game's recipes.</summary>
        static List<Sub> HowSubs(GStep st, Ctx c)
        {
            var subs = new List<Sub>();
            if (string.IsNullOrEmpty(st.How)) return subs;
            foreach (var part in st.How.Split(';'))
            {
                var p = part.Trim();
                try
                {
                    // "[condition] line": only while the condition holds, so a repair or delivery you've done isn't asked for again
                    if (p.StartsWith("["))
                    {
                        int end = p.IndexOf(']');
                        if (!c.Eval(p.Substring(1, end - 1))) continue;
                        p = p.Substring(end + 1).Trim();
                    }
                    if (p == "camp") { subs.AddRange(Collections.Camp()); continue; }
                    if (p.StartsWith("shrine:")) { subs.AddRange(Shrine.Subs(int.Parse(p.Substring(7)))); continue; }
                    if (p.StartsWith("item:"))
                    {
                        var body = p.Substring(5); int n = 1;
                        int x = body.LastIndexOf(" x");
                        if (x > 0) { n = int.Parse(body.Substring(x + 2)); body = body.Substring(0, x); }
                        subs.AddRange(Howto.ForItem(body.Trim(), n));
                    }
                    else if (p.StartsWith("build:")) subs.AddRange(Howto.ForBuilding(p.Substring(6).Trim()));
                    else if (p.StartsWith("party:")) subs.AddRange(Tavern.Stock(p.Substring(6).Trim()));
                    else if (p.StartsWith("event:")) subs.AddRange(Howto.ForEvent(p.Substring(6).Trim()));
                    else if (p.StartsWith("craft:")) subs.AddRange(Howto.ForCraft(p.Substring(6).Trim()));
                    else if (p.StartsWith("tech:")) subs.AddRange(Howto.ForTech(GameBalance.me.GetDataOrNull<TechDefinition>(p.Substring(5).Trim())));
                }
                catch (Exception ex) { Plugin.Log.LogWarning("Guide how-to '" + p + "': " + ex.Message); }
            }
            return subs;
        }

        static Entry ToEntry(Goal g, Ctx c, int today, bool done, bool open)
        {
            int first = done ? g.Steps.Length : CurrentStep(g, c);
            int cur = done || !open ? first : ShownStep(g, c, today, out _); // the step to show; "first" is the first one not finished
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
                bool sd = done || i < first || (i > first && StepDone(g, i, c));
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
            string needRel = null;
            if (now != null)
            {
                now = WithTalk(now, c, out needRel);
                if (now != g.Steps[cur] && cur < e.Steps.Count)
                    e.Steps[cur] = new Step(now.Text, false) { Detail = string.Join("\n", new[] { Where(now, today), now.Detail }.Where(x => !string.IsNullOrEmpty(x))), NpcId = NpcOf(now.Target), DueDay = now.Sin > 0 ? Week.NextDayWithSin(today, now.Sin) : e.Steps[cur].DueDay };
            }
            e.Badge = "step " + (cur + 1) + "/" + g.Steps.Length;
            e.Progress = g.Steps.Length == 0 ? -1f : cur / (float)g.Steps.Length;
            string liveA = null, liveB = null;
            e.StepText = now == null ? "" : Live(now.Text, out liveA);
            e.StepDetail = now == null ? null : Live(now.Detail, out liveB);
            // plan ahead: the next step, when it needs a certain day or the night (e.g. gather now, hand in on Snake's day)
            if (now != null && (cur != first || cur + 1 < g.Steps.Length))
            {
                var nx = g.Steps[cur != first ? first : cur + 1];
                var nxWhere = Where(nx, today);
                if (nx.Night || nx.Sin > 0 || (NpcOf(nx.Target) is string nn && Schedule.IsWeeklyVisitor(nn)))
                    e.StepDetail = (string.IsNullOrEmpty(e.StepDetail) ? "" : e.StepDetail + "\n") + "Then: " + Live(nx.Text, out _) + (nxWhere != null ? " (" + nxWhere + ")" : "");
            }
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

                // can you do it right now?
                if (!c.Eval(AvailOf(now)))
                {
                    var npc = NpcOf(now.Target);
                    e.Waiting = Weeks(now.WaitText) ?? (npc != null
                        ? "Not given yet: " + Text.LOr(npc, Text.Humanize(npc)) + " asks for this later in the story"
                        : "Opens later in the story");
                }
                else if (needRel != null) e.Waiting = needRel;
                else if (sin > 0 && e.DueDay != today)
                    e.Waiting = "Only on " + Week.NameOfSin(sin) + " (" + Week.RelDays(e.DueDay, today) + ")";
                else if (now.Night && !IsNight())
                    e.Waiting = "Only at night: come back after dark";
                if (e.Waiting != null) { e.Badge = "waiting"; e.Sub = e.Waiting; if (e.Why.Length == 0) e.Why = Earns(g, e); return e; }

                // how to do it, from the game's recipes: the first unfinished line is where the trail goes
                // the goal you are on is worked out fresh every refresh; the rest at most every 10 seconds
                string hk = g.Id + ":" + cur;
                if (g.Id != _freshFor && _howCache.TryGetValue(hk, out var hc) && UnityEngine.Time.unscaledTime - hc.Key < 10f) e.Subs = hc.Value;
                else { e.Subs = HowSubs(now, c); _howCache[hk] = new KeyValuePair<float, List<Sub>>(UnityEngine.Time.unscaledTime, e.Subs); }
                // the trail tries each open line's place in order (a bench you haven't built can't be walked to),
                // then the step's own place; research gets its own button and doesn't switch the trail off
                var openSubs = e.Subs.Where(x => !x.Done).ToList();
                e.TechId = openSubs.FirstOrDefault(x => x.TechId != null)?.TechId;
                foreach (var x in openSubs) foreach (var t in (x.Target ?? "").Split('|')) if (t.Length > 0 && !e.Targets.Contains(t)) e.Targets.Add(t);
                var own = now.Target ?? (live != null ? "npc:" + live : null);
                if (own != null && !own.StartsWith("tech:"))
                    foreach (var part in own.Split('|'))
                    {
                        var t = part.StartsWith("npc:") ? part.Substring(4) : part;
                        if (!e.Targets.Contains(t)) e.Targets.Add(t);
                    }
                if (e.Targets.Count > 0) e.NoWalk = false;
            }
            if (e.Why.Length == 0) e.Why = Earns(g, e);
            return e;
        }

        /// <summary>
        /// Names the exact line to pick. When you don't have that line yet but an earlier talk opens the way to it, the step
        /// becomes that talk, so the guide never sends you to someone who has nothing to say.
        /// </summary>
        static GStep WithTalk(GStep st, Ctx c, out string needRel)
        {
            needRel = null;
            var line = Lines.Next(st, c, out bool direct);
            if (line == null) return st;
            string say = Lines.Say(line), who = Lines.Who(line);
            bool same = NpcOf(st.Target) == line.Npc || st.Target == line.Npc;
            int have = Lines.Relation(line.Npc);
            if (line.Rel > 0 && have >= 0 && have < line.Rel)
                needRel = who + " only answers " + say + " at relationship " + line.Rel + " (you have " + have + "): finish other tasks for them first";
            var target = line.Npc.StartsWith("npc_") ? "npc:" + line.Npc : line.Npc;
            var place = same ? st.Where : AchievementRoute.Goals.SelectMany(g => g.Steps).FirstOrDefault(x => x.Target == target && !string.IsNullOrEmpty(x.Where))?.Where;
            if (direct)
            {
                bool named = (st.Text + st.Detail).Replace("\u2019", "'").Contains(say.Trim('\''));
                if (same && named) return st;
                return new GStep
                {
                    Text = st.Text, Done = st.Done, Target = target, Where = place, How = st.How, Avail = "true", Night = st.Night, WaitText = st.WaitText,
                    Sin = same ? st.Sin : 0,
                    Detail = (named ? "" : (same ? "Pick " : "Talk to " + who + " and pick ") + say + ".") + (string.IsNullOrEmpty(st.Detail) ? "" : (named ? "" : "\n") + st.Detail),
                };
            }
            return new GStep
            {
                Text = "Talk to " + who + ": pick " + say, Done = st.Done, Target = target, Where = place, Avail = "true",
                Night = line.Npc == "npc_hunchback",
                Detail = "This has to come first. It leads to: " + st.Text,
            };
        }

        static string Earns(Goal g, Entry e) => g.Ach.Length > 0 ? "Earns: " + e.Reward + "." : g.Purpose ?? "Moves the story on.";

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
            if (st.Night) parts.Add("at night");
            return parts.Count == 0 ? null : string.Join(" · ", parts);
        }

        /// <summary>The step's own day, or the day its weekly visitor comes.</summary>
        static int EffectiveSin(GStep st)
        {
            if (st.Sin > 0) return st.Sin;
            var npc = NpcOf(st.Target);
            return npc != null && Schedule.IsWeeklyVisitor(npc) ? (Schedule.For(npc)?.Sin ?? 0) : 0;
        }

        /// <summary>Fills "{weeks}" with how many more visits the Inquisitor's own counter needs (see "darkorgans").</summary>
        static string Weeks(string text)
        {
            if (text == null || !text.Contains("{weeks}")) return text;
            int seen = WorldMap.GetWorldGameObjectByObjId("npc_inquisitor", true)?.GetParamInt("do_count_weeks_after_first_tasty") ?? 0;
            int left = Math.Max(1, 4 - Math.Max(1, seen));
            return text.Replace("{weeks}", left == 1 ? "on his next visit" : "in " + left + " weekly visits");
        }

        static bool IsNight()
        {
            try { return TimeOfDay.me != null && TimeOfDay.me.is_night; } catch { return true; }
        }

        static string NpcOf(string target) => target != null && target.StartsWith("npc:") ? target.Substring(4) : null;

        static void SetTarget(Entry e, string target)
        {
            if (string.IsNullOrEmpty(target)) { e.NoWalk = true; return; }
            target = target.Split('|')[0];
            if (target.StartsWith("zone:") || target.StartsWith("gd:")) return;
            if (target.StartsWith("tag:")) e.TargetCustomTag = target.Substring(4);
            else if (target.StartsWith("npc:")) e.TargetObjId = target.Substring(4);
            else if (target.StartsWith("tech:")) { e.TechId = target.Substring(5); e.NoWalk = true; }
            else e.TargetObjId = target;
        }
    }
}
