using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>Reads the live save and builds the lists the UI shows.</summary>
    public class Snapshot
    {
        public int Day;
        public int Red, Green, Blue;
        public List<Entry> Quests = new List<Entry>();       // story quests + NPC tasks
        public List<Entry> Heard = new List<Entry>();
        public List<Entry> Research = new List<Entry>();     // available to buy now (affordable or not)
        public List<Entry> Achievements = new List<Entry>(); // in progress
        public List<Entry> DoNext = new List<Entry>();        // what you can do right now, in route order
        public List<Entry> Waiting = new List<Entry>();       // open goals blocked on a day or the story
        public List<Entry> Route = new List<Entry>();         // every route step, in order
        public List<Entry> Ongoing = new List<Entry>();       // counted achievements + research you can do now
        public List<Entry> AllAch = new List<Entry>();        // all achievements
        public Entry Active;                                  // the goal the guide is walking you through
        public Goal ActiveGoal;
        public int ActiveStep;
        public List<VisitorInfo> Visitors = new List<VisitorInfo>(); // weekly NPCs you've met
        public bool Ok;

        public IEnumerable<Entry> All => DoNext.Concat(Waiting).Concat(Route).Concat(Ongoing).Concat(AllAch).Concat(Quests).Concat(Heard).Concat(Research);
        public Entry Find(string id) => id == null ? null : id == Plugin.ActiveGuideId ? Active : All.FirstOrDefault(e => e.Id == id);
    }

    public class VisitorInfo { public string NpcId, Name, ZoneId; public int Sin; }

    public static class GameData
    {
        static readonly AccessTools.FieldRef<AchievementsSystem, List<string>> AchDone = AccessTools.FieldRefAccess<AchievementsSystem, List<string>>("_completed_fully");
        static readonly AccessTools.FieldRef<AchievementsSystem, List<string>> AchStarted = AccessTools.FieldRefAccess<AchievementsSystem, List<string>>("_completed");
        static readonly AccessTools.FieldRef<AchievementsSystem, List<int>> AchCounts = AccessTools.FieldRefAccess<AchievementsSystem, List<int>>("_completed_n");

        public static bool InGame
        {
            get
            {
                try { return MainGame.game_started && MainGame.me != null && MainGame.me.save != null && MainGame.me.player != null; }
                catch { return false; }
            }
        }

        // ---- refresh spread over frames: one section per frame, so no single frame carries the whole cost ----
        static Snapshot _pending;
        static int _stage;
        static readonly double[] _stageMs = new double[10];
        static readonly string[] StageNames = { "quests", "npc tasks", "heard+visitors", "research", "achievements", "route", "guide", "finish" };
        public static bool Refreshing => _pending != null;

        /// <summary>Runs the next section of a refresh. Returns the finished snapshot after the last one, else null.</summary>
        public static Snapshot Step()
        {
            if (!InGame) { _pending = null; return new Snapshot(); }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var s = _pending;
            if (s == null)
            {
                s = _pending = new Snapshot();
                _stage = 0;
                s.Day = MainGame.me.save.day;
                Store.EnsureLoaded();
            }
            var save = MainGame.me.save;
            int st = _stage;
            switch (st)
            {
                case 0:
                    Safe("tech points", () =>
                    {
                        var p = MainGame.me.player;
                        s.Red = (int)p.GetParam("r"); s.Green = (int)p.GetParam("g"); s.Blue = (int)p.GetParam("b");
                    });
                    Safe("quests", () => ReadQuests(save, s));
                    break;
                case 1: Safe("npc tasks", () => ReadNpcTasks(save, s)); break;
                case 2: Safe("heard", () => ReadHeard(s)); Safe("visitors", () => ReadVisitors(save, s)); break;
                case 3: Safe("research", () => ReadResearch(save, s)); break;
                case 4: Safe("achievements", () => ReadAchievements(save, s)); break;
                case 5: Safe("route", () => GKQuestHelper.Route.Build(s)); break;
                case 6: Safe("guide", () => { s.DoNext = new List<Entry>(); s.Route = new List<Entry>(); s.Waiting = new List<Entry>(); Walkthrough.Build(s); }); break;
                default:
                    s.Quests = s.Quests.OrderByDescending(e => Store.IsPinned(e.Id)).ToList();
                    s.Ok = true;
                    break;
            }
            _stageMs[st] = sw.Elapsed.TotalMilliseconds;
            _stage++;
            if (st < 7) return null;
            _pending = null;
            return s;
        }

        /// <summary>The slowest section of the last refresh, for the log.</summary>
        public static string SlowestStage()
        {
            int k = 0;
            for (int i = 1; i < StageNames.Length; i++) if (_stageMs[i] > _stageMs[k]) k = i;
            return StageNames[k] + " " + _stageMs[k].ToString("0") + " ms (all: " + string.Join(", ", StageNames.Select((n, i) => n + " " + _stageMs[i].ToString("0"))) + ")";
        }

        public static double SlowestMs => _stageMs.Take(StageNames.Length).Max();

        public static Snapshot Build()
        {
            var s = new Snapshot();
            if (!InGame) return s;
            var save = MainGame.me.save;
            s.Day = save.day;
            Store.EnsureLoaded();

            Safe("tech points", () =>
            {
                var p = MainGame.me.player;
                s.Red = (int)p.GetParam("r"); s.Green = (int)p.GetParam("g"); s.Blue = (int)p.GetParam("b");
            });
            Safe("quests", () => ReadQuests(save, s));
            Safe("npc tasks", () => ReadNpcTasks(save, s));
            Safe("heard", () => ReadHeard(s));
            Safe("visitors", () => ReadVisitors(save, s));
            Safe("research", () => ReadResearch(save, s));
            Safe("achievements", () => ReadAchievements(save, s));
            Safe("route", () => GKQuestHelper.Route.Build(s));
            // the step-by-step guide replaces the route's Do Next / Route lists
            Safe("guide", () => { s.DoNext = new List<Entry>(); s.Route = new List<Entry>(); s.Waiting = new List<Entry>(); Walkthrough.Build(s); });

            // pinned entries float to the top of the quest list
            s.Quests = s.Quests.OrderByDescending(e => Store.IsPinned(e.Id)).ToList();
            s.Ok = true;
            return s;
        }

        static void Safe(string what, Action a)
        {
            try { a(); }
            catch (Exception e) { Plugin.Log.LogWarning($"Reading {what} failed: {e.Message}"); }
        }

        static void ReadQuests(GameSave save, Snapshot s)
        {
            foreach (var qs in save.quests.GetCurrentQuests())
            {
                var def = qs?.definition;
                if (def == null || !def.quest_visible) continue;
                var e = new Entry
                {
                    Id = "q_" + def.id,
                    Kind = EntryKind.Quest,
                    Title = Text.LOr("qt_" + def.id, Text.Humanize(def.id)),
                    From = "Story quest",
                    Tag = "Quest",
                    TargetCustomTag = def.arrow_wgo_custom_tag,
                    TargetObjId = def.arrow_wgo_obj_id,
                };
                var desc = Text.LOr("qd_" + def.id, "");
                e.Sub = desc.Length > 0 ? Text.Short(desc, 70) : "Quest";
                if (desc.Length > 0) e.Steps.Add(new Step(desc, false));
                e.Where = TargetName(e) ?? "";
                s.Quests.Add(e);
            }
        }

        static void ReadNpcTasks(GameSave save, Snapshot s)
        {
            var npcs = save.known_npcs?.npcs;
            if (npcs == null) return;
            int today = s.Day;
            foreach (var npc in npcs.OrderBy(n => SafeSort(n)))
            {
                if (npc?.tasks == null) continue;
                var open = npc.tasks.Where(t => t.state == KnownNPC.TaskState.State.Visible).ToList();
                if (open.Count == 0) continue;
                var done = npc.tasks.Count(t => t.state == KnownNPC.TaskState.State.Complete);
                bool isPlayer = npc.npc_id == "player";
                string name = isPlayer ? "Your own goals" : Text.LOr(npc.npc_id, Text.Humanize(npc.npc_id));
                var e = new Entry
                {
                    Id = "npc_" + npc.npc_id,
                    Kind = EntryKind.NpcTask,
                    Title = name,
                    Badge = done + "/" + (done + open.Count),
                    Progress = (done + open.Count) > 0 ? done / (float)(done + open.Count) : -1f,
                    From = isPlayer ? "Your goals" : "From " + name,
                    Tag = "Talk",
                };
                foreach (var t in npc.tasks)
                {
                    if (t.state == KnownNPC.TaskState.State.Unknown) continue;
                    e.Steps.Add(MakeStep(t, isPlayer ? null : npc.npc_id, today));
                }
                e.Steps = e.Steps.OrderBy(x => x.Done).ThenBy(x => x.DueDay < 0 ? int.MaxValue : x.DueDay).ToList();

                var first = e.Steps.FirstOrDefault(x => !x.Done);
                e.Sub = first == null ? "" : Text.Short(first.Text, 70);
                e.TargetObjId = first?.NpcId ?? (isPlayer ? null : npc.npc_id);
                if (first != null && first.DueDay >= 0)
                {
                    e.DueDay = first.DueDay;
                    e.Urgent = first.DueDay == today;
                    e.Sub = Text.Short(first.Text, 52) + " · " + Week.RelDays(first.DueDay, today);
                }
                if (!isPlayer)
                {
                    var sched = Schedule.Describe(npc.npc_id, today, out _);
                    e.Where = sched != null ? name + ": " + sched : "Talk to " + name;
                }
                s.Quests.Add(e);
            }
        }

        /// <summary>One NPC task line, with the day it names (game day icons) and where the NPC it names will be.</summary>
        static Step MakeStep(KnownNPC.TaskState t, string ownerId, int today)
        {
            string raw = "";
            try { raw = GJL.L("task_" + t.id) ?? ""; } catch { }
            var st = new Step(Text.Clean(t.GetTaskText()), t.state == KnownNPC.TaskState.State.Complete) { TaskId = t.id };
            var who = Schedule.NpcsIn(raw).FirstOrDefault() ?? ownerId;
            st.NpcId = who;
            var days = Schedule.DaysIn(raw);
            var visit = Schedule.For(who);
            int sin = days.Count > 0 ? days[0] : (visit != null && Schedule.IsWeeklyVisitor(who) ? visit.Sin : 0);
            var parts = new List<string>();
            if (visit != null && !string.IsNullOrEmpty(visit.ZoneId))
            {
                parts.Add(Text.LOr(who, Text.Humanize(who)) + ": " + (string.IsNullOrEmpty(visit.Note) ? "in " + Schedule.ZoneName(visit.ZoneId) : visit.Note));
            }
            if (sin > 0)
            {
                st.DueDay = Week.NextDayWithSin(today, sin);
                parts.Add(Week.NameOfSin(sin) + " (" + Week.RelDays(st.DueDay, today) + ")");
            }
            if (parts.Count > 0 && !st.Done) st.Detail = string.Join(" · ", parts);
            return st;
        }
        static void ReadVisitors(GameSave save, Snapshot s)
        {
            foreach (var npc in save.known_npcs.npcs)
            {
                if (npc == null || !Schedule.IsWeeklyVisitor(npc.npc_id)) continue;
                var v = Schedule.For(npc.npc_id);
                if (v == null) continue;
                s.Visitors.Add(new VisitorInfo { NpcId = npc.npc_id, Name = Text.LOr(npc.npc_id, Text.Humanize(npc.npc_id)), Sin = v.Sin, ZoneId = v.ZoneId });
            }
        }

        static int SafeSort(KnownNPC n) { try { return n.sort_order; } catch { return 999999; } }

        static void ReadHeard(Snapshot s)
        {
            foreach (var h in GKQuestHelper.Heard.Active())
            {
                int d = h.DueDay - s.Day;
                s.Heard.Add(new Entry
                {
                    Id = h.Id,
                    Kind = EntryKind.Heard,
                    Title = h.Summary,
                    Sub = h.NpcName + " · " + h.When,
                    Badge = Week.RelDays(h.DueDay, s.Day),
                    Urgent = d <= 1,
                    From = h.NpcName + ", day " + h.HeardOnDay,
                    Where = Week.NameOfDay(h.DueDay),
                    Why = "\"" + h.Line + "\"",
                    Tag = "Event",
                    DueDay = h.DueDay,
                    TargetObjId = string.IsNullOrEmpty(h.NpcId) ? null : h.NpcId,
                    Steps = { new Step("Be there on " + Week.NameOfDay(h.DueDay) + (d == 0 ? " (today)" : ""), false) },
                });
            }
        }

        static void ReadResearch(GameSave save, Snapshot s)
        {
            foreach (var t in GameBalance.me.techs_data)
            {
                if (t == null || t.invisible) continue;
                TechDefinition.TechState st;
                try { st = t.GetState(); } catch { continue; }
                if (st != TechDefinition.TechState.AvailableForPurchase) continue;

                bool canBuy = false;
                try { canBuy = save.CanBuyTech(t.id); } catch { }
                var e = new Entry
                {
                    Id = "tech_" + t.id,
                    Kind = EntryKind.Research,
                    Title = Text.LOr(t.id, Text.Humanize(t.id)),
                    Tag = "Research",
                    From = "Tech tree",
                    Where = "Tech tree (no walk needed)",
                    NoWalk = true,
                    TechId = t.id,
                };
                var p = MainGame.me.player;
                foreach (var type in t.price.Types)
                {
                    int want = (int)t.price.Get(type);
                    if (want <= 0) continue;
                    e.Needs.Add(new Need { Item = PointName(type), Have = (int)p.GetParam(type), Want = want });
                }
                int crafts = t.crafts?.Count ?? 0, kids = t.children?.Count ?? 0, works = t.works?.Count ?? 0;
                var unlocks = new List<string>();
                if (crafts > 0) unlocks.Add(crafts + (crafts == 1 ? " recipe" : " recipes"));
                if (works > 0) unlocks.Add(works + (works == 1 ? " new job" : " new jobs"));
                if (kids > 0) unlocks.Add(kids + " more research");
                e.Reward = unlocks.Count > 0 ? "Unlocks " + string.Join(", ", unlocks) + "." : "Unlocks a perk or bonus.";
                e.Badge = canBuy ? "ready" : "need pts";
                e.Sub = canBuy ? "You can afford it now" : "Short: " + string.Join(", ", e.Needs.Where(n => !n.Ok).Select(n => (n.Want - n.Have) + " " + n.Item));
                e.Score = canBuy ? 1 : 0; // refined by the advisor
                e.Steps.Add(new Step("Collect the points (" + string.Join(", ", e.Needs.Select(n => n.Have + "/" + n.Want + " " + n.Item)) + ")", e.Needs.All(n => n.Ok)));
                e.Steps.Add(new Step("Open the tech tree and research it (click this entry to go straight there)", false));
                s.Research.Add(e);
            }
        }

        public static string PointName(string type)
        {
            switch (type)
            {
                case "r": return "red";
                case "g": return "green";
                case "b": return "blue";
                case "v": return "faith";
                case "gratitude_points": return "gratitude";
                default: return Text.LOr(type, type);
            }
        }

        static void ReadAchievements(GameSave save, Snapshot s)
        {
            var sys = save.achievements;
            if (sys == null) return;
            var done = AchDone(sys) ?? new List<string>();
            var started = AchStarted(sys) ?? new List<string>();
            var counts = AchCounts(sys) ?? new List<int>();
            foreach (var a in GameBalance.me.achievements_data)
            {
                if (a == null || done.Contains(a.id)) continue;
                int idx = started.IndexOf(a.id);
                int have = idx >= 0 && idx < counts.Count ? counts[idx] : 0;
                int want = Math.Max(1, a.counter);
                if (want <= 1 && have == 0) continue; // one-shot achievements with no progress yet: not trackable
                string title = Text.LOr("ach_" + a.id, Text.LOr(a.id, AchName(a.id)));
                s.Achievements.Add(new Entry
                {
                    Id = "ach_" + a.id,
                    Kind = EntryKind.Achievement,
                    Title = title,
                    Sub = have + " of " + want,
                    Badge = have + "/" + want,
                    Progress = have / (float)want,
                    From = "Steam achievement",
                    Tag = "Achv",
                    Reward = "Achievement unlock.",
                    Steps = { new Step("Progress: " + have + " of " + want, false) },
                    Needs = { new Need { Item = "Count", Have = have, Want = want } },
                });
            }
            s.Achievements = s.Achievements.OrderByDescending(e => e.Progress).ToList();
        }

        static string AchName(string id)
        {
            switch (id)
            {
                case "tech_r": return "Earn red tech points";
                case "tech_g": return "Earn green tech points";
                case "tech_b": return "Earn blue tech points";
                case "tech_r2": return "Earn lots of red tech points";
                case "tech_g2": return "Earn lots of green tech points";
                case "tech_b2": return "Earn lots of blue tech points";
            }
            return Text.Humanize(id);
        }

        // ---------- world targets ----------

        // NPCs who aren't around are parked in a hidden strip of the map; send the trail to where they turn up instead
        static readonly Dictionary<string, string> NpcLandmark = new Dictionary<string, string>
        {
            { "npc_merchant", "Tavern" }, { "npc_actress", "Tavern" }, { "npc_actor", "Tavern" }, { "npc_tavern owner", "Tavern" },
            { "npc_mrs chain", "Tavern" }, { "npc_engineer", "Tavern" }, { "npc_potter", "Tavern" }, { "npc_carpenter", "Tavern" },
            { "npc_inquisitor", "witch_pylon" }, { "npc_bishop", "church_0" }, { "npc_astrologer", "garden_empty" }, { "npc_light_keeper", "garden_empty" },
            { "npc_witch", "swamp_fishing_spot" }, { "npc_hunchback", "npc_guard_6" }, { "npc_blacksmith", "tag:grinder_bs" }, { "npc_miller", "mill_broken_obj" },
            { "npc_marquis_teodoro_jr", "refugee_camp_tent_1" }, { "npc_master_alarich", "refugee_camp_tent_2" }, { "npc_vampire_carl", "refugee_builddesk" },
            { "npc_refugee_cook", "refugee_builddesk" }, { "npc_refugee_coffin_maker", "refugee_builddesk" }, { "npc_refugee_tanner", "refugee_builddesk" },
            { "npc_refugee_moneylender", "refugee_builddesk" }, { "npc_shepherds_wife", "npc_shepherd" }, { "npc_alice", "npc_farmer" },
            { "npc_farmers son", "npc_farmer" }, { "npc_ghost", "players_tavern_builddesk" }, { "npc_beekeeper", "beegarden_table_broken" },
            { "talking_skull", "crafting_skull_3" }, { "npc_euric", "morgue_1" }, { "npc_smiler", "morgue_1" }, { "npc_cultist", "morgue_1" },
        };

        // indoor areas live below the outdoor map; from outside, aim for the way in
        static readonly Dictionary<string, string> ZoneEntrance = new Dictionary<string, string>
        {
            { "tavern", "Tavern" }, { "church", "church_0" }, { "home", "house_1" }, { "alarich_tent_inside", "refugee_camp_tent_2" },
            { "morgue", "morgue_1" }, { "souls", "morgue_1" }, { "euric_room", "morgue_1" }, { "alchemy", "morgue_1" },
            { "players_tavern", "teleport_outside_tavern_custom" }, { "player_tavern_cellar", "teleport_outside_tavern_custom" },
            { "cellar", "morgue_1" }, { "cellar_storage", "morgue_1" }, { "sacrifice", "morgue_1" },
        };

        const float IndoorY = -5800f;

        static bool Parked(Vector2 p) => p.x > 12700 && p.x < 16500 && p.y > -6500 && p.y < -5900;

        // an area of the map (sea cliffs, burned house): its build desk if it has one, else the object nearest its middle
        static readonly Dictionary<string, WorldGameObject> _zoneSpot = new Dictionary<string, WorldGameObject>();
        static readonly Dictionary<string, float> _zoneRetry = new Dictionary<string, float>();

        static WorldGameObject InZone(string zone)
        {
            // scanning the whole map is slow: an area that came up empty is not looked for again for a minute
            if (_zoneSpot.TryGetValue(zone, out var hit))
            {
                if (hit != null && !hit.is_removed) return hit;
                if (hit == null && _zoneRetry.TryGetValue(zone, out var at) && UnityEngine.Time.unscaledTime < at) return null;
            }
            _zoneRetry[zone] = UnityEngine.Time.unscaledTime + 60f;
            var inZone = new List<WorldGameObject>();
            foreach (var o in WorldMap.objs)
            {
                if (o == null || o.is_removed) continue;
                string z = null;
                try { z = o.GetMyWorldZoneId(); } catch { }
                if (z == zone) inZone.Add(o);
            }
            if (inZone.Count == 0) { _zoneSpot[zone] = null; return null; }
            hit = inZone.FirstOrDefault(o => o.obj_id.EndsWith("_builddesk"));
            if (hit == null)
            {
                var mid = new Vector2(inZone.Average(o => o.pos.x), inZone.Average(o => o.pos.y));
                hit = inZone.OrderBy(o => (o.pos - mid).sqrMagnitude).First();
            }
            _zoneSpot[zone] = hit;
            return hit;
        }

        /// <summary>The pile of soil the game put at a named map point; null once it's dug up.</summary>
        static WorldGameObject Buried(string point)
        {
            var gd = WorldMap.GetGDPointByGDTag(point, false, false);
            if (gd == null) return null;
            Vector2 at = gd.transform.position;
            return WorldMap.GetWorldGameObjectsByObjId("pile_on_ground")?.Where(o => o != null && !o.is_removed && (o.pos - at).sqrMagnitude < 100f * 100f)
                .OrderBy(o => (o.pos - at).sqrMagnitude).FirstOrDefault();
        }

        // chests inside village houses, which are no zone of their own: from outside, aim for the house
        static readonly Dictionary<string, string> HouseOf = new Dictionary<string, string>
        {
            { "farmers_house_chest", "village_farmer_house_mid" }, { "adams_house_chest", "mf_potter_wheel_1_decor" },
        };

        static WorldGameObject Find(string target)
        {
            if (string.IsNullOrEmpty(target)) return null;
            if (target.StartsWith("tag:")) return WorldMap.GetWorldGameObjectByCustomTag(target.Substring(4), true);
            if (target.StartsWith("zone:")) return InZone(target.Substring(5));
            if (target.StartsWith("gd:")) return Buried(target.Substring(3));
            var list = WorldMap.GetWorldGameObjectsByObjId(target);
            if (list == null || list.Count == 0) return null;
            var me = MainGame.me.player.pos;
            return list.Where(x => x != null && !x.is_removed).OrderBy(x => (x.pos - me).sqrMagnitude).FirstOrDefault();
        }

        /// <summary>The real object, or a stand-in when the NPC is away or the place is indoors and you're outside.</summary>
        static WorldGameObject Reachable(WorldGameObject w)
        {
            if (w == null) return null;
            var me = MainGame.me.player.pos;
            bool parked = Parked(w.pos);
            bool indoorsFromOutside = w.pos.y < IndoorY && me.y > IndoorY;
            if (!parked && !indoorsFromOutside)
            {
                // your tavern's cellar is reached from the taproom: from there, aim for the stairs
                try
                {
                    if (w.GetMyWorldZoneId() == "player_tavern_cellar" && MainGame.me.player.GetMyWorldZoneId() == "players_tavern")
                        return Find("tag:tp_tavern_to_cellar_b_") ?? w;
                }
                catch { }
                return w;
            }
            if (!string.IsNullOrEmpty(w.custom_tag) && HouseOf.TryGetValue(w.custom_tag, out var house))
            {
                var h = Find(house);
                if (h != null) return h;
            }
            if (NpcLandmark.TryGetValue(w.obj_id, out var lm))
            {
                var l = Find(lm);
                if (l != null && !Parked(l.pos) && !(l.pos.y < IndoorY && me.y > IndoorY)) return l;
            }
            string zone = null;
            try { zone = w.GetMyWorldZoneId(); } catch { }
            if (!string.IsNullOrEmpty(zone) && ZoneEntrance.TryGetValue(zone, out var door))
            {
                var d = Find(door);
                if (d != null) return d;
            }
            return parked ? null : w;
        }

        public static WorldGameObject ResolveTarget(Entry e)
        {
            if (e == null || e.NoWalk || !InGame) return null;
            try
            {
                // guide steps: the first of their places that is actually in the world
                foreach (var t in e.Targets)
                {
                    var w = Reachable(Find(t));
                    if (w != null) return w;
                }
                var r = Reachable(ResolveRaw(e));
                if (r != null) return r;
            }
            catch { }
            return null;
        }

        static WorldGameObject ResolveRaw(Entry e)
        {
            try
            {
                if (!string.IsNullOrEmpty(e.TargetCustomTag))
                {
                    var w = WorldMap.GetWorldGameObjectByCustomTag(e.TargetCustomTag, true);
                    if (w != null) return w;
                }
                if (!string.IsNullOrEmpty(e.TargetObjId))
                {
                    var list = WorldMap.GetWorldGameObjectsByObjId(e.TargetObjId);
                    if (list != null && list.Count > 0)
                    {
                        var me = MainGame.me.player.pos;
                        return list.Where(x => x != null).OrderBy(x => (x.pos - me).sqrMagnitude).FirstOrDefault();
                    }
                }
            }
            catch { }
            return null;
        }

        static string TargetName(Entry e)
        {
            var w = ResolveTarget(e);
            if (w == null) return null;
            return Text.LOr(w.obj_id, Text.Humanize(w.obj_id));
        }
    }
}
