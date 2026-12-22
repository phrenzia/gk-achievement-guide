using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace GKQuestHelper
{
    public class RStep
    {
        public string Id, Title, How, Warn;
        public string[] Ach = new string[0];
        public string[] Npcs = new string[0];
    }

    public class RChain
    {
        public string Id, Name, Dlc;
        public bool Last;          // only suggested once everything else is done (the ending)
        public RStep[] Steps;
    }

    /// <summary>
    /// The achievement route: every achievement in the game (base + DLC), grouped into story chains in a sensible order.
    /// Progress is read from the save, so steps tick off by themselves. The game's own NPC tasks and heard events
    /// for a step's NPCs are folded into that step.
    /// </summary>
    public static class Route
    {
        static RStep S(string id, string title, string[] ach, string[] npcs, string how, string warn = null)
            => new RStep { Id = id, Title = title, Ach = ach, Npcs = npcs ?? new string[0], How = how, Warn = warn };
        static string[] A(params string[] x) => x;

        const string Base = "Base game", SS = "Stranger Sins", GC = "Game of Crone", BSS = "Better Save Soul";

        public static readonly RChain[] Chains =
        {
            new RChain { Id = "start", Name = "Getting started", Dlc = Base, Steps = new[] {
                S("basics", "Graveyard basics", A("bury_1_body", "first_slice", "fix_garden", "fix_bridge", "astro_skull", "bury_10_bodies"), A("npc_astrologer"),
                  "Bury bodies in prepared graves (10 in total).|Cut a slice of flesh from a body on the morgue table.|Repair the garden behind your house and the bridge.|Take a skull from a body and give it to the Astrologer."),
                S("meet", "Meet everyone", A("meet_bishop", "meet_merch", "meet_inq", "meet_astro", "meet_snake", "meet_actress"), A("npc_actress"),
                  "Talk to each of them once. The weekly visitors only come on their day (the This Week calendar shows when).|Ms Charm is at the tavern on her day."),
            }},
            new RChain { Id = "merchant", Name = "The Merchant", Dlc = Base, Steps = new[] {
                S("company", "Start Graveyard Veggies", A("merch_deal"), A("npc_merchant"),
                  "Follow the Merchant's tasks: Hiccup Grass, a cure for his curse, then 12 carrots, 12 cabbages and 12 beets for testing.|Get a Trade License through the Royal Service Box to start the company."),
                S("fame", "Company fame and gold dinners", A("merch_5_fame", "cook_golddinner"), A("npc_merchant", "npc_actress"),
                  "Bring him 5 gold-star Dinners (top-quality ingredients); the first one earns Dream dinner.|Reach 3 marketing, win Ms Charm's support and sell crates until the company has 5 Fame."),
                S("brothers", "Two brothers", A("hidden_merch_bish"), A("npc_merchant", "npc_bishop"),
                  "Finish the Merchant's tasks ('Make nice', the big ceremony, relationship 100) so he forgives his brother."),
            }},
            new RChain { Id = "church", Name = "The Bishop and the church", Dlc = Base, Steps = new[] {
                S("church1", "Upgrade the church", A("church_up_1"), A("npc_bishop"),
                  "Raise graveyard quality (white skulls) and church quality (crosses) as the Bishop asks.|Get building permission from the Crown through the Royal Service Box, then build the upgrade."),
                S("stone", "Stone fence and marble quarry", A("stone_fence", "marble"), null,
                  "Research stone working, then build a stone fence all the way around the graveyard.|Research marble and get the marble quarry ready (the Bishop's statues need marble)."),
                S("mill", "Fix the mill", A("fix_mill"), A("npc_miller"),
                  "Repair the Miller's windmill; the repair site shows what it needs."),
                S("church2", "Upgrade the church again", A("church_up_2"), A("npc_bishop"),
                  "Rightful Citizen Papers, 3 gold-star Marble Statues, 50 crosses and 200 white skulls, as the Bishop's tasks ask."),
            }},
            new RChain { Id = "inquisitor", Name = "The Inquisitor and Witch Hill", Dlc = Base, Steps = new[] {
                S("guards", "Get rid of the guards", A("witch_hill", "craft_gold_wine"), A("npc_inquisitor"),
                  "Meet the Inquisitor on Witch Hill on his day.|Make 10 silver-star wines for the guards; push one bottle to gold-star for Winemaker."),
                S("burgers", "Burgers at the burning", A("burger_seller"), A("npc_inquisitor"),
                  "Build the snack tent on Witch Hill, make 10 Beers and 5 Burgers, and sell burgers at the next burning."),
                S("organs", "Three dark organs", A("all_darkparts"), A("npc_inquisitor"),
                  "Harvest three dark organs from corpses as evidence of the dark cult."),
            }},
            new RChain { Id = "snake", Name = "Snake", Dlc = Base, Steps = new[] {
                S("necro", "Necronomicon and a chicken", A("necronomicon", "summon_snake"), A("npc_cultist"),
                  "Study the Key and open the metal gate.|Get the Necronomicon and give it to Snake, then help with his ritual."),
                S("shrine", "Decorate the Dark Shrine", A("decore_dtemple"), A("npc_cultist"),
                  "Decorate the Dark Shrine in the Dark Church (Snake asks for 20 pentagrams there)."),
                S("hunter", "The Vampire Hunter", A("kill_witcher"), A("npc_cultist"),
                  "Help Snake with his trap near Witch Hill and deal with the Vampire Hunter."),
                S("father", "A father and a son", A("hidden_imyourfather"), A("npc_cultist", "npc_inquisitor"),
                  "Finish Snake's tasks: Damask Sword, Golden Apple from dungeon level 15, a Dark Heart, relationship 100."),
            }},
            new RChain { Id = "dungeon", Name = "The dungeon", Dlc = Base, Steps = new[] {
                S("dungeon", "Clear the dungeon", A("dungeon_1", "dungeon_2", "dungeon_3"), null,
                  "Clear dungeon levels 5, 10 and 15.|Better swords and armour from the smithy make it far easier; drink health potions freely (they count toward Health care)."),
            }},
            new RChain { Id = "astro", Name = "The Astrologer", Dlc = Base, Steps = new[] {
                S("book", "Best seller", A("astro_book"), A("npc_astrologer"),
                  "Get the old keeper's Diary from the church cellar and the acid/restoration tools to read it.|Write a silver-star book, then a gold-star book, and give it to him."),
                S("family", "Prodigal father", A("hidden_act_astro"), A("npc_astrologer", "npc_actress", "npc_gypsy"),
                  "Ask the Gypsy Baron about Esmeralda and her child, find out what Ms Charm knows, help free Vagner and earn her forgiveness."),
            }},
            new RChain { Id = "charm", Name = "Ms Charm and Vagner", Dlc = Base, Steps = new[] {
                S("perfume", "Perfume and the ideal song", A("parfume", "ideal_song"), A("npc_actress", "npc_actor"),
                  "Give Ms Charm a vial of perfume.|For Vagner: bring an infusion of fly agaric and meet him at night on the sea cliffs near the Mountain Fort."),
            }},
            new RChain { Id = "farm", Name = "Farming and fishing", Dlc = Base, Steps = new[] {
                S("pumpkin", "Golden pumpkin", A("gold_pumpkin"), A("npc_witch"),
                  "Grow pumpkins with the best fertiliser until one is gold-star (Clotho wants a silver-star one too)."),
                S("goldfish", "Gold fish and fish sticks", A("fish_goldfish", "eat_fishstick"), null,
                  "Keep fishing in different spots until a goldfish bites.|Cook fish sticks and eat one."),
            }},
            new RChain { Id = "gerry", Name = "Gerry", Dlc = Base, Steps = new[] {
                S("betray", "He trusted you...", A("betray_gerry"), A("npc_inquisitor"),
                  "When the story gives you the chance to give Gerry up to the Inquisitor, take it.",
                  "This is a story choice. Back up your save before you make it, in case it changes Gerry's later scenes."),
            }},

            new RChain { Id = "ss_tavern", Name = "Your own tavern", Dlc = SS, Steps = new[] {
                S("tavern", "Build the tavern", A("dlc_stories_buy_land", "dlc_stories_build_tavern", "dlc_stories_barman"), A("npc_tavern owner", "npc_dig", "npc_engineer"),
                  "Follow Gerry's tasks: unearth the cognac keg between the Village and the Lighthouse, and the machine.|Buy land from Horadric (talk to Dig about it), then hire Cory: 12 iron parts, 12 planks, 12 nails and 50 silver.|Build a wooden bartender and set it behind the bar."),
                S("timemachine", "The time machine", A("dlc_stories_cut_scene_1", "dlc_stories_cut_scene_6", "dlc_stories_cut_scene_9", "dlc_stories_cut_scene_10", "dlc_stories_cut_scene_14", "dlc_stories_cut_scene_18"), null,
                  "Use the archaeological time machine.|Every ancient artifact you bring Gerry (statuette, wine flask, lockpicks, dagger, belt, shards, ring, signet, medallion, amulet) unlocks another scene; watch them all."),
                S("events", "First events", A("dlc_stories_first_alcoparty", "dlc_stories_first_stand_up", "dlc_stories_first_sharmel_song", "dlc_stories_first_rat_race"), A("npc_actress", "npc_light_keeper"),
                  "Throw an alco-party.|Comedy show: needs a drum set.|Concert: persuade Ms Charm to sing.|Rat race: borrow a rat (Lighthouse Keeper, Gypsy Baron or Koukol)."),
                S("quality", "Tavern quality 20 / 40 / 80", A("dlc_stories_tavern_q_20", "dlc_stories_tavern_q_40", "dlc_stories_tavern_q_80"), A("npc_hunchback", "npc_potter"),
                  "Improve tables, chairs and decorations; Koukol's and Adam's tasks push this along."),
                S("goodevents", "Excellent events", A("dlc_stories_good_alcoparty", "dlc_stories_good_stand_up", "dlc_stories_good_sharmel_song", "dlc_stories_good_rat_race", "dlc_stories_15_events"), null,
                  "Run each event again with a high-quality tavern and good drinks and food.|15 events in total."),
            }},

            new RChain { Id = "gc_vampire", Name = "The vampire", Dlc = GC, Steps = new[] {
                S("vampire", "Find and expose the vampire", A("dlc_refugees_s1", "dlc_refugees_s5", "dlc_refugees_s10", "dlc_refugees_s12"), A("npc_tavern owner", "npc_master_alarich", "npc_marquis_teodoro_jr"),
                  "Question Miss Chain, the Farmer's son and Rosa about the vampire.|Stay near Alaric's tent at night to expose it, then hear Alaric out."),
                S("beatrice", "Lady Beatrice and the blood", A("dlc_refugees_s15_1", "dlc_refugees_s15_2", "dlc_refugees_s15_3"), A("npc_master_alarich", "npc_inquisitor", "npc_tavern owner"),
                  "Bring a drop of blood, meet Lady Beatrice.|Supply the vampire with blood and tell Horadric the vampire is dead (both count)."),
                S("memories", "Memories and spirits", A("dlc_refugees_s18", "dlc_refugees_s23", "dlc_refugees_s28", "dlc_refugees_s33", "dlc_refugees_s37"), A("npc_witch", "npc_marquis_teodoro_jr", "npc_vampire_carl"),
                  "Have Clotho disenchant the jawbone; make Memory tincture and apply it.|Make the Pagan amulet on the church workbench and take it to the last room of dungeon level 8.|Survey Misty Quagmire with the Witcher's Eye and clear the ambushes.|Interrogate vampire Carl; apply Memory tincture to the vampire's shoe."),
                S("offer", "Beatrice's offer and the refugees", A("dlc_refugees_s40", "dlc_refugees_s46_or_s53"), A("npc_master_alarich", "npc_hunchback", "npc_marquis_teodoro_jr"),
                  "Hear Lady Beatrice's offer, then rescue the refugees (any of the rescue routes counts).",
                  "This is the DLC's big choice. Back up your save before deciding."),
            }},
            new RChain { Id = "gc_rev", Name = "The revolution", Dlc = GC, Steps = new[] {
                S("revolution", "Donkey's revolution", A("dlc_refugees_d1", "dlc_refugees_d3", "dlc_refugees_d6", "dlc_refugees_d10", "dlc_refugees_d16"), A("npc_blacksmith", "npc_witch"),
                  "Build the contraband box and send what Donkey asks, in order:|Cookbook and 5 red apples; anti-money aphorisms and 5 faith.|Battle horseshoes and iron unicorn horns (Krezvold) and a magic pumpkin (Clotho, 50 silver).|White and black paint, 5 Jelly of Incredible Power, then a donkey banner."),
            }},
            new RChain { Id = "gc_camp", Name = "The refugee camp", Dlc = GC, Steps = new[] {
                S("camp", "Build up the camp", A("dlc_refugees_city_1_fin", "dlc_refugees_city_2_fin", "dlc_refugees_city_3_fin"), A("npc_marquis_teodoro_jr"),
                  "Wells, tents and a garden until 7 people live there.|Improve warehouse and campfire, more tents and a workbench, to 11 people.|Stakes, a rack of swords and a viewing tower."),
                S("campers", "Help the refugees", A("dlc_refugees_cook", "dlc_refugees_undertaker", "dlc_refugees_tanner", "dlc_refugees_paradise"), A("npc_refugee_cook", "npc_refugee_coffin_maker", "npc_refugee_tanner", "npc_refugee_moneylender"),
                  "Cook: a kitchen, improve it, then hives.|Undertaker: iron chisels, wood wedges, a workbench, steel chisels.|Tanner: tanning bench, animal farm, a cow and hens.|Moneylender: pay back the money. All of it together makes the camp a Paradise."),
            }},

            new RChain { Id = "bss_euric", Name = "Euric", Dlc = BSS, Steps = new[] {
                S("rooms", "Euric's rooms", A("dlc_souls_s_s_1", "dlc_souls_s_s_4_3", "dlc_souls_s_s_6a", "dlc_souls_s_s_6b_2"), A("npc_euric"),
                  "Repair the strange mechanisms, bring him a Berry pie and a bottle of oil.|Restore the room's furniture and ask about the lost tooth; return the stained glass window to the church."),
                S("therapy", "Curing therapy", A("dlc_souls_s_s_16_1", "dlc_souls_s_s_25", "dlc_souls_s_s_34"), A("npc_euric"),
                  "Make the extension for human healing and run the three healing sessions as Euric asks."),
                S("shards", "The sin shards", A("dlc_souls_s_s_15", "dlc_souls_s_s_22", "dlc_souls_s_s_24", "dlc_souls_s_s_30", "dlc_souls_s_s_31", "dlc_souls_s_s_33"), A("npc_bishop", "npc_actor", "npc_merchant", "npc_inquisitor", "npc_astrologer", "npc_actress"),
                  "Pride: have Vagner write an ode and recite it to the Bishop.|Wrath and Gluttony: the Inquisitor, and the strange sauce for the Merchant (church workbench).|Sloth, Lust and Envy: follow Euric; Ms Charm has to dance with him."),
            }},
            new RChain { Id = "bss_village", Name = "The village repairs", Dlc = BSS, Steps = new[] {
                S("repairs", "Help the villagers", A("dlc_souls_s_s_35", "dlc_souls_s_s_41"), A("npc_carpenter"),
                  "Repair the table, toilet, egg basket, hives, potter's wheel, lantern and clothesline.|Wash the cow with 4 ash, and clear the garbage at the Town's southern border."),
                S("smiler", "Smiler's journey", A("dlc_souls_s_s_46"), A("npc_smiler"),
                  "Find the missing part of the Keeper's Book (ask Gerry), bring it to Smiler and help him through the portal."),
            }},

            new RChain { Id = "ending", Name = "Back home", Dlc = Base, Last = true, Steps = new[] {
                S("portal", "Switch on the portal", A("hidden_portal"), A("npc_cultist", "npc_inquisitor", "npc_astrologer"),
                  "Ask Snake to help find the six magical items and craft the Spirit Laser.|Get the Inquisitor to remove the guard from the portal, then activate it on Witch Hill.",
                  "This is the main story's ending. Leave it until everything else is done, and back up your save first."),
            }},
        };

        /// <summary>Counted achievements that run alongside everything else.</summary>
        static readonly Dictionary<string, string> Counters = new Dictionary<string, string>
        {
            { "bury_50_bodies", "Bury every body that arrives." },
            { "first_slice_10", "Cut flesh from bodies on the morgue table." },
            { "tech_r", "Pick up red research orbs (from crafting and work)." },
            { "tech_g", "Pick up green research orbs (from nature work: farming, gathering)." },
            { "tech_b", "Pick up blue research orbs (from studying and the church)." },
            { "tech_r2", "Pick up red research orbs." },
            { "tech_g2", "Pick up green research orbs." },
            { "tech_b2", "Pick up blue research orbs." },
            { "cook_1", "Cook dishes or drinks you've never made before." },
            { "cook_2", "Cook dishes or drinks you've never made before." },
            { "cook_3", "Cook dishes or drinks you've never made before." },
            { "craft_alch_1", "Discover new alchemy recipes." },
            { "craft_alch_2", "Discover new alchemy recipes." },
            { "craft_alch_3", "Discover new alchemy recipes." },
            { "fish_1", "Catch fish you haven't caught yet: try every fishing spot, rod and bait." },
            { "fish_2", "Catch fish you haven't caught yet: try every fishing spot, rod and bait." },
            { "fish_3", "Catch fish you haven't caught yet: try every fishing spot, rod and bait." },
            { "fish_200", "Catch fish, any kind." },
            { "eat_healpots", "Drink health potions, any time. Make red ones at the alchemy workbench if you run low." },
            { "player_die", "Die 7 times; you just wake up at home, so the dungeon is the easy place." },
        };

        static readonly string[][] Families =
        {
            new[] { "bury_50_bodies" }, new[] { "first_slice_10" },
            new[] { "tech_r", "tech_r2" }, new[] { "tech_g", "tech_g2" }, new[] { "tech_b", "tech_b2" },
            new[] { "cook_1", "cook_2", "cook_3" }, new[] { "craft_alch_1", "craft_alch_2", "craft_alch_3" },
            new[] { "fish_1", "fish_2", "fish_3" }, new[] { "fish_200" }, new[] { "eat_healpots" }, new[] { "player_die" },
        };

        static readonly AccessTools.FieldRef<AchievementsSystem, List<string>> AchDone = AccessTools.FieldRefAccess<AchievementsSystem, List<string>>("_completed_fully");
        static readonly AccessTools.FieldRef<AchievementsSystem, List<string>> AchStarted = AccessTools.FieldRefAccess<AchievementsSystem, List<string>>("_completed");
        static readonly AccessTools.FieldRef<AchievementsSystem, List<int>> AchCounts = AccessTools.FieldRefAccess<AchievementsSystem, List<int>>("_completed_n");
        static readonly Dictionary<string, string> _names = new Dictionary<string, string>(), _descs = new Dictionary<string, string>();
        static bool _checked;

        public static string Name(string id) { Load(id); return _names[id]; }
        public static string Desc(string id) { Load(id); return _descs[id]; }

        static void Load(string id)
        {
            if (_names.ContainsKey(id)) return;
            string n = null, d = null;
            try
            {
                if (SteamManager.Initialized)
                {
                    n = Steamworks.SteamUserStats.GetAchievementDisplayAttribute(id, "name");
                    d = Steamworks.SteamUserStats.GetAchievementDisplayAttribute(id, "desc");
                }
            }
            catch { }
            _names[id] = string.IsNullOrEmpty(n) ? Text.Humanize(id) : n.Trim();
            _descs[id] = d?.Trim() ?? "";
        }

        class AchState { public bool Done; public int Have, Want; }

        public static void Build(Snapshot s)
        {
            var save = MainGame.me.save;
            var sys = save.achievements;
            var done = (sys != null ? AchDone(sys) : null) ?? new List<string>();
            var started = (sys != null ? AchStarted(sys) : null) ?? new List<string>();
            var counts = (sys != null ? AchCounts(sys) : null) ?? new List<int>();
            var st = new Dictionary<string, AchState>();
            foreach (var a in GameBalance.me.achievements_data)
            {
                if (a == null) continue;
                int i = started.IndexOf(a.id);
                int want = Math.Max(1, a.counter);
                bool d = done.Contains(a.id);
                st[a.id] = new AchState { Done = d, Want = want, Have = d ? want : (i >= 0 && i < counts.Count ? Math.Min(want, counts[i]) : 0) };
            }
            if (!_checked)
            {
                _checked = true;
                var known = new HashSet<string>(Chains.SelectMany(c => c.Steps).SelectMany(x => x.Ach).Concat(Counters.Keys));
                var missing = st.Keys.Where(k => !known.Contains(k)).ToList();
                if (missing.Count > 0) Plugin.Log.LogWarning("Achievements not on the route: " + string.Join(", ", missing));
            }
            Func<string, bool> isDone = id => st.TryGetValue(id, out var x) && x.Done;

            var npcTasks = s.Quests.Where(q => q.Kind == EntryKind.NpcTask).ToDictionary(q => q.Id, q => q);
            var playerTasks = npcTasks.TryGetValue("npc_player", out var pt) ? pt : null;

            // ---- route steps ----
            var nextCandidates = new List<(Entry e, int rank, bool active, bool last)>();
            int chainRank = 0;
            foreach (var c in Chains)
            {
                bool firstOpen = true;
                foreach (var step in c.Steps)
                {
                    var ach = step.Ach.Where(st.ContainsKey).ToArray();
                    int doneN = ach.Count(isDone);
                    bool stepDone = ach.Length > 0 && doneN == ach.Length;
                    var e = new Entry
                    {
                        Id = "r_" + step.Id,
                        Kind = EntryKind.Achievement,
                        Title = step.Title,
                        Tag = "Achv",
                        From = c.Name + (c.Dlc == Base ? "" : " (" + c.Dlc + ")"),
                        Badge = stepDone ? "done" : doneN + "/" + ach.Length,
                        Progress = ach.Length == 0 ? -1f : doneN / (float)ach.Length,
                        Reward = string.Join(", ", ach.Select(Name)),
                        Why = step.Warn != null ? "Heads up: " + step.Warn : "",
                    };
                    foreach (var line in (step.How ?? "").Split('|').Where(l => l.Trim().Length > 0))
                        e.Steps.Add(new Step(line.Trim(), stepDone));
                    foreach (var id in ach)
                    {
                        var a = st[id];
                        var label = "Achievement: " + Name(id) + (a.Want > 1 ? " (" + a.Have + "/" + a.Want + ")" : "");
                        e.Steps.Add(new Step(label, a.Done) { Detail = a.Done ? null : Desc(id) });
                    }
                    // the game's own open tasks for this step's NPCs
                    bool active = false;
                    string target = null;
                    foreach (var npc in step.Npcs)
                    {
                        if (!npcTasks.TryGetValue("npc_" + npc, out var q)) continue;
                        foreach (var t in q.Steps.Where(x => !x.Done))
                        {
                            active = true;
                            target = target ?? t.NpcId ?? npc;
                            e.Steps.Add(new Step(q.Title + ": " + t.Text, false) { Detail = t.Detail, NpcId = t.NpcId ?? npc, DueDay = t.DueDay });
                            if (t.DueDay >= 0 && (e.DueDay < 0 || t.DueDay < e.DueDay)) e.DueDay = t.DueDay;
                        }
                    }
                    foreach (var h in s.Heard.Where(h => !string.IsNullOrEmpty(h.TargetObjId) && step.Npcs.Contains(h.TargetObjId)))
                        e.Steps.Add(new Step("Heard: " + h.Title + " (" + h.Badge + ")", false) { Detail = h.Why, DueDay = h.DueDay });
                    e.TargetObjId = target ?? step.Npcs.FirstOrDefault();
                    e.Urgent = !stepDone && e.DueDay >= 0 && e.DueDay <= s.Day;

                    var firstTodo = e.Steps.FirstOrDefault(x => !x.Done && x.Text.StartsWith("Achievement: ")) ;
                    var liveTodo = e.Steps.FirstOrDefault(x => !x.Done && x.NpcId != null);
                    e.Sub = stepDone ? "Done" : Text.Short((liveTodo ?? firstTodo)?.Text ?? c.Name, 70);
                    if (!stepDone && e.DueDay >= 0) e.Sub = Text.Short(e.Sub, 52) + " · " + Week.RelDays(e.DueDay, s.Day);

                    s.Route.Add(e);
                    if (!stepDone && firstOpen)
                    {
                        firstOpen = false;
                        nextCandidates.Add((e, chainRank, active, c.Last));
                    }
                }
                chainRank++;
            }

            // ---- do next: the first open step of each chain; ones the game already has tasks for come first ----
            bool onlyLeft = nextCandidates.All(x => x.last);
            s.DoNext = nextCandidates
                .Where(x => onlyLeft || !x.last)
                .OrderByDescending(x => x.e.Urgent)
                .ThenByDescending(x => x.active)
                .ThenBy(x => x.rank)
                .Take(6)
                .Select(x =>
                {
                    x.e.Score = 100 - x.rank;
                    if (x.e.Why.Length == 0)
                        x.e.Why = x.active ? "The game has open tasks for this right now, so it's the quickest progress." : "Next on the route for " + x.e.From + ".";
                    return x.e;
                })
                .ToList();
            // your own story goals (Gerry, the portal) are always relevant
            if (playerTasks != null && playerTasks.Steps.Any(x => !x.Done))
            {
                var g = playerTasks;
                g.Why = "Main story goals the game has given you.";
                s.DoNext.Insert(Math.Min(2, s.DoNext.Count), g);
            }

            // ---- ongoing counters ----
            foreach (var fam in Families)
            {
                var id = fam.FirstOrDefault(x => st.ContainsKey(x) && !st[x].Done); // only the next tier of each family
                if (id == null) continue;
                var a = st[id];
                var hint = Counters[id];
                s.Ongoing.Add(new Entry
                {
                    Id = "c_" + id,
                    Kind = EntryKind.Achievement,
                    Tag = "Achv",
                    Title = Name(id),
                    Sub = hint,
                    Badge = a.Have + "/" + a.Want,
                    Progress = a.Have / (float)a.Want,
                    From = "Runs alongside the route",
                    Why = Desc(id),
                    Reward = Name(id),
                    Steps = new[] { new Step(hint, false), new Step("Progress: " + a.Have + " of " + a.Want, false) }.Concat(Collections.For(id)).ToList(),
                    Needs = { new Need { Item = "Count", Have = a.Have, Want = a.Want } },
                    NoWalk = true,
                });
            }
            s.Ongoing = s.Ongoing.OrderByDescending(e => e.Progress).ToList();
            // research you can do now keeps the story moving
            foreach (var r in s.Research.Where(r => r.Needs.All(n => n.Ok)).Take(3))
            {
                r.Why = "Research unlocks the buildings and recipes the route needs. " + r.Reward;
                s.Ongoing.Add(r);
            }

            // ---- every achievement ----
            foreach (var c in Chains)
                foreach (var step in c.Steps)
                    foreach (var id in step.Ach.Where(st.ContainsKey))
                        s.AllAch.Add(AchEntry(id, st[id].Done, st[id].Have, st[id].Want, c.Name + (c.Dlc == Base ? "" : " (" + c.Dlc + ")"), "Route step: " + step.Title));
            foreach (var id in Counters.Keys.Where(st.ContainsKey))
                s.AllAch.Add(AchEntry(id, st[id].Done, st[id].Have, st[id].Want, "Runs alongside the route", Counters[id]));
            s.AllAch = s.AllAch.OrderBy(e => e.Badge == "done").ToList();
        }

        static Entry AchEntry(string id, bool done, int have, int want, string from, string how) => new Entry
        {
            Id = "a_" + id,
            Kind = EntryKind.Achievement,
            Tag = "Achv",
            Title = Name(id),
            Sub = Desc(id),
            Badge = done ? "done" : (want > 1 ? have + "/" + want : "to do"),
            Progress = done ? 1f : have / (float)want,
            From = from,
            Why = Desc(id),
            Steps = { new Step(how, done) },
            NoWalk = true,
        };
    }
}
