using System.Collections.Generic;

namespace GKQuestHelper
{
    /// <summary>
    /// The step-by-step achievement guide. Goals are in the recommended order. A step only reaches your queue once you can
    /// do it: the task it finishes has been given to you (see Walkthrough.AvailOf), and its day has come.
    /// "how" expands into research / build / gather / craft lines from the game's own recipes (see Howto).
    /// "@live:npc" shows that NPC's current task from the game itself.
    /// Sources: the game's task texts, recipes and research tree, the "100% Achievements Guide (+ DLCs)" Steam guide,
    /// and the Stranger Sins / Better Save Soul achievement guides on steamah.com and gamepretty.com.
    /// </summary>
    public static class AchievementRoute
    {
        const string Base = null, SS = "Stranger Sins", GC = "Game of Crone", BSS = "Better Save Soul";

        static GStep St(string text, string done, string target = null, string where = null, string detail = null, int sin = 0, string how = null, string avail = null, bool night = false, string wait = null)
            => new GStep { Text = text, Done = done, Target = target, Where = where, Detail = detail, Sin = sin, How = how, Avail = avail, Night = night, WaitText = wait };

        static Goal G(string id, string title, string chain, string dlc, string[] ach, string unlock, string hint, string warn, params GStep[] steps)
            => new Goal { Id = id, Title = title, Chain = chain, Dlc = dlc, Ach = ach ?? new string[0], Unlock = unlock, UnlockHint = hint, Warn = warn, Steps = steps };

        /// <summary>One of Gerry's artifacts: how to get it, then handing it in once he has had the one before.</summary>
        static Goal Art(int n, string key, string prevKey, string name, string prevName, string ach, string unlock, string handTask, params GStep[] steps)
        {
            string given = "craft:insert_tr_" + key;
            foreach (var s in steps) s.Done += " | " + given;
            var hand = St("Give Gerry " + name + " in your tavern's cellar", (handTask != null ? "task:" + handTask + " | " : "") + given, "tavern_skull", "Your tavern cellar, by the time machine",
                "The time machine shows a scene, then you get it back for the Cabinet with artifacts.", avail: "craft:insert_tr_" + prevKey,
                wait: "Keep it safe: Gerry takes the artifacts in a fixed order and wants " + prevName + " first");
            var all = new List<GStep>(steps) { hand };
            var g = G("ss_art_" + key, "Artifact " + n + " of 17: " + char.ToUpper(name.Replace("the ", "")[0]) + name.Replace("the ", "").Substring(1), "Gerry's artifacts", SS,
                ach == null ? null : A(ach), unlock, "after Gerry has had " + prevName, null, all.ToArray());
            g.Purpose = "One of the 17 artifacts for Gerry's time machine. The full set earns the rest of its scene achievements.";
            return g;
        }

        static string[] A(params string[] x) => x;

        // places (object ids from the world)
        const string DeadHorse = "Tavern", RoyalBox = "npc_royal_box", ChurchDoor = "church_0", Morgue = "morgue_1", Gerry = "crafting_skull_3",
            WitchHill = "witch_pylon", ChurchDesk = "church_builddesk", ChurchBench = "table_book_constr", GraveDesk = "graveyard_builddesk", Kitchen = "cooking_table",
            Garden = "garden_builddesk", Workbench = "mf_workbench_1", MyTavern = "players_tavern_builddesk",
            TimeMachine = "tag:tavern_time_machine", Camp = "refugee_builddesk", SoulsRoom = "souls_builddesk", DarkDesk = "sacrifice_builddesk",
            Dungeon = "dungeon_enter", Mill = "mill_broken_obj", SeaFishing = "sea_fishing_spot", Portal = "portal_marble", Desk = "desk";

        public static readonly List<Goal> Goals = new List<Goal>
        {
            // ---------------- quick wins ----------------
            G("first_days", "Your first days", "Getting started", Base, A("bury_1_body", "first_slice", "fix_garden", "fix_bridge", "meet_bishop", "meet_merch", "meet_inq", "meet_astro", "meet_snake", "astro_skull", "bury_10_bodies"), null, null, null,
                St("Bury your first body in a prepared grave", "ach:bury_1_body", GraveDesk, "Graveyard"),
                St("Cut a slice of flesh from a body on the morgue table", "ach:first_slice", Morgue, "Morgue"),
                St("Repair the garden next to your house", "ach:fix_garden", Garden),
                St("Repair the stone bridge", "ach:fix_bridge", "bridge_stn_broken|bridge_stn_repaired"),
                St("Take a skull from a body and give it to the Astrologer", "task:astrologer_skull | ach:astro_skull", "npc:npc_astrologer", "Lighthouse", how: "item:skull x1", avail: "true"),
                St("Bury 10 bodies", "ach:bury_10_bodies", GraveDesk, "Graveyard")),

            G("meet_charm", "Meet Ms Charm", "Getting started", Base, A("meet_actress"), "zone:tavern", "after you first visit the Dead Horse tavern", null,
                St("Talk to Ms Charm at the Dead Horse tavern in the Village", "ach:meet_actress", "npc:npc_actress", "Dead Horse tavern")),

            G("fishstick", "Tastes like home", "Food", Base, A("eat_fishstick"), "zone:tavern", "after you first visit the Dead Horse tavern", null,
                St("Buy Fish nuggets from Horadric at the Dead Horse tavern", "item:meal:nuggets_fish>=1 | ach:eat_fishstick", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Eat them (right-click in your bag)", "ach:eat_fishstick")),

            // ---------------- Better Save Soul ----------------
            G("bss_room", "Euric's room", "Euric", BSS, A("dlc_souls_s_s_1", "dlc_souls_s_s_4_3", "dlc_souls_s_s_6a", "dlc_souls_s_s_6b_2"), "ach:dlc_souls_s_s_1", "when the Donkey delivers two bodies at once", null,
                St("Clean Gerry with a mug of beer and some river sand to get the old key", "task:dlc_souls_s2 | ach:dlc_souls_s_s_4_3", Gerry, "Morgue", how: "item:cup_beer x1; item:sand_river x1"),
                St("Open the hidden room in the morgue with the key", "ach:dlc_souls_s_s_4_3", SoulsRoom, "Morgue, hidden room"),
                St("Repair the three strange machines in the souls room: soul extractor, soul healer and soul portal", "task:dlc_souls_s4", "soul_extractor_broken|soul_healer_broken|soul_portal_broken", "Souls room",
                    how: "[obj:soul_extractor_broken] craft:fix_soul_extractor_broken; [obj:soul_healer_broken] craft:fix_soul_healer_broken; [obj:soul_portal_broken] craft:fix_soul_portal_broken"),
                St("Bring Smiler a Berry pie so he'll talk", "task:dlc_souls_s4_4 | task:dlc_souls_s4_3", "npc:npc_smiler", "Souls room", how: "item:dessert:pie_1 x1"),
                St("Bring Euric a bottle of oil", "task:dlc_souls_s6", "npc:npc_euric", "Souls room"),
                St("Repair everything in Euric's room: woodbox, table, side rack, old carpet and old bed", "ach:dlc_souls_s_s_6a", "eurics_room_table_broken", "Euric's room",
                    how: "[obj:eurics_room_woodbox_abandoned] craft:fix_eurics_room_woodbox_abandoned; [obj:eurics_room_table_broken] craft:fix_eurics_room_table_broken; [obj:eurics_room_side_rack_destroyed] craft:fix_eurics_room_side_rack_destroyed; [obj:eurics_room_carpet_destroyed] craft:fix_eurics_room_carpet_destroyed; [obj:eurics_room_old_bed] craft:fix_eurics_room_old_bed"),
                St("Take the stained glass window to the church with Euric", "ach:dlc_souls_s_s_6b_2", ChurchDoor, "Church")),

            // ---------------- Game of Crone: the camp ----------------
            G("gc_guest", "An unexpected guest", "The refugee camp", GC, A("dlc_refugees_s1"), "met:npc_bishop", "after the church is unlocked", null,
                St("Wake up at home after unlocking the church: Marquis Teodoro Jr. is waiting", "ach:dlc_refugees_s1", "house_1", "Your house")),

            G("gc_camp1", "Camp", "The refugee camp", GC, A("dlc_refugees_city_1_fin"), "ach:dlc_refugees_s1", "when Marquis Teodoro Jr. shows up at your house", null,
                St("Build a well at the refugee camp (use the camp's build desk)", "task:dlc_refugees_city_1_1_well", Camp, "Refugee camp"),
                St("Build a tent", "task:dlc_refugees_city_1_1_tent", Camp, "Refugee camp"),
                St("Build a garden", "task:dlc_refugees_city_1_2_garden", Camp, "Refugee camp"),
                St("Build one more tent", "task:dlc_refugees_city_1_2_tent", Camp, "Refugee camp"),
                St("Reach 7 people in the camp (new refugees arrive as you build)", "task:dlc_refugees_city_1_3_7ref", Camp, "Refugee camp"),
                St("Build an automatic well", "ach:dlc_refugees_city_1_fin", Camp, "Refugee camp", avail: "task:dlc_refugees_city_1_3_7ref")),

            // ---------------- Stranger Sins ----------------
            G("ss_land", "Landlord", "Your own tavern", SS, A("dlc_stories_buy_land"), "taskseen:dlc_stories_goal_soil_piles", "Gerry asks you to find a box of cognac", null,
                St("Dig up the cognac keg: the mound just north of Dig's barrel, between the Village and the Lighthouse (shovel)", "task:dlc_stories_goal_soil_piles", "pile_on_ground_custom", "Between the Village and the Lighthouse"),
                St("Talk to Gerry about the machine you found", "task:dlc_stories_goal_about_machine", Gerry, "Morgue"),
                St("Ask Horadric about buying land", "task:dlc_stories_goal_land_horadric", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Talk to Dig about the land purchase", "task:dlc_stories_goal_dig_land", "npc:npc_dig"),
                St("Go back to Horadric and buy the land (30 silver)", "ach:dlc_stories_buy_land", "npc:npc_tavern owner", "Dead Horse tavern", avail: "task:dlc_stories_goal_dig_land")),

            G("ss_tavern", "Talking Skull", "Your own tavern", SS, A("dlc_stories_build_tavern"), "ach:dlc_stories_buy_land", "after you buy the land", null,
                St("Hire Cory to build the tavern", "task:dlc_stories_goal_hite_cory", "npc:npc_engineer"),
                St("Bring Cory 12 simple iron parts", "task:dlc_stories_goal_cory_iron", "npc:npc_engineer", how: "item:detail_1 x12"),
                St("Bring Cory 12 wooden planks", "task:dlc_stories_goal_cory_planks", "npc:npc_engineer", how: "item:wooden_plank x12"),
                St("Bring Cory 12 nails", "task:dlc_stories_goal_cory_nails", "npc:npc_engineer", how: "item:nails x12"),
                St("Bring Cory 50 silver", "task:dlc_stories_goal_10g_cory", "npc:npc_engineer"),
                St("Talk to Cory the next day, then sleep: the tavern is built when you wake", "ach:dlc_stories_build_tavern", "npc:npc_engineer", avail: "task:dlc_stories_goal_10g_cory")),

            G("ss_barman", "Employee of the month", "Your own tavern", SS, A("dlc_stories_barman"), "ach:dlc_stories_build_tavern", "after the tavern is built", null,
                St("Make the Barman doll", "item:bartender_doll>=1 | ach:dlc_stories_barman", Workbench, "Your yard", how: "item:bartender_doll x1"),
                St("Take it to Yorick behind the bar of your tavern", "ach:dlc_stories_barman", MyTavern, "The Talking Skull")),

            G("ss_time", "Forward to the past", "Your own tavern", SS, A("dlc_stories_cut_scene_1"), "ach:dlc_stories_build_tavern", "after the tavern is built", null,
                St("Get the Statuette of the Ancient God from Horadric", "item:tr_red_eye>=1 | task:dlc_stories_statuette_ag | ach:dlc_stories_cut_scene_1", "npc:npc_tavern owner", "Dead Horse tavern", avail: "true"),
                St("Put the statuette into the time machine in your tavern's cellar", "ach:dlc_stories_cut_scene_1", TimeMachine, "Your tavern cellar")),

            // ---------------- the Merchant ----------------
            G("veggies", "Graveyard Veggies", "The Merchant", Base, A("merch_deal"), "met:npc_merchant", "after you meet the Merchant", null,
                St("Cure the Merchant's curse: ask Clotho in the swamp for the cure, make it and bring it to him", "task:merchant_curse", "npc:npc_witch", "Clotho, swamp"),
                St("Help the Merchant make peace (his 'Make nice' task)", "task:merchant_get_along", "npc:npc_merchant"),
                St("Bring the Merchant 5 gold-star Dinners", "task:merchant_dinner", "npc:npc_merchant", null, "A gold-star Burger in the Dinner gives about a 97% chance of a gold-star Dinner.",
                    how: "item:dinner:3 x5"),
                St("Buy a Trade License (50 silver) at the Royal Services box left of the church", "item:merchant_traide_license>=1 | task:merchant_trade", RoyalBox, "Royal Services box", "You need Rightful Citizen status (3 silver) first.",
                    avail: "taskseen:merchant_trade"),
                St("Give the Trade License to the Merchant", "ach:merch_deal", "npc:npc_merchant", avail: "taskseen:merchant_trade")),

            G("dinner", "Dream dinner", "Food", Base, A("cook_golddinner"), "craft:dinner", "once you can cook dinners (research)", null,
                St("Unlock Cake: bring Dig 5 honey pots", "task:dig_honey | craft:pie", "npc:npc_dig", null, how: "item:honey x5", avail: "taskseen:dig_honey | craft:pie"),
                St("Cook a gold-star Burger", "item:meal:burger:3>=1 | ach:cook_golddinner", Kitchen, "Your kitchen", "Gold-star ingredients (gold-star onions, baked meat from good flesh) give a gold-star burger.", how: "item:meal:burger:3 x1"),
                St("Get Onion rings and a Cake", "item:snack:onion_ring>=1 & item:dessert:pie>=1 | ach:cook_golddinner", Kitchen, "Your kitchen", how: "item:snack:onion_ring x1; item:dessert:pie x1"),
                St("Cook a Dinner from the Burger, Onion rings and Cake", "ach:cook_golddinner", Kitchen, "Your kitchen")),

            G("fame", "On every shelf", "The Merchant", Base, A("merch_5_fame"), "ach:merch_deal", "after Graveyard Veggies", null,
                St("Discuss strategy with the Merchant", "task:merchant_strategy", "npc:npc_merchant"),
                St("Print 50 Flyers", "item:flyer:flyer_bad>=50 | task:merchant_marketing", "mf_printing_press_2|mf_printing_press|desk", "Printing press", "Each 10 Flyers handed in at the Trade Office table = 1 Fame.", how: "item:flyer:flyer_bad x50", avail: "task:merchant_strategy"),
                St("Raise the company's marketing to 3 (hand Flyers in at the Trade Office table)", "task:merchant_marketing", "npc:npc_merchant"),
                St("Bring Ms Charm a piece of gold jewelry for the company's advertising", "phrase:@merchant_actress | task:merchant_support", "npc:npc_actress", "Dead Horse tavern", "Ask 'Have you ever done any marketing?' first, then 'Here's some jewelry.'", how: "item:bijouterie_gold x1", avail: "phrase:@actress_marketing"),
                St("Tell the Merchant you have Ms Charm's support", "task:merchant_support", "npc:npc_merchant"),
                St("Sell 7 crates through the company", "task:merchant_sales", "npc:npc_merchant"),
                St("Keep handing in Flyers until the company has 5 Fame", "ach:merch_5_fame", "npc:npc_merchant", how: "item:flyer:flyer_bad x50", avail: "task:merchant_marketing")),

            // ---------------- the Bishop ----------------
            G("church1", "His house", "The Bishop", Base, A("church_up_1"), "met:npc_bishop", "after you meet the Bishop", "You can't preach in the upgraded church without Rightful Citizen papers.",
                St("Raise graveyard quality to 5 white skulls", "zoneq:graveyard>=5 | task:bishop_5_qual | task:bishop_5_qual_tut | ach:church_up_1", GraveDesk, "Graveyard", avail: "true"),
                St("Tell the Bishop the graveyard is ready", "task:bishop_5_qual | task:bishop_5_qual_tut | ach:church_up_1", "npc:npc_bishop", "Church"),
                St("Raise graveyard quality to 30 white skulls", "zoneq:graveyard>=30 | task:bishop_30_qual | ach:church_up_1", GraveDesk, "Graveyard", "Stone or marble headstones and fences on every grave; fix worn ones.", avail: "taskseen:bishop_30_qual"),
                St("Tell the Bishop the graveyard is ready", "task:bishop_30_qual | ach:church_up_1", "npc:npc_bishop", "Church"),
                St("Raise church quality to 20 crosses", "zoneq:church>=20 | task:bishop_20_qual | ach:church_up_1", ChurchDesk, "Church", "Benches, candelabras and a praying stand from the church build desk.", how: "build:church_bench; build:candelabrum_1", avail: "taskseen:bishop_20_qual"),
                St("Tell the Bishop the church is ready", "task:bishop_20_qual | ach:church_up_1", "npc:npc_bishop", "Church"),
                St("Get the Building permission from the Royal Services box", "item:building_permission>=1 | task:bishop_building_permission | ach:church_up_1", RoyalBox, "Royal Services box", avail: "taskseen:bishop_building_permission"),
                St("Give the Building permission to the Bishop", "ach:church_up_1", "npc:npc_bishop", "Church", avail: "taskseen:bishop_building_permission")),

            G("church2", "His mansion", "The Bishop", Base, A("church_up_2"), "ach:church_up_1", "after the first church upgrade", null,
                St("Get Rightful Citizen papers from the Royal Services box", "task:bishop_rcitezen | item:rightful_citizen_paper>=1", RoyalBox, "Royal Services box"),
                St("Make 3 gold-star Marble Statues (carved pieces of marble)", "item:marble_plate_3:3>=3 | task:bishop_statue | ach:church_up_2", "mf_hammer_1", "Stone cutter II",
                    how: "item:marble_plate_3:3 x3", avail: "taskseen:bishop_statue"),
                St("Give them to the Bishop", "ach:church_up_2", "npc:npc_bishop", "Church", avail: "taskseen:bishop_statue")),

            G("marble", "Marble", "Building", Base, A("marble"), "tech:Marble Quarrying | tech:Stone carving", "research Stone carving", null,
                St("Research Marble Quarrying", "tech:Marble Quarrying | ach:marble", null, null, how: "tech:Marble Quarrying"),
                St("Build the regular Marble quarry on the marble deposits, west of the stone workyard", "ach:marble", "steep_marble", "Quarry", "The zombie marble quarry doesn't count.",
                    how: "craft:build_marble_quarry")),

            G("fence", "Stone fence", "Building", Base, A("stone_fence"), "taskseen:inq_get_perm | ach:stone_fence", "the Inquisitor offers to open the west side of the graveyard", null,
                St("Get the Inquisitor's permission to open the west side of the graveyard", "task:inq_get_perm | ach:stone_fence", "npc:npc_inquisitor", "Witch Hill"),
                St("Fix the graveyard fence", "onetime:graveyard_builddesk::graveyard_fence_2_upgr | ach:stone_fence", GraveDesk, "Graveyard", how: "craft:graveyard_builddesk::graveyard_fence_2_upgr"),
                St("Build the stone fence all the way round", "ach:stone_fence", GraveDesk, "Graveyard", how: "craft:graveyard_builddesk::graveyard_fence_3_upgr")),

            // ---------------- the Inquisitor ----------------
            G("witchhill", "Night watch", "The Inquisitor", Base, A("witch_hill"), "taskseen:inquisitor_talk", "the Inquisitor asks to meet you", null,
                St("Meet the Inquisitor on Witch Hill", "task:inquisitor_talk", "npc:npc_inquisitor", "Witch Hill"),
                St("Make 10 silver-star wines for the guards", "item:bottle_red_vine:2>=10 | task:inquisitor_wine | ach:witch_hill", "vineyard_builddesk", "Vineyard, west of Witch Hill", "Grapes grown with Quality fertilizer make better wine.",
                    how: "item:bottle_red_vine:2 x10", avail: "taskseen:inquisitor_wine"),
                St("Give the wine to the Inquisitor", "task:inquisitor_wine | ach:witch_hill", "npc:npc_inquisitor", "Witch Hill"),
                St("Walk up to the portal on Witch Hill: guards send you away", "taskseen:inquisitor_guards | ach:witch_hill", Portal, "Witch Hill", avail: "true"),
                St("Ask the Inquisitor to call the portal guards off", "task:inquisitor_guards | ach:witch_hill", "npc:npc_inquisitor", "Witch Hill", "First 'What are the portal guards for?', then 'I can prove I'm loyal.' (relationship 60).")),

            G("winemaker", "Winemaker", "Food", Base, A("craft_gold_wine"), "tech:Winemaking", "research Winemaking", null,
                St("Grow grapes at the vineyard west of Witch Hill with Quality fertilizer", "item:fruit:grapes_crop:3>=30 | ach:craft_gold_wine", "vineyard_builddesk", "Vineyard, west of Witch Hill", "Gold-star grapes make gold-star wine most often."),
                St("Make red wine until a bottle comes out gold-star", "ach:craft_gold_wine", "mf_barrel_mid|vineyard_builddesk", "Wine making barrel", how: "item:bottle_red_vine:3 x1")),

            G("burgers", "Not a hot dog", "The Inquisitor", Base, A("burger_seller"), "taskseen:inquisitor_tent | ach:burger_seller", "the Inquisitor asks for a snack tent", null,
                St("Build the Buffet tent on Witch Hill", "task:inquisitor_tent | ach:burger_seller", WitchHill, "Witch Hill", how: "craft:place_tent_and_stall"),
                St("Serve 10 gold-star Beers and 5 gold-star Burgers at the Buffet", "param:vendor_stall/beer_active>=1 & param:vendor_stall/burgers_active>=1 | ach:burger_seller", "vendor_stall", "Buffet, Witch Hill",
                    "Only gold-star ones are accepted. Onion seeds from the Farmer, hops seeds from the Miller; hops only grow at the vineyard.",
                    how: "[!param:vendor_stall/beer_active>=1] item:cup_beer:3 x10; [!param:vendor_stall/burgers_active>=1] item:meal:burger:3 x5", avail: "task:inquisitor_tent"),
                St("Tell the Inquisitor 'Everything is ready for the next burning.'", "ach:burger_seller", "npc:npc_inquisitor", "Witch Hill",
                    "This burning also starts the wait for his next story step, which Snake's Dark Heart depends on.", sin: 2)),

            // the week counter lives on the Inquisitor: 1 at the first burning with food, +1 each visit, and at 4 he brings up the dark organs
            G("darkorgans", "Match 3", "The Inquisitor", Base, A("all_darkparts"), "ach:burger_seller | taskseen:inquisitor_evidence | ach:all_darkparts", "after the burning with beer and burgers", null,
                St("Hear the Inquisitor out about the dark magic", "taskseen:inquisitor_evidence | ach:all_darkparts", "npc:npc_inquisitor", "Witch Hill",
                    "He asks for three dark organs and teaches you to take them out of corpses.", avail: "param:npc_inquisitor/do_count_weeks_after_first_tasty>=4", wait: "The Inquisitor brings this up {weeks}"),
                St("Harvest three dark organs from corpses on the morgue table", "task:inquisitor_evidence | ach:all_darkparts", Morgue, "Morgue", "A Dark Heart, a Dark Brain and a Dark Intestine. They show as black body parts. Snake needs a Dark Heart too."),
                St("Give them to the Inquisitor", "ach:all_darkparts", "npc:npc_inquisitor", "Witch Hill")),

            G("betray", "He trusted you...", "The Inquisitor", Base, A("betray_gerry"), "ach:all_darkparts", "after you give the Inquisitor the dark organs",
                "Missable: he asks once, and only the answer about Gerry earns this. The guide keeps a copy of your save from before he asks, as an extra slot in the load menu.",
                St("A week after the dark organs the Inquisitor asks for more evidence: answer 'I could bring you a talking skull. His name is Gerry.'", "ach:betray_gerry", "npc:npc_inquisitor", "Witch Hill",
                    "Don't pick the cult shrine or 'I wouldn't know anything': the question doesn't come back. Nothing happens to Gerry.")),

            // ---------------- Snake ----------------
            // His order, from his own dialogue: key and gate -> Bucket of Blood + Bloody Nails -> the ritual that summons a chicken
            // -> the real Necronomicon -> decorate the dark temple -> the Damask Sword ritual -> the vampire hunter -> golden apple,
            // dark heart -> father. He's at the gate in the Church Cellar every Day of Envy (actress_2b_1a_6_1).
            G("chicken", "Summon a chicken", "Snake", Base, A("summon_snake"), "taskseen:snake_key | ach:summon_snake", "Ms Charm sends you to Snake with her Fake Coins", null,
                St("Make the Key from Snake's Instructions and open the metal gate with him", "task:snake_key | ach:summon_snake", "npc:npc_cultist", "Church Cellar",
                    "Snake waits at the gate in the Church Cellar every Day of Envy. Give him the Key there and he lets you into the dungeon."),
                St("Get a Bucket of Blood and 5 Bloody Nails from the dungeon", "item:pail_blood>=1 & item:nails_bloody>=5 | ach:summon_snake", Dungeon, "Dungeon, behind the gate in the Church Cellar",
                    "The dungeon is open any day. Bloody Nails drop from the Iron Maidens on its first levels; a Bucket of Blood is in the chest on level 5, or make one. Take a sword and food.",
                    how: "item:pail_blood x1; item:nails_bloody x5", avail: "taskseen:snake_blood"),
                St("Give Snake the Bucket and the Nails and watch his ritual", "ach:summon_snake", "npc:npc_cultist", "Church Cellar",
                    "In his dialogue: 'Give the Bucket of Blood' and 'Give the Bloody Nails'. Once both are in, he starts the ritual and a chicken appears.", avail: "taskseen:snake_blood")),

            G("dungeon", "Dungeon depths", "The dungeon", Base, A("dungeon_1", "dungeon_2", "dungeon_3"), "task:snake_key | ach:dungeon_1", "Snake opens the dungeon gate with you", null,
                St("Clear dungeon level 5", "ach:dungeon_1", Dungeon, "Dungeon"),
                St("Get a strong sword: the Damask sword, from Koukol at the Mountain Fort at night (150 silver)", "item:sword_damask>=1 | item:sword_damask_gem>=1 | ach:dungeon_2", "npc:npc_hunchback", "Mountain Fort, at night", night: true),
                St("Clear dungeon level 10", "ach:dungeon_2", Dungeon, "Dungeon", "Level 11 stays blocked until you're further into Snake's quests."),
                St("Clear dungeon level 15 (grab the Golden Apple for Snake)", "ach:dungeon_3", Dungeon, "Dungeon", avail: "taskseen:snake_aple | ach:dungeon_2",
                    wait: "Level 11 opens later in Snake's story: keep doing his goals")),

            G("necro", "A book with funny pictures", "Snake", Base, A("necronomicon"), "ach:summon_snake | taskseen:snake_necronomicon | ach:necronomicon", "after Snake's chicken ritual he wants the real Necronomicon", null,
                St("Ask the Astrologer about the Necronomicon", "phrase:@light_keeper_book | item:necronomicon>=1 | ach:necronomicon", "npc:npc_astrologer", "Lighthouse",
                    "Use 'What about the Necronomicon?'. He took it from the University and gave it to his friend, the Lighthouse Keeper.",
                    avail: "phrase:@astrologer_necronamicon | phrase:@light_keeper_book | taskseen:snake_necronomicon"),
                St("Trade the Lighthouse Keeper a bunch of Maggots for the book", "item:necronomicon>=1 | ach:necronomicon", "npc:npc_light_keeper", "Lighthouse",
                    "Ask him 'About that book...': he trades it for Maggots. Maggots come out of the compost heap (rotting crop waste) and are sold as fishing bait.",
                    avail: "phrase:@light_keeper_book"),
                St("Give the Necronomicon to Snake", "ach:necronomicon", "npc:npc_cultist", "Church Cellar")),

            G("shrine", "Simple but stylish", "Snake", Base, A("decore_dtemple"), "taskseen:snake_help | taskseen:snake_stars | ach:decore_dtemple", "after you bring Snake the Necronomicon", null,
                St("Ask Snake how you can help with the ritual", "taskseen:snake_stars | ach:decore_dtemple", "npc:npc_cultist", "Church Cellar",
                    "He wants the dark temple as scary as his orphanage, no crosses, and two fountains of blood.", avail: "phrase:@snake_help | taskseen:snake_help"),
                St("Decorate the Dark Church until its score is 20", "zoneq:sacrifice>=20 | ach:decore_dtemple", DarkDesk, "Dark Church", "These pieces can't be removed once they're built.",
                    how: "shrine:20", avail: "taskseen:snake_stars"),
                St("Show Snake: tell him 'This place is scary.'", "ach:decore_dtemple", "npc:npc_cultist", "Church Cellar", avail: "taskseen:snake_stars")),

            G("father", "A father and a son", "Snake", Base, A("hidden_imyourfather"), "taskseen:snake_sword | ach:hidden_imyourfather", "after the dark temple is ready", null,
                St("Get a Damask Sword (Koukol at the Mountain Fort, at night, 150 silver) and show it to Snake", "task:snake_sword | ach:hidden_imyourfather", "npc:npc_hunchback", "Koukol, Mountain Fort at night", night: true),
                St("Return to the Dark Church", "task:snake_back | ach:hidden_imyourfather", "npc:npc_cultist"),
                St("Bring a Golden Apple from dungeon level 15", "task:snake_aple | ach:hidden_imyourfather", Dungeon),
                St("Get a Dark Heart from a corpse on the morgue table", "item:heart_dark>=1 | task:snake_dark | ach:hidden_imyourfather", Morgue, "Morgue", "Dark organs show as black body parts.",
                    avail: "taskseen:inquisitor_evidence", wait: "The Inquisitor teaches you this about three weeks after a burning with beer and burgers: do 'Not a hot dog' first"),
                St("Give Snake the Dark Heart and watch his ritual", "ach:hidden_imyourfather", "npc:npc_cultist", "Church Cellar",
                    "You get the Endless Notebook and the Eternal Burning Coal for the portal.", avail: "taskseen:snake_dark")),

            G("hunter", "Side quest", "Snake", Base, A("kill_witcher"), "taskseen:snake_trap | ach:kill_witcher", "after Snake's sword ritual, a vampire hunter comes for him", null,
                St("Bring a wooden plank to Snake's trap near Witch Hill and deal with the Vampire Hunter", "ach:kill_witcher", WitchHill, "Near Witch Hill", how: "item:wooden_plank x1")),

            // ---------------- the Astrologer ----------------
            G("book", "Best seller", "The Astrologer", Base, A("astro_book"), "taskseen:astrologer_diary | ach:astro_book", "the Astrologer asks about the old keeper's diary",
                "Never give him Research Obsidian instead of a book: it skips this achievement for good.",
                St("Collect the old keeper's Diary from the church cellar", "task:astrologer_diary", "cellar_builddesk", "Church cellar"),
                St("Get some Acid to read the second part of the Diary", "task:astrologer_acid", "alchemy_builddesk", "Alchemy room"),
                St("Ask the Astrologer where to find Restoration Tools", "phrase:@snake_instrument | task:astrologer_tools", "npc:npc_astrologer", "Lighthouse",
                    "Use 'About those Restoration Tools...'. The Inquisition destroyed them all; he sends you to Snake's black market.", avail: "taskseen:astrologer_tools"),
                St("Ask Snake for Restoration Tools", "phrase:@snake_instrument_ready | task:astrologer_tools", "npc:npc_cultist", "Church Cellar",
                    "He won't take money: he wants help with his own plans first ('quid pro quo').", avail: "phrase:@snake_instrument | phrase:@snake_instrument_ready"),
                St("Get the tools from Snake and give them to the Astrologer", "task:astrologer_tools", "npc:npc_cultist", "Church Cellar", avail: "phrase:@snake_instrument_ready",
                    wait: "Snake hands them over once you've helped him further: keep doing Snake's goals"),
                St("Write a silver-star book", "item:book:book_hard:2>=1 | task:astrologer_sbook", Desk, "Desk", "A better cover and chapter raise the quality. Save before binding.", how: "item:book:book_hard:2 x1", avail: "taskseen:astrologer_sbook", wait: "He asks for it when he plans the expedition: do 'Prodigal father' until Ms Charm needs his help"),
                St("Give the silver-star book to the Astrologer", "task:astrologer_sbook | ach:astro_book", "npc:npc_astrologer", "Lighthouse"),
                St("Write a gold-star book", "item:book:book_hard:3>=1 | task:astrologer_gbook | ach:astro_book", Desk, "Desk", "Gold-star hard cover + chapter. Save before binding: quality is a roll.", how: "item:book:book_hard:3 x1", avail: "task:astrologer_sbook | taskseen:astrologer_gbook"),
                St("Give the gold-star book to the Astrologer", "task:astrologer_gbook | ach:astro_book", "npc:npc_astrologer", "Lighthouse")),

            G("family", "Prodigal father", "The Astrologer", Base, A("hidden_act_astro"), "taskseen:astrologer_baron | ach:hidden_act_astro", "later in the Astrologer's story", null,
                St("Ask the Gypsy Baron about Esmeralda", "taskseen:baron_help | ach:hidden_act_astro", "npc:npc_gypsy", "Gypsy camp", avail: "taskseen:astrologer_baron"),
                St("Ask the Inquisitor to release the gypsy woman", "task:baron_help", "npc:npc_inquisitor", "Witch Hill"),
                St("Go back to the Gypsy Baron: 'So tell me about Esmeralda...'", "phrase:@astrologer_charm | task:astrologer_baron", "npc:npc_gypsy", "Gypsy camp", avail: "task:baron_help"),
                St("Tell the Astrologer about Esmeralda's child", "task:astrologer_baron", "npc:npc_astrologer", "Lighthouse", "Use 'About Esmeralda's child...'.", avail: "phrase:@astrologer_charm"),
                St("Ask Ms Charm about her father", "phrase:@astrologer_charm_no | task:astrologer_daghter", "npc:npc_actress", "Dead Horse tavern", "Use 'About your father...'.", avail: "phrase:@actress_father"),
                St("Tell the Astrologer how Ms Charm took it", "task:astrologer_daghter", "npc:npc_astrologer", "Lighthouse", "Use 'Tell him about Ms Charm.'", avail: "phrase:@astrologer_charm_no"),
                St("Tell the Astrologer that Ms Charm needs help", "task:astrologer_find_help | task:astrologer_help", "npc:npc_astrologer", "Lighthouse", avail: "phrase:@astrologer_charm_know",
                    wait: "Ms Charm asks for help once she has her song: do 'Ideal song' first"),
                St("Give the Astrologer a silver-star book", "task:astrologer_sbook | taskseen:astrologer_gbook | taskseen:astrologer_aristocrat | ach:hidden_act_astro", "npc:npc_astrologer", "Lighthouse",
                    "How to write it is in 'Best seller'.", avail: "taskseen:astrologer_sbook"),
                St("See the Astrologer again on the next Day of Sloth", "taskseen:astrologer_gbook | taskseen:astrologer_aristocrat | ach:hidden_act_astro", "npc:npc_astrologer", "Lighthouse",
                    "He'll ask for a gold-star book. Write it before you go ('Best seller') and you can hand it over on the same visit.", avail: "task:astrologer_sbook"),
                St("Give the Astrologer a gold-star book", "task:astrologer_gbook | taskseen:astrologer_aristocrat | ach:hidden_act_astro", "npc:npc_astrologer", "Lighthouse",
                    "How to write it is in 'Best seller'.", avail: "taskseen:astrologer_gbook"),
                St("See the Astrologer again on the next Day of Sloth", "taskseen:astrologer_aristocrat | ach:hidden_act_astro", "npc:npc_astrologer", "Lighthouse",
                    "He'll ask for Aristocrat Papers. If you bring them along you can show them on the same visit: they come from the Royal Services box, at 100 reputation.", avail: "task:astrologer_gbook"),
                St("Get Aristocrat Papers from the Royal Services box", "item:aristocrat_paper>=1 | task:astrologer_aristocrat | ach:hidden_act_astro", RoyalBox, "Royal Services box", "You need 100 reputation there.", avail: "taskseen:astrologer_aristocrat"),
                St("Show the Astrologer the papers: 'I have some Aristocrat Papers.'", "task:astrologer_aristocrat | ach:hidden_act_astro", "npc:npc_astrologer", "Lighthouse", "He gives them back.", avail: "taskseen:astrologer_aristocrat"),
                St("Tell the Astrologer 'Start the royal expedition.'", "task:actress_Vagner | ach:hidden_act_astro", "npc:npc_astrologer", "Lighthouse",
                    "Needs a relationship of 90 with him. You get the Necklace and the Golden Angle for the portal.", avail: "phrase:@astrologer_last_0")),

            // ---------------- Ms Charm and Vagner ----------------
            // Her order, from her dialogue: earn her trust -> Fake Coins to Snake -> ask Snake about her Necklace -> tell her what he said
            // -> she asks for perfume (actress_money_back). The Necklace itself only turns up at the end of the Astrologer's story.
            G("perfume", "Perfume", "Ms Charm", Base, A("parfume"), "taskseen:actress_faith | taskseen:actress_parfume | ach:parfume", "Ms Charm gives you her first task", null,
                St("Show Ms Charm you're worth talking to", "task:actress_faith | ach:parfume", "npc:npc_actress", "Dead Horse tavern"),
                St("Give Snake the Fake Coins, then go back to Ms Charm", "task:actress_money | ach:parfume", "npc:npc_cultist", "Church Cellar",
                    "Snake is at the gate in the Church Cellar every Day of Envy."),
                St("Ask Snake about her Necklace until he says where it is", "phrase:@actress_money_back | taskseen:actress_parfume | ach:parfume", "npc:npc_cultist", "Church Cellar",
                    "'About that necklace...', then 'I'm still wondering about that Necklace...'. He says the Lord Commander of the Mountain Fort bought it.",
                    avail: "phrase:@snake_nacklase_0 | phrase:@snake_nacklase_again | phrase:@actress_money_back"),
                St("Tell Ms Charm what you found out", "taskseen:actress_parfume | ach:parfume", "npc:npc_actress", "Dead Horse tavern",
                    "Use 'I found out about your Necklace...'. She then asks you for a vial of perfume.", avail: "phrase:@actress_money_back | taskseen:actress_parfume"),
                St("Get a vial of perfume: make it at the Church workbench, or ask Miss Chain for her old one", "item:parfum_1>=1 | task:actress_parfume | ach:parfume", ChurchBench, "Alchemy laboratory, down the stairs inside the church",
                    "Miss Chain (tavern) gives you her vial if you take food to her sister in the swamp and catch a dozen frogs. Frogs: Clotho sells up to 10; catch more at the swamp fishing spot with Moth bait.",
                    how: "item:parfum_1 x1", avail: "taskseen:actress_parfume"),
                St("Give it to Ms Charm", "ach:parfume", "npc:npc_actress", "Dead Horse tavern", avail: "taskseen:actress_parfume")),

            G("song", "Ideal song", "Ms Charm", Base, A("ideal_song"), "taskseen:actress_story | taskseen:actor_wine_story | ach:ideal_song", "Ms Charm asks for a love story", null,
                St("Trade Vagner a bottle of wine for a story", "task:actor_wine_story | task:actress_story | ach:ideal_song", "npc:npc_actor", "Dead Horse tavern", how: "item:bottle_red_vine x1"),
                St("Bring Vagner 10 Paper and 1 Ink", "task:actor_paper_ink | task:actress_story | ach:ideal_song", "npc:npc_actor", "Dead Horse tavern", how: "item:paper_clean x10; item:ink:ink_jar x1"),
                St("Get a gold-star love story for Ms Charm", "task:actress_story | ach:ideal_song", Desk, "Desk", "Written at the desk, like the Astrologer's books."),
                St("Repair the mill, so the Farmer lets Alisa go to the concert", "ach:fix_mill | item:alice_paper>=1 | task:actress_alisa | ach:ideal_song", Mill, "North of the farm", "The steps are in 'The Mill'.",
                    avail: "item:calculation_for_mill_fix>=1", wait: "Needs the Astrologer's calculations: do 'The Mill' first"),
                St("Get Alisa's Paper from the Farmer", "item:alice_paper>=1 | task:actress_alisa | ach:ideal_song", "npc:npc_farmer", "Farm", avail: "ach:fix_mill"),
                St("Give Alisa's Paper to Ms Charm", "task:actress_alisa | ach:ideal_song", "npc:npc_actress", "Dead Horse tavern", "Use 'I got Alisa's papers.'"),
                St("Get Aristocrat Papers from the Royal Services box for Ms Charm", "task:actress_aristocrat | ach:ideal_song", RoyalBox, "Royal Services box", "Then tell Ms Charm you have them."),
                St("Ask Vagner to write Ms Charm a song", "taskseen:actor_song | ach:ideal_song", "npc:npc_actor", "Dead Horse tavern", "Use 'Ms Charm needs a song.'", avail: "phrase:@actor_song"),
                St("Bring Vagner an infusion of fly agaric", "task:actor_song | ach:ideal_song", "npc:npc_actor", "Dead Horse tavern"),
                St("Go back to the Dead Horse later: Vagner has left his place there", "taskseen:actor_meeting | ach:ideal_song", "actors_fake_object|npc_actor", "Dead Horse tavern", "He needs time to write. When you look for him again, he asks you to meet him at night.", avail: "task:actor_song"),
                St("Meet Vagner at night on the sea cliffs near the Mountain Fort", "task:actor_meeting | ach:ideal_song", "zone:cliff", "Sea cliffs, at night", night: true),
                St("Bring the song back to Ms Charm", "task:actress_song | ach:ideal_song", "npc:npc_actress", "Dead Horse tavern")),

            G("pumpkin", "Golden pumpkin", "Farming", Base, A("gold_pumpkin"), "met:npc_farmer", "after you meet the Farmer", null,
                St("Buy pumpkin seeds from the Farmer (his third tier of goods)", "item:pumpkin_seed>=1 | ach:gold_pumpkin", "npc:npc_farmer", "Farm"),
                St("Grow pumpkins with Quality fertilizer until one is gold-star", "ach:gold_pumpkin", Garden, "Your garden", "Gold-star seeds and good fertilizer give gold-star crops more often.")),

            G("goldfish", "Gold fish", "Fishing", Base, A("fish_goldfish"), "met:npc_light_keeper", "after you meet the Lighthouse keeper", null,
                St("Buy an Excellent fishing rod and a Lure with a gem from the Lighthouse keeper (his third tier)", "manual | ach:fish_goldfish", "npc:npc_light_keeper", "Lighthouse"),
                St("Fish at night until a goldfish bites (about 5% a catch at night, 2% by day)", "ach:fish_goldfish", SeaFishing, "Sea fishing spot")),

            G("mill", "The Mill", "Building", Base, A("fix_mill"), "phrase:@miller_fix_mill | phrase:@astrologer_fix_mill | phrase:@astrologer_fix | item:calculation_for_mill_fix>=1 | ach:fix_mill", "once the Miller tells you about his broken mill", null,
                St("Offer the Miller to help fix the mill", "phrase:@astrologer_fix_mill | phrase:@astrologer_fix | ach:fix_mill", "npc:npc_miller", "The Miller", "Use 'I'd like to help fix the Mill.'", avail: "phrase:@miller_fix_mill"),
                St("Ask the Astrologer to do the calculations", "phrase:@astrologer_fix | item:calculation_for_mill_fix>=1 | ach:fix_mill", "npc:npc_astrologer", "Lighthouse", "Use 'I need you to do some calculations for the Mill.'", avail: "phrase:@astrologer_fix_mill"),
                St("Get the calculations from the Astrologer", "item:calculation_for_mill_fix>=1 | ach:fix_mill", "npc:npc_astrologer", "Lighthouse", "Use 'Take the calculation.' He wants relationship 60 for it: telling him how Ms Charm took the news ('Prodigal father') gives 10.", avail: "phrase:@astrologer_fix"),
                St("Repair the mill north of the Farmer's house", "ach:fix_mill", Mill, "North of the farm", how: "craft:repair_mill", avail: "item:calculation_for_mill_fix>=1")),

            G("brothers", "Two brothers", "The Merchant", Base, A("hidden_merch_bish"), "taskseen:merchant_show | ach:hidden_merch_bish", "the Merchant gets his new position", null,
                St("Get the church upgraded to a cathedral, so the Bishop needs guests for the ceremony", "taskseen:bishop_invitation_1 | ach:hidden_merch_bish", "npc:npc_bishop", "Church", "Pick 'Upgrade the Cathedral.' (relationship 70).", avail: "true"),
                St("Ask the Inquisitor about the ceremony at your cathedral", "task:bishop_invitation_1 | ach:hidden_merch_bish", "npc:npc_inquisitor", "Witch Hill"),
                St("Ask the Merchant about the ceremony at your cathedral", "task:merchant_show | ach:hidden_merch_bish", "npc:npc_merchant"),
                St("Give the Bishop the Accepted Invitation and the Aristocrat Papers", "task:bishop_invitation_2 & task:bishop_aristocrat | ach:hidden_merch_bish", "npc:npc_bishop", "Church", "The papers come from the Royal Services box."),
                St("Tell the Bishop 'Begin the ceremony.'", "ach:hidden_merch_bish", "npc:npc_bishop", "Church", "He needs relationship 90.", avail: "phrase:@bishop_final_ceremony")),

            // ---------------- Stranger Sins: the tavern ----------------
            G("ss_events", "First events", "Your own tavern", SS, A("dlc_stories_first_alcoparty", "dlc_stories_first_stand_up", "dlc_stories_first_sharmel_song", "dlc_stories_first_rat_race"), "ach:dlc_stories_barman", "after your bartender is set up", null,
                St("Throw a Graveyard Fest in your tavern", "ach:dlc_stories_first_alcoparty", MyTavern, "Your tavern, the Talking skull", how: "event:players_tavern_builddesk::tavern_alcofest"),
                St("Hold a Comedy standup", "ach:dlc_stories_first_stand_up", MyTavern, "Your tavern, the Talking skull", how: "event:players_tavern_builddesk::tavern_stand_up",
                    avail: "craft:players_tavern_builddesk::tavern_stand_up", wait: "Opens when the Lighthouse keeper agrees to perform (artifact 5, the lock pick)"),
                St("Hold Ms. Charm's song", "ach:dlc_stories_first_sharmel_song", MyTavern, "Your tavern, the Talking skull", how: "event:players_tavern_builddesk::tavern_sharmel_song",
                    avail: "craft:players_tavern_builddesk::tavern_sharmel_song", wait: "Opens when Ms Charm agrees to sing (artifact 7, the dagger)"),
                St("Hold Rat races", "ach:dlc_stories_first_rat_race", MyTavern, "Your tavern, the Talking skull", how: "event:players_tavern_builddesk::tavern_rat_race",
                    avail: "craft:players_tavern_builddesk::tavern_rat_race", wait: "Opens when Snake asks for one (artifact 10, the amulet)")),

            G("ss_quality", "Tavern quality 20 / 40 / 80", "Your own tavern", SS, A("dlc_stories_tavern_q_20", "dlc_stories_tavern_q_40", "dlc_stories_tavern_q_80"), "ach:dlc_stories_build_tavern", "after the tavern is built", null,
                St("Reach quality 20: put your next artifact in the Cabinet with artifacts, or build another table", "ach:dlc_stories_tavern_q_20", MyTavern, null, "A finished Tavern table gives 5, the Cabinet 5, each artifact in it 1. Two tables, the Cabinet and four artifacts make 19, so the next artifact tips it over. A table that isn't finished takes 2 away. Stars and events don't need 20."),
                St("Upgrade the tavern and reach quality 40", "ach:dlc_stories_tavern_q_40", MyTavern, null, "The Tavern upgrade and barrels (3 each) open with Adam's part of the artifact story. Tavern table II gives 10; Koukol's part opens it."),
                St("Build a rat-race table and a Cabinet with artifacts (put every artifact in it) to reach 80", "ach:dlc_stories_tavern_q_80", MyTavern, null, "Rat-race table: 4 Tavern table II and 3 barrels.")),

            // ---------------- Stranger Sins: Gerry's artifacts, one goal each ----------------
            // They can be collected side by side, but Gerry (in the TAVERN cellar, not the morgue) takes them in this order only.
            // Every scene ends by unlocking that artifact for the cabinet (craft insert_tr_*): that is "handed in".
            Art(2, "flask", "red_eye", "the Ancient wine flask", "the statuette", null, "taskseen:dlc_stories_wine_flask", "dlc_stories_wine_fl_to_gerry",
                St("Get the ancient wine flask from the Farmer's son", "task:dlc_stories_wine_flask", "npc:npc_farmers son", "By the farm",
                    "Adam and the Miller are suspects too, but he's the one who has it. If the Farmer wants 5 silver for it, pay him."),
                St("Pay the Farmer his 5 silver, if he asked for it", "task:dlc_stories_wine_fl_5slv | taskseen:dlc_stories_wine_fl_to_gerry", "npc:npc_farmer", "Farm", avail: "true")),

            Art(3, "door_hinge", "flask", "the Ancient door hinge", "the wine flask", null, "taskseen:dlc_stories_hinge", null,
                St("Dig up the ancient door hinge", "task:dlc_stories_hinge", "gd:gd_pile_on_ground_with_hinge", "A pile of soil between the Village and Dig's home", "Dig the pile with your shovel.")),

            Art(4, "helmet", "door_hinge", "the Legionary helm", "the door hinge", null, "taskseen:dlc_stories_legionary_helm", null,
                St("Ask the Farmer to let you visit his house", "taskseen:dlc_stories_carrot_to_clotho", "npc:npc_farmer", "Farm", "The helm is in a chest inside.", avail: "true"),
                St("Bring Clotho a carrot and ask her to enlarge it", "taskseen:dlc_stories_suggest_cory", "npc:npc_witch", "Clotho, swamp", avail: "true"),
                St("Suggest a date with Clotho to Cory", "task:dlc_stories_suggest_cory", "npc:npc_engineer", "Cory"),
                St("Ask Tress for advice about Cory", "task:dlc_stories_tress_advice", "npc:npc_carpenter", "Tress, carpenter in the Village", "Bring 10 silver."),
                St("Offer Cory a lucrative deal", "task:dlc_stories_lucrative_deal", "npc:npc_engineer", "Cory"),
                St("Tell Clotho how it went and get the giant carrot", "task:dlc_stories_date_success | task:dlc_stories_date_deny | task:dlc_stories_carrot_to_clotho", "npc:npc_witch", "Clotho, swamp", avail: "true"),
                St("Bring the giant carrot to the Farmer", "task:dlc_stories_big_carrot_done", "npc:npc_farmer", "Farm"),
                St("Take the Legionary helm from the chest in the Farmer's house", "task:dlc_stories_legionary_helm", "tag:farmers_house_chest", "Inside the Farmer's house")),

            Art(5, "picklock", "helmet", "the Ancient lock pick", "the Legionary helm", "dlc_stories_cut_scene_6", "taskseen:dlc_stories_ancient_lock", "dlc_stories_lockpick_to_gerry",
                St("Ask the Miller for his lockpicks", "taskseen:dlc_stories_miller_territory", "npc:npc_miller", "The mill", "He'll trade them for his stolen Comedy Show invitation.", avail: "true"),
                St("Search the three spots around the Miller's home and the mill", "task:dlc_stories_miller_territory", "tr_quest_6_empty_obj", "Around the mill", "Search until the Beekeeper turns up with a fishing hook."),
                St("Ask the Lighthouse keeper about the invitation", "task:dlc_stories_lighthouse_keeper", "npc:npc_light_keeper", "Lighthouse"),
                St("Hold a Comedy standup in your tavern so the Lighthouse keeper can perform", "task:dlc_stories_comic_show", MyTavern, "Your tavern, the Talking skull",
                    "The drum set comes with the show: there is nothing to build for it. Afterwards he gives you the Miller's invitation.", how: "event:players_tavern_builddesk::tavern_stand_up"),
                St("Bring the invitation to the Miller: he gives you the lockpicks", "task:dlc_stories_miller_invitation | task:dlc_stories_ancient_lock", "npc:npc_miller", "The mill")),

            Art(6, "medallion", "picklock", "the Priest's medallion", "the lockpicks", null, "taskseen:dlc_stories_medalion_of_priest", "dlc_stories_medallion_for_gerry",
                St("Ask Dig for the priest's medallion", "taskseen:dlc_stories_booze_for_dig", "npc:npc_dig", "Dig's home, east of the Village", "He wants a bottle of booze for it.", avail: "true"),
                St("Get a bottle of Booze", "item:bottle_booz_xxx>=1 | task:dlc_stories_booze_for_dig | task:dlc_stories_booze_after_week", null, null,
                    "No distillery? Ask Snake on his day: he has it ready a week later.", how: "item:bottle_booz_xxx x1", avail: "true"),
                St("Bring the booze to Dig: he gives you the medallion", "task:dlc_stories_medalion_of_priest & task:dlc_stories_bring_booze_dig | taskseen:dlc_stories_medallion_for_gerry", "npc:npc_dig", "Dig's home, east of the Village", avail: "true")),

            Art(7, "dagger", "medallion", "the Legionary dagger", "the medallion", null, "taskseen:dlc_stories_dagger", "dlc_stories_dagger_to_gerry",
                St("Ask Krezvold for the legionary dagger", "taskseen:dlc_stories_persuade_charm", "npc:npc_blacksmith", "The smithy in the Village", "In return he wants to hear Ms Charm sing in your tavern.", avail: "true"),
                St("Persuade Ms Charm to sing in your tavern", "task:dlc_stories_persuade_charm", "npc:npc_actress", "Dead Horse tavern", "She asks for 20 silver. Haggle and she takes 10."),
                St("Return to Krezvold: he gives you the dagger", "task:dlc_stories_krezvold_after_charm | task:dlc_stories_dagger", "npc:npc_blacksmith", "The smithy in the Village")),

            Art(8, "buckle", "dagger", "the Ancient belt buckle", "the dagger", "dlc_stories_cut_scene_10", "taskseen:dlc_stories_belt_from_logger", "dlc_stories_belt_to_gerry",
                St("Ask the Logger for his belt, then hear out the Beekeeper when he calls you over", "taskseen:dlc_stories_honey_barrel", "npc:npc_wood_cutter", "The Sawmill north of the Village", "The Logger refuses at first; the Beekeeper knows how to win him over.", avail: "true"),
                St("Dig up the Beekeeper's barrel of honey", "item:honey_barrel>=1 | task:dlc_stories_honey_barrel", "gd:gd_pile_with_honey_tr_10_spawn", "A pile of soil by the Sawmill north of the Village", avail: "true"),
                St("Bring the honey to the Beekeeper: he gives you a plaster", "task:dlc_stories_honey_barrel", "npc:npc_beekeeper", "The Beekeeper, in the Village"),
                St("Bring the plaster to the Logger: he gives you the belt", "task:dlc_stories_logger_plaster | task:dlc_stories_belt_from_logger", "npc:npc_wood_cutter", "The Sawmill north of the Village")),

            Art(9, "clay_shards", "buckle", "the Clay shards", "the belt buckle", null, "taskseen:dlc_stories_postsherds_from_adam", "dlc_stories_bring_postherds",
                St("Ask Adam for the clay shards", "taskseen:dlc_stories_tavern_enhance", "npc:npc_potter", "Adam, the potter in the Village", "He wants your tavern at quality 40 first.", avail: "true"),
                St("Raise your tavern's quality to 40", "zoneq:players_tavern>=40 | task:dlc_stories_tavern_enhance", MyTavern, "Your tavern, the Talking skull",
                    "Build more and better tables, and put the artifacts Gerry gives back in the Cabinet with artifacts.", avail: "true"),
                St("Tell Adam your tavern has gotten nicer", "task:dlc_stories_tavern_enhance", "npc:npc_potter", "Adam, the potter in the Village"),
                St("Go to Adam's home at night and see who is bothering him", "task:dlc_stories_save_adam", "npc:npc_potter", "Adam's home in the Village", night: true),
                St("Tell Adam his problem is solved: he gives you the shards", "task:dlc_stories_problem_solved | task:dlc_stories_postsherds_from_adam", "npc:npc_potter", "Adam, the potter in the Village")),

            Art(10, "red_eye_amulet", "clay_shards", "the Amulet of the Ancient God", "the clay shards", null, "taskseen:dlc_stories_amulet_searching", "dlc_stories_bring_amulet_to_gerry",
                St("Ask the Lighthouse keeper to sell you the amulet", "taskseen:dlc_stories_steal_amulet", "npc:npc_light_keeper", "Lighthouse", "He refuses, which opens the way to Snake.", avail: "true"),
                St("Ask Snake to steal the amulet", "task:dlc_stories_steal_amulet & taskseen:dlc_stories_organize_rat_race", "npc:npc_cultist", "Church cellar, the dungeon gate", "He offers to do it if you help him: agree to that.", avail: "true"),
                St("Hold a rat race in your tavern for Snake's cultists", "task:dlc_stories_organize_rat_race", MyTavern, "Your tavern, the Talking skull",
                    how: "[!craft:players_tavern_builddesk::tavern_rat_race] build:rat_race_table; event:players_tavern_builddesk::tavern_rat_race"),
                St("Return to Snake: he gives you the amulet", "task:dlc_stories_return_cultist | task:dlc_stories_amulet_searching", "npc:npc_cultist", "Church cellar, the dungeon gate")),

            Art(11, "handcuff", "red_eye_amulet", "the Ancient shackles", "the amulet", null, "taskseen:dlc_stories_shackles_searching", "dlc_stories_shackles_searching",
                St("Dig up the ancient shackles", "item:tr_handcuff>=1", "gd:gd_tr_13_pile_spawn|gd:gd_tr_13_pile_spawn_2|gd:gd_tr_13_pile_spawn_3", "Three piles of soil between the graveyard and the swamp",
                    "Only one of the piles hides the shackles: dig until you have them. Keep the other finds too.")),

            Art(12, "pickaxe", "handcuff", "the Ancient pickaxe", "the shackles", "dlc_stories_cut_scene_14", "taskseen:dlc_stories_ask_koukold", "dlc_stories_bring_pickaxe_tg",
                St("Ask Koukol about the ancient pickaxe", "task:dlc_stories_ask_koukold & taskseen:dlc_stories_help_koukol", "npc:npc_hunchback", "Mountain Fort", "He wants to be rid of his hump.", night: true),
                St("Ask Clotho to help Koukol: she gives you a scroll", "task:dlc_stories_help_koukol", "npc:npc_witch", "Clotho, swamp"),
                St("Bring the scroll to Koukol", "task:dlc_stories_bring_scroll", "npc:npc_hunchback", "Mountain Fort", "He'll bring the dark organ himself the next evening; any choice will do.", night: true),
                St("Meet Koukol again the following evening", "task:dlc_stories_koukol_next_week", "npc:npc_hunchback", "Mountain Fort", night: true),
                St("Build a Tavern table II in your tavern", "phrase:@tr_quest_14_after_tavern_improve_1 | task:dlc_stories_improve_tavern", MyTavern, "Your tavern, the Talking skull",
                    "Koukol taught you the recipe. No free spot? Remove an old table first.", how: "build:tavern_table_2", avail: "taskseen:dlc_stories_improve_tavern"),
                St("Return to Koukol: he gives you the pickaxe", "task:dlc_stories_improve_tavern", "npc:npc_hunchback", "Mountain Fort", night: true)),

            Art(13, "key", "pickaxe", "the Ancient keys", "the pickaxe", null, "taskseen:dlc_stories_enter_adam_h", "dlc_stories_find_keys",
                St("Ask Adam to show you his collection", "taskseen:dlc_stories_bring_vase_ta", "npc:npc_potter", "Adam, the potter in the Village", "The keys are inside his house, and he won't let just anyone in.", avail: "true"),
                St("Bring Adam 3 porcelain pitchers", "task:dlc_stories_bring_vase_ta", "npc:npc_potter", "Adam, the potter in the Village", how: "item:ceramic_3 x3"),
                St("Ask the Merchant for the 3 rare vases", "task:dlc_stories_buy_vase_from_m", "npc:npc_merchant", null, "He has already sold them, to the Beekeeper."),
                St("Ask the Beekeeper about the vases", "task:dlc_stories_buy_vase_from_bk", "npc:npc_beekeeper", "The Beekeeper, in the Village"),
                St("Ask Dig for the bee poison", "task:dlc_stories_dig_bee_poison", "npc:npc_dig", "Dig's home, east of the Village", "The answer to his riddle is \"Cakes\"."),
                St("Bring the bee poison to the Beekeeper: he gives you the vases", "task:dlc_stories_bring_bee_poison", "npc:npc_beekeeper", "The Beekeeper, in the Village"),
                St("Bring the vases to Adam", "task:dlc_stories_vases_to_adam", "npc:npc_potter", "Adam, the potter in the Village"),
                St("Go inside Adam's house and take the ancient keys from the chest", "item:tr_key>=1 | task:dlc_stories_enter_adam_h & item:tr_key>=1", "tag:adams_house_chest", "Inside Adam's house", avail: "task:dlc_stories_vases_to_adam")),

            Art(14, "resin_pot", "key", "the Clay pot of tar", "the ancient keys", null, "taskseen:dlc_stories_dig_out_pile_wh", null,
                St("Dig up the clay pot of tar on Witch Hill", "task:dlc_stories_dig_out_pile_wh", "gd:gd_tr_16_pile_spawn", "A pile of soil on Witch Hill",
                    "If you find several things there, the clay pot of tar is the one Gerry wants.")),

            Art(15, "bellas_ring", "resin_pot", "the Priestess' Ring", "the clay pot of tar", null, "taskseen:dlc_stories_farmer_ring", "dlc_stories_bring_ring",
                St("Ask the Farmer about his late wife", "task:dlc_stories_farmer_ring", "npc:npc_farmer", "Farm"),
                St("Talk to the Farmer's son about his mother", "task:dlc_stories_son_mother", "npc:npc_farmers son", "By the farm"),
                St("Talk to the Miller about his brother's wife", "task:dlc_stories_miller_mother", "npc:npc_miller", "The mill"),
                St("Ask Clotho about the Farmer's wife", "task:dlc_stories_clotho_mother", "npc:npc_witch", "Clotho, swamp"),
                St("Talk to the Farmer about his wife", "task:dlc_stories_farmer_mother_2", "npc:npc_farmer", "Farm"),
                St("Check in on the Farmer", "task:dlc_stories_farmer_once_more", "npc:npc_farmer", "Farm", "If he has nothing to say yet, give him some time."),
                St("Get Bella's ring: buy the Farmer's for 1 gold, or dig up the other one from her grave", "taskseen:dlc_stories_bring_ring", "npc:npc_farmer", "Farm; the grave is in the field",
                    "The two rings are identical. Buying his pays for his son's studies; the grave is free.", avail: "task:dlc_stories_farmer_once_more")),

            Art(16, "signet", "bellas_ring", "the Priest's signet", "the ring", "dlc_stories_cut_scene_18", "taskseen:dlc_stories_priests_signet", "dlc_stories_signet_to_gerry",
                St("Ask Dig for the priest's signet", "taskseen:dlc_stories_farmer_rat", "npc:npc_dig", "Dig's home, east of the Village", "He wants a champion rat for it.", avail: "true"),
                St("Ask the Lighthouse keeper for his best rat", "task:dlc_stories_farmer_rat", "npc:npc_light_keeper", "Lighthouse"),
                St("Talk to Koukol about rats", "task:dlc_stories_koukol_rat", "npc:npc_hunchback", "Mountain Fort", night: true),
                St("Buy the Gypsy Baron's rat for 1 gold", "task:dlc_stories_baron_rat", "npc:npc_gypsy", "Gypsy camp"),
                St("Bring the rat to Dig: he gives you the signet", "task:dlc_stories_rat_for_dig | task:dlc_stories_priests_signet", "npc:npc_dig", "Dig's home, east of the Village")),

            Art(17, "brick", "signet", "the Brick from the Church", "the signet", "dlc_stories_cut_scene_9", "taskseen:dlc_stories_get_brick", "dlc_stories_get_brick",
                St("Take a brick from the Church", "item:tr_brick>=1", "tr_quest_19_empty_obj", "Church")),

            G("ss_best", "Excellent events", "Your own tavern", SS, A("dlc_stories_good_alcoparty", "dlc_stories_good_stand_up", "dlc_stories_good_sharmel_song", "dlc_stories_good_rat_race", "dlc_stories_15_events"), "ach:dlc_stories_first_alcoparty", "after your first events",
                "Events only sell what Yorick behind the bar holds himself. Drinks on the cellar's racks and pallets go to everyday sales, which fill the reputation stars.",
                St("Hold an excellent Graveyard Fest", "ach:dlc_stories_good_alcoparty", MyTavern, "Your tavern, the Talking skull",
                    "Fill Yorick's inventory first, then start it at the build desk in the tavern.", how: "party:alcofest; event:players_tavern_builddesk::tavern_alcofest"),
                St("Hold an excellent Comedy standup", "ach:dlc_stories_good_stand_up", MyTavern, "Your tavern, the Talking skull",
                    "Fill Yorick's inventory first, then start it at the build desk in the tavern.", how: "party:stand_up; event:players_tavern_builddesk::tavern_stand_up"),
                St("Hold excellent Rat races", "ach:dlc_stories_good_rat_race", MyTavern, "Your tavern, the Talking skull",
                    "Fill Yorick's inventory first, then start it at the build desk in the tavern.", how: "party:rat_race; event:players_tavern_builddesk::tavern_rat_race"),
                St("Hold an excellent Ms. Charm's song", "ach:dlc_stories_good_sharmel_song", MyTavern, "Your tavern, the Talking skull",
                    "Fill Yorick's inventory first, then start it at the build desk in the tavern.", how: "party:sharmel_song; event:players_tavern_builddesk::tavern_sharmel_song"),
                St("Hold 15 events in total: Graveyard Fests are the cheapest", "ach:dlc_stories_15_events", MyTavern, "Your tavern, the Talking skull",
                    "Any event counts, even with nothing to sell, so keep the good goods for the excellent ones.", how: "event:players_tavern_builddesk::tavern_alcofest")),

            // ---------------- Game of Crone: the vampire ----------------
            G("gc_vampire", "The vampire", "The vampire", GC, A("dlc_refugees_s5", "dlc_refugees_s10", "dlc_refugees_s12"), "taskseen:s_ev_5_find_the_vampire | ach:dlc_refugees_s5", "the villagers start talking about a vampire", null,
                // ach:dlc_refugees_s5 comes before the questioning, and the witnesses can be asked in any order:
                // each step also needs the ones before it, so none is skipped
                St("Question Miss Chain about the vampire", "task:s_ev_6_chain_vampire | taskseen:s_ev_8_teodoro | ach:dlc_refugees_s10", "npc:npc_mrs chain", "Dead Horse tavern"),
                St("Ask Horadric to apologise to her", "task:s_ev_7_1_say_sorry | taskseen:s_ev_8_teodoro | ach:dlc_refugees_s10", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Ask Miss Chain for an explanation", "task:s_ev_7_1_explanations | taskseen:s_ev_8_teodoro | ach:dlc_refugees_s10", "npc:npc_mrs chain", "Dead Horse tavern"),
                St("Question the Farmer's son about the vampire", "task:s_ev_6_fs_vampire & task:s_ev_7_1_explanations | taskseen:s_ev_8_teodoro | ach:dlc_refugees_s10", "npc:npc_farmers son", "Village"),
                St("Question Rosa about the vampire", "task:s_ev_6_rose_vampire & task:s_ev_6_fs_vampire & task:s_ev_7_1_explanations | taskseen:s_ev_8_teodoro | ach:dlc_refugees_s10", "npc:npc_shepherds_wife", "Village, by the farm, in the daytime",
                    "The story only goes on once Miss Chain, the Farmer's son and Rosa have all talked."),
                St("Ask the Astrologer about the vampires", "taskseen:s_ev_8_teodoro | ach:dlc_refugees_s10", "npc:npc_astrologer", "Lighthouse", avail: "taskseen:s_ev_7_1_astrologer"),
                St("Ask Teodoro and Alaric about the vampire", "task:s_ev_8_teodoro & task:s_ev_8_alarich | ach:dlc_refugees_s10", "refugee_camp_tent_1", "Refugee camp", avail: "taskseen:s_ev_8_teodoro"),
                St("Stay near Alaric's tent at night", "ach:dlc_refugees_s10", "refugee_camp_tent_2", "Refugee camp, at night", night: true),
                St("Hear Alaric out", "ach:dlc_refugees_s12", "refugee_camp_tent_2", "Refugee camp")),

            G("gc_blood", "Beatrice and the blood", "The vampire", GC, A("dlc_refugees_s15_1", "dlc_refugees_s15_2", "dlc_refugees_s15_3"), "ach:dlc_refugees_s12", "after Alaric asks for help", null,
                St("Learn the details from Alaric and bring him a drop of blood", "task:s_ev_12_bring_blood | ach:dlc_refugees_s15_2", "refugee_camp_tent_2", "Refugee camp", how: "item:blood x1"),
                St("Bring Alaric corpse blood", "ach:dlc_refugees_s15_2", "refugee_camp_tent_2", "Refugee camp"),
                St("Tell Horadric the vampire is dead", "ach:dlc_refugees_s15_3", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Ask Alaric about the mission, then sleep at home: Lady Beatrice visits when you wake up", "ach:dlc_refugees_s15_1", "refugee_camp_tent_2", "Refugee camp, then your house",
                    "Her visit is also what lets the refugee camp grow again.")),

            G("gc_memory", "Memories and spirits", "The vampire", GC, A("dlc_refugees_s18", "dlc_refugees_s23", "dlc_refugees_s33", "dlc_refugees_s37"), "ach:dlc_refugees_s15_1", "after you meet Lady Beatrice", null,
                St("Ask Clotho to disenchant the jawbone", "task:s_ev_16_jaw | ach:dlc_refugees_s18", "npc:npc_witch", "Swamp"),
                St("Use a Memory tincture three times with the Vampire's jaw in your bag", "ach:dlc_refugees_s18", "alchemy_builddesk", "Alchemy",
                    "Open your inventory and pick Use on the tincture. Nothing happens the first two times: the third one works. Not in the dungeon.",
                    how: "[!param:player/memory_potion_jaw_use_count>=1] item:memory_potion x3; [param:player/memory_potion_jaw_use_count>=1 & !param:player/memory_potion_jaw_use_count>=2] item:memory_potion x2; [param:player/memory_potion_jaw_use_count>=2] item:memory_potion x1", avail: "taskseen:s_ev_17_tinctures"),
                St("Ask Alaric and the Shepherd about the mysterious woman", "task:s_ev_18_alarich_woman & task:s_ev_18_shepherd_woman | taskseen:s_ev_19_ask_gerry", "npc:npc_master_alarich", "Refugee camp; the Shepherd is by the farm"),
                St("Ask Gerry about the Vampire Queen", "task:s_ev_19_ask_gerry", Gerry, "Morgue", "He'll ask the local ghosts and wants you back tomorrow."),
                St("Ask Gerry again the next day", "task:s_ev_20_about_queen", Gerry, "Morgue", "He tells you how to make an amulet that calls the ghost of dungeon level 8."),
                St("Take a hair from the Donkey when he brings the next body", "task:s_ev_21_take_hair", "donkey", "Outside the morgue"),
                St("Make the Pagan amulet on the church workbench", "task:s_ev_22_make_amulet | ach:dlc_refugees_s23", ChurchBench, "Alchemy laboratory, down the stairs inside the church", how: "item:pagan_amulet x1"),
                St("Take the amulet to the last room of dungeon level 8", "ach:dlc_refugees_s23", Dungeon, "Dungeon level 8"),
                St("Ask the Shepherd for help with the spirit", "task:s_ev_23_help", "npc:npc_shepherd", "By the farm"),
                St("Ask Clotho and Teodoro about the Misty Quagmire", "task:s_ev_25_clotho_ask & task:s_ev_25_teodoro_ask", "npc:npc_witch", "Clotho, swamp; Teodoro is in the refugee camp"),
                St("Take the Witcher's Eye and tell Teodoro you're ready for the Quagmire", "task:s_ev_26_1_take_eye", "npc:npc_marquis_teodoro_jr", "Refugee camp", "If he wants something for the camp first, do that and ask him about the Quagmire again."),
                St("Search the Misty Quagmire with the Witcher's Eye", "task:s_ev_26_1_survey", null, "Misty Quagmire", "A golem attacks you there, so bring a good weapon and food. Three more then appear near home: they are the goal 'Exterminate!'."),
                St("Use a Memory tincture three times with the Charred vampire shoe in your bag", "task:s_ev_28_shoe", "alchemy_builddesk", "Alchemy",
                    "Same as the jawbone: pick Use on the tincture, the third one works. Not in the dungeon.",
                    how: "[!param:player/memory_potion_boot_use_count>=1] item:memory_potion x3; [param:player/memory_potion_boot_use_count>=1 & !param:player/memory_potion_boot_use_count>=2] item:memory_potion x2; [param:player/memory_potion_boot_use_count>=2] item:memory_potion x1"),
                St("Talk to the Donkey about the post office", "task:s_ev_s29_1_donkey | ach:dlc_refugees_s33", "donkey", "Outside the morgue"),
                St("Go to the morgue and question Carl once the Donkey has brought him", "task:s_ev_s30_carl_interrogation | ach:dlc_refugees_s33", Morgue, "Morgue",
                    "The Donkey brings him on one of his next visits. If he says 'only after our victory', finish the Donkey's own story first. Carl refuses to talk this time: that is meant to happen."),
                St("Ask the Shepherd to interrogate Carl with you: 'Ask for help with Carl.'", "task:s_ev31_shepherd_help | ach:dlc_refugees_s33", "npc:npc_shepherd", "By the farm",
                    "He takes over the questioning and Carl talks. You don't need to bring anything."),
                St("Ask Miss Chain about the ritual, then talk to her again and apologise", "task:s_ev_33_ask_chain | taskseen:s_ev_34_ask_horadric", "npc:npc_mrs chain", "Dead Horse tavern",
                    "First 'About the ritual in the Misty Quagmire...': she gets angry and stops talking. Then pick 'Apologize'. She runs off: that is meant to happen.", avail: "taskseen:s_ev_33_ask_chain"),
                St("Ask Horadric where she went: 'About Miss Chain...'", "task:s_ev_34_ask_horadric", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Find Miss Chain on the coast", "task:s_ev_34_find_chain", "zone:cliff", "Sea coast", "The talk starts by itself when you get close to her."),
                St("Tell Alaric who killed the fourth keeper, then answer the questions in Clotho's memory", "ach:dlc_refugees_s37", "npc:npc_master_alarich", "Refugee camp",
                    "Save first. He takes you to Clotho at once. In her memory, talk to each Clotho and answer her question. Wrong answers don't cost you the achievement. If the camp is already fortified, Lady Beatrice's guards come for you soon after.",
                    avail: "taskseen:s_ev_34_alarich_tell")),

            G("gc_golems", "Exterminate!", "The vampire", GC, A("dlc_refugees_s28"), "phrase:@refugee_s28_16 | taskseen:s_ev_28_shoe | ach:dlc_refugees_s28", "after the golem ambush in the Misty Quagmire",
                "Kill these three before you help Clotho get her memory back: the story then runs on to its ending. The one in the Quagmire doesn't count. The guide keeps a copy of your save from before that point, as an extra slot in the load menu.",
                St("Kill the golem north-west of the graveyard (south of the quarry)", "manual | ach:dlc_refugees_s28", "steep_stone", "South of the quarry"),
                St("Kill the golem north-east of the graveyard (south of the burned house)", "manual | ach:dlc_refugees_s28", "zone:burned_house", "South of the burned house"),
                St("Kill the golem north-east of the Village (south of the camp)", "ach:dlc_refugees_s28", "npc:npc_gypsy", "South of the gypsy camp")),

            G("gc_camp2", "Developed camp", "The refugee camp", GC, A("dlc_refugees_city_2_fin"), "ach:dlc_refugees_s15_1 | taskseen:dlc_refugees_city_2_1_warehouse", "after Lady Beatrice visits you (the vampire story)", null,
                St("Warn Teodoro about Lady Beatrice", "taskseen:dlc_refugees_city_2_1_warehouse", "refugee_camp_tent_1", "Refugee camp"),
                St("Improve the warehouse", "task:dlc_refugees_city_2_1_warehouse", Camp, "Refugee camp"),
                St("Improve the campfire", "task:dlc_refugees_city_2_1_campfire", Camp, "Refugee camp"),
                St("Build the first new tent", "task:dlc_refugees_city_2_1_tent", Camp, "Refugee camp", "Then pick New refugee at the camp desk: the Undertaker is the next to come."),
                St("Build the second new tent", "task:dlc_refugees_city_2_2_tent", Camp, "Refugee camp"),
                St("Build a workbench", "task:dlc_refugees_city_2_2_workbench", Camp, "Refugee camp"),
                St("Reach 11 people in the camp", "ach:dlc_refugees_city_2_fin", Camp, "Refugee camp", "New refugee at the camp desk: each one needs a free place in a tent and 2 happiness.", avail: "task:dlc_refugees_city_2_2_workbench")),

            // one goal each: the Undertaker and the Tanner only arrive once the camp has grown
            G("gc_cook", "The Cook's problems", "The refugee camp", GC, A("dlc_refugees_cook"), "ach:dlc_refugees_city_1_fin", "after the first camp stage", null,
                St("Cook: build a kitchen, improve it, then build 2 beehives", "ach:dlc_refugees_cook", "npc:npc_refugee_cook", "Refugee camp")),

            G("gc_undertaker", "The Undertaker's problems", "The refugee camp", GC, A("dlc_refugees_undertaker"), "obj:npc_refugee_coffin_maker", "when the Undertaker joins the camp: needs the third tent, after Lady Beatrice's visit", null,
                St("Undertaker: 5 iron chisels, 10 wood wedges, a workbench, then 5 steel chisels", "ach:dlc_refugees_undertaker", "npc:npc_refugee_coffin_maker", "Refugee camp")),

            G("gc_tanner", "The Tanner's problems", "The refugee camp", GC, A("dlc_refugees_tanner"), "obj:npc_refugee_tanner", "when the Tanner joins the camp: the last refugee to come", null,
                St("Tanner: tanning workbench, animal farm, a cow (1 from Rosa) and hens (50 at the egg basket)", "ach:dlc_refugees_tanner", "npc:npc_refugee_tanner", "Refugee camp")),

            G("gc_revolution", "The revolution", "The revolution", GC, A("dlc_refugees_d1", "dlc_refugees_d3", "dlc_refugees_d6", "dlc_refugees_d10", "dlc_refugees_d16"), "taskseen:dlc_refugees_s_ev_d1_box | ach:dlc_refugees_d1", "the Donkey asks for help", null,
                St("Make and install a contraband box", "task:dlc_refugees_s_ev_d1_box | ach:dlc_refugees_d3", "contraband_box", "Outside the morgue"),
                St("Send a cookbook and 5 red apples via the box", "ach:dlc_refugees_d3", "contraband_box", null, null,
                    how: "[!task:dlc_refugees_s_ev_d1_cookbook] item:book_of_receipts x1; [!task:dlc_refugees_s_ev_d1_5_apples] item:fruit:apple_red_crop x5"),
                St("Send anti-money aphorisms and 5 faith", "ach:dlc_refugees_d6", "contraband_box", null, null, how: "[!task:dlc_refugees_s_ev_d3_aphorisms] item:aphorisms x1"),
                St("Battle horseshoes and iron unicorn horns (Krezvold assembles them) and a magic pumpkin (Clotho, 50 silver)", "ach:dlc_refugees_d10", "npc:npc_blacksmith"),
                St("2 white and 2 black paint, 5 Jelly of Incredible Power, then a donkey banner", "ach:dlc_refugees_d16", "contraband_box")),

            G("gc_camp3", "Strengthened camp", "The refugee camp", GC, A("dlc_refugees_city_3_fin"), "ach:dlc_refugees_city_2_fin", "after the second camp stage",
                "Once the Viewing tower is built and Clotho has her memory back, the story runs on to its ending choice.",
                St("Set up stakes around the camp", "task:dlc_refugees_city_3_1_stakes", Camp, "Refugee camp"),
                St("Make a rack of swords", "task:dlc_refugees_city_3_2_swords", Camp, "Refugee camp"),
                St("Build the viewing tower", "ach:dlc_refugees_city_3_fin", Camp, "Refugee camp", avail: "task:dlc_refugees_city_3_2_swords")),

            G("gc_ending", "Lesser evil, and saving the refugees", "The vampire", GC, A("dlc_refugees_s40", "dlc_refugees_s46_or_s53"), "ach:dlc_refugees_s37 & ach:dlc_refugees_city_3_fin", "later in the vampire story",
                "The ending choice. This route refuses her, and the refugees keep their camp. If you agree and then betray her, they are saved too, but they leave for good. The guide keeps a copy of your save from before this, as an extra slot in the load menu.",
                St("When Lady Beatrice makes her offer, refuse it", "ach:dlc_refugees_s40", "house_1", "Near your home",
                    "Guards stop you and take you to her. Pick 'Your plans are monstrous. Don't count on my help.', then 'I refuse. Don't hold your breath waiting for my help.'"),
                St("Go to Koukol: 'Tell him everything about Lady Beatrice'", "task:dlc_refugees_s_ev_61_koukol | ach:dlc_refugees_s46_or_s53", "npc:npc_hunchback", "Mountain Fort, at night",
                    "He won't believe you yet: he wants to see proof.", avail: "taskseen:dlc_refugees_s_ev_61_koukol", night: true),
                St("Talk to Koukol again: 'Ask Koukol to steal the Scroll of ghoul raising.'", "task:dlc_refugees_s_ev_62_1 | ach:dlc_refugees_s46_or_s53", "npc:npc_hunchback", "Mountain Fort, at night",
                    "Bring 3 gold. Pick 'It's in your best interest to help me, Koukol!...', then the one that offers him 3 gold. Any other answer fails, and the refugees will have to leave their camp.",
                    avail: "taskseen:dlc_refugees_s_ev_62_1", night: true),
                St("Pay Koukol the 3 gold", "taskseen:dlc_refugees_s_ev_68_koukol | ach:dlc_refugees_s46_or_s53", "npc:npc_hunchback", "Mountain Fort, at night",
                    avail: "taskseen:dlc_refugees_s_ev_68_pay_koukol", night: true),
                St("Meet Koukol the next night: 'About the scroll...'", "task:dlc_refugees_s_ev_68_koukol | ach:dlc_refugees_s46_or_s53", "npc:npc_hunchback", "Mountain Fort, at night",
                    "He has the scroll and takes you to the Lord Commander. The rest plays by itself.", avail: "taskseen:dlc_refugees_s_ev_68_koukol", night: true),
                St("Tell Teodoro: 'Tell that refugees are safe.'", "ach:dlc_refugees_s46_or_s53", "refugee_camp_tent_1", "Refugee camp", avail: "taskseen:s_ev_44_teodoro")),

            G("gc_paradise", "Paradise", "The refugee camp", GC, A("dlc_refugees_paradise"), "ach:dlc_refugees_city_3_fin", "after the camp is fortified",
                "Do this before Lady Beatrice's ending: it only counts while the camp is lived in.",
                St("Raise the camp's score to 16", "ach:dlc_refugees_paradise", Camp, "Refugee camp", "It's earned the moment the camp's score is 16. Build and improve everything the camp desk offers, and finish the refugees' own tasks: they open more to build.", how: "camp")),

            // ---------------- Better Save Soul: the therapy ----------------
            // read from the dialogue scripts: every talk opens the next one, so none may be left out
            G("bss_therapy1", "First therapy session", "Euric", BSS, A("dlc_souls_s_s_15", "dlc_souls_s_s_16_1"), "ach:dlc_souls_s_s_6b_2", "after Euric's room", null,
                St("Research Healer enthusiast", "tech:soul_sins_2 | taskseen:dlc_souls_s8", null, "Technology, Souls tab", "Healing souls and sending them off gives the gratitude it costs.", how: "tech:soul_sins_2"),
                St("Ask Smiler about remote control", "task:dlc_souls_s8", "npc:npc_smiler", "Souls room"),
                St("Ask Euric about the insert in the Keeper's Book", "task:dlc_souls_s8_2", "npc:npc_euric", "Euric's room", "He'll trade it for your help: he wants to be healed of his sins."),
                St("Ask Smiler how to heal a living person", "task:dlc_souls_s8_3", "npc:npc_smiler", "Souls room"),
                St("Build the Human soul healing at the souls room's build desk", "task:dlc_souls_s8_5", SoulsRoom, "Souls room", how: "craft:souls_builddesk::soul_healing_for_human"),
                St("Tell Smiler it's built", "task:dlc_souls_s9", "npc:npc_smiler", "Souls room"),
                St("Ask Horadric who the proudest man around is", "task:dlc_souls_s9_2", "npc:npc_tavern owner", "Dead Horse tavern", "He means the Bishop."),
                St("Tell Euric you've found someone: the Bishop", "task:dlc_souls_s10", "npc:npc_euric", "Euric's room", "He comes up with the ode. Until you've had this talk, the Bishop has nothing to say about it."),
                St("Get an ode for the Bishop from Vagner", "phrase:@souls_s_s15_ask", "npc:npc_actor", "Dead Horse tavern",
                    "It's free. Only if Vagner has already left the Village: write to him at the Royal Services box (1 Pen and ink) and read his answer there a day later.", avail: "taskseen:dlc_souls_s11_1 | taskseen:dlc_souls_s11_2"),
                St("Get a Sin shard", "item:sin_shard>=1 | ach:dlc_souls_s_s_15", SoulsRoom, "Souls room",
                    "Put a corpse on the Soul extractor, then heal the soul in the Soul healer: it gives a Sin shard for every sin it had. A soul that has decayed all the way gives none."),
                St("Read the ode to the Bishop, with the ode and a Sin shard in your bag", "ach:dlc_souls_s_s_15", "npc:npc_bishop", "Church", "The shard is what gets charged. You get the charged one back."),
                St("Bring Euric the charged shard: his first healing", "ach:dlc_souls_s_s_16_1", "npc:npc_euric", "Euric's room")),

            G("bss_therapy2", "Second therapy session", "Euric", BSS, A("dlc_souls_s_s_22", "dlc_souls_s_s_24", "dlc_souls_s_s_25"), "ach:dlc_souls_s_s_16_1", "a day after the first session",
                "The Merchant's curse has to be cured before he'll taste the sauce.",
                St("Look in on Euric a day later, then find him in the Dead Horse tavern", "param:player/ev_s_s17_finished>=1 | taskseen:dlc_souls_s19_1", "eurics_room_table_empty|eurics_room_table_repaired", "Euric's room", "He leaves a note on the table in his room.", avail: "true"),
                St("Research Experienced healer", "tech:soul_sins_3 & param:player/ev_s_s17_finished>=1 | taskseen:dlc_souls_s19_1", null, "Technology, Souls tab", null, how: "tech:soul_sins_3"),
                St("Ask Euric about the next two shards", "task:dlc_souls_s19_1", "npc:npc_euric", "Euric's room"),
                St("Talk both sins through with Euric: Wrath and Gluttony", "taskseen:dlc_souls_s20_1 & taskseen:dlc_souls_s20_2_1", "npc:npc_euric", "Euric's room", "Two separate lines. Wrath is the Inquisitor, Gluttony the Merchant.", avail: "true"),
                St("Ask Clotho about the witch's ash and about the sauce", "task:dlc_souls_s20_1 & task:dlc_souls_s20_2_1", "npc:npc_witch", "Clotho, swamp", "Two separate lines. The second one teaches you the sauce."),
                St("Bring Clotho 2 honey for the witch's ash", "task:dlc_souls_s21", "npc:npc_witch", "Clotho, swamp", how: "item:honey x2"),
                St("Show the Inquisitor the ash, with a Sin shard in your bag", "ach:dlc_souls_s_s_22", "npc:npc_inquisitor", "Witch Hill", how: "item:sin_shard x1"),
                St("Make the Mysterious food sauce at the church workbench", "task:dlc_souls_s23_1", ChurchBench, "Alchemy laboratory, down the stairs inside the church", how: "item:sauce_for_meal x1"),
                St("Give the Merchant a taste of the sauce, with a Sin shard in your bag", "ach:dlc_souls_s_s_24", "npc:npc_merchant", how: "item:sin_shard x1"),
                St("Bring both charged shards to Euric: his second healing", "ach:dlc_souls_s_s_25", "npc:npc_euric", "Euric's room", "It starts by itself when you walk in with both shards in your bag.")),

            G("bss_therapy3", "Third therapy session", "Euric", BSS, A("dlc_souls_s_s_30", "dlc_souls_s_s_31", "dlc_souls_s_s_33", "dlc_souls_s_s_34"), "ach:dlc_souls_s_s_25", "a day after the second session", null,
                St("Look in on Euric a day later, then ask after him at the Dead Horse tavern and at Krezvold's", "param:player/ev_s_s27_finished>=1 | taskseen:dlc_souls_s28_1", "eurics_room_table_empty|eurics_room_table_repaired", "Euric's room", "He leaves a note on the table in his room.", avail: "true"),
                St("Research Professional healer", "tech:soul_sins_4 & param:player/ev_s_s27_finished>=1 | taskseen:dlc_souls_s28_1", null, "Technology, Souls tab", null, how: "tech:soul_sins_4"),
                St("Ask Euric about the last three sins", "task:dlc_souls_s28_1", "npc:npc_euric", "Euric's room", "He's back home the day after the visit to Krezvold."),
                St("Talk all three sins through with Euric: Sloth, Lust and Envy", "taskseen:dlc_souls_s29_1 & taskseen:dlc_souls_s29_2 & taskseen:dlc_souls_s29_3", "npc:npc_euric", "Euric's room", "Three separate lines. With Envy he gives you a note with rumors: keep it for Snake.", avail: "true"),
                St("Ask the Astrologer about his day, with a Sin shard in your bag", "ach:dlc_souls_s_s_30", "npc:npc_astrologer", "Lighthouse", how: "item:sin_shard x1", avail: "taskseen:dlc_souls_s29_1"),
                St("Talk Ms Charm into dancing with Euric, with a Sin shard in your bag", "ach:dlc_souls_s_s_31", "npc:npc_actress", "Dead Horse tavern", how: "item:sin_shard x1", avail: "taskseen:dlc_souls_s29_2"),
                St("Tell Snake the rumors, with Euric's note and a Sin shard in your bag", "ach:dlc_souls_s_s_33", "npc:npc_cultist", "Church Cellar", how: "item:sin_shard x1", avail: "taskseen:dlc_souls_s29_3"),
                St("Bring the three charged shards to Euric: his last healing", "ach:dlc_souls_s_s_34", "npc:npc_euric", "Euric's room", "It starts by itself when you walk in with all three in your bag.")),

            G("bss_village", "Help the villagers", "Euric", BSS, A("dlc_souls_s_s_35", "dlc_souls_s_s_41"), "ach:dlc_souls_s_s_34", "after the third session", "Horadric hands the repairs out in rounds: go back to him after each one.",
                St("Ask Euric how he feels, a day after the healing", "task:dlc_souls_s34_w8_day | ach:dlc_souls_s_s_35", "npc:npc_euric", "Euric's room"),
                St("Sleep at home: the villagers wake you", "ach:dlc_souls_s_s_35", "house_1", "Your house", avail: "true"),
                St("Ask Horadric what happened in the Village", "task:dlc_souls_s35", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Offer Krezvold your help", "task:dlc_souls_s36_1", "npc:npc_blacksmith", "The smithy in the Village"),
                St("Repair the table in the Dead Horse tavern and Krezvold's toilet", "task:dlc_souls_s36_2 & task:dlc_souls_s37", "tavern_table_broken|toilet_broken", "Village",
                    null, how: "[obj:tavern_table_broken] craft:fix_tavern_table_broken; [obj:toilet_broken] craft:fix_toilet_broken"),
                St("Get the next repairs from Horadric", "task:dlc_souls_s38_1", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Ask Adam about the damage and the Beekeeper about his hives", "task:dlc_souls_s38_2 & taskseen:dlc_souls_s38_6", "npc:npc_potter", "Village", "You can't repair their things before you've asked."),
                St("Repair Adam's potter's wheel, the egg basket east of the Village and the Beekeeper's hives", "task:dlc_souls_s38_5 & task:dlc_souls_s38_3 & task:dlc_souls_s38_6", "mf_potter_wheel_1_decor_broken|egg_seller_broken|beehouse_decor_broken", "Village",
                    null, how: "[obj:mf_potter_wheel_1_decor_broken] craft:fix_mf_potter_wheel_1_decor_broken; [obj:egg_seller_broken] craft:fix_egg_seller_broken; [obj:beehouse_decor_broken] craft:fix_beehouse_decor_broken"),
                St("Report the repairs to Horadric", "task:dlc_souls_s39_1", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Repair the Farmer's lantern", "task:dlc_souls_s39_2", "lantern_broken", "Farm", null, how: "[obj:lantern_broken] craft:fix_lantern_broken"),
                St("Ask Rosa about the cow", "task:dlc_souls_s39_3", "npc:npc_shepherds_wife", "Village, by the farm, in the daytime"),
                St("Bring Rosa 4 ash and wash the cow", "task:dlc_souls_s39_4 & task:dlc_souls_s39_2", "npc:npc_shepherds_wife", "Village, by the farm, in the daytime", null, how: "item:ash x4"),
                St("Tell Horadric the cow and the lantern are fine", "task:dlc_souls_s39_5", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Clean up the bottles and barrels at the Dead Horse, repair the clothesline in the south of the Village and clear the garbage at the Town's southern border", "task:dlc_souls_s40_1 & task:dlc_souls_s40_2 & task:dlc_souls_s40_3 | taskseen:dlc_souls_s40_4", DeadHorse, "Village", "The clothesline takes 2 sticks and 2 hemp rope."),
                St("Tell Horadric the Village is in good shape", "ach:dlc_souls_s_s_41", "npc:npc_tavern owner", "Dead Horse tavern", avail: "taskseen:dlc_souls_s40_4")),

            G("bss_smiler", "Return to the beginning", "Euric", BSS, A("dlc_souls_s_s_46"), "ach:dlc_souls_s_s_41", "after the village repairs",
                "You can lose the ghost here. The guide keeps a copy of your save from before this, as an extra slot in the load menu.",
                St("Talk to Smiler", "taskseen:dlc_souls_s42 | ach:dlc_souls_s_s_46", "npc:npc_smiler", "Souls room", avail: "true"),
                St("Ask Snake about the Keeper's Book", "task:dlc_souls_s42", "npc:npc_cultist", "Church Cellar"),
                St("Ask Gerry about the lost part of the book", "task:dlc_souls_s43", Gerry, "Morgue", "He hands it over."),
                St("Take it to the souls room", "task:dlc_souls_s44", "npc:npc_smiler", "Souls room", "The scene starts when you walk in with it in your bag."),
                St("Tell Smiler everything's ready and send him through the portal", "ach:dlc_souls_s_s_46", "npc:npc_smiler", "Souls room")),

            // ---------------- the ending: last ----------------
            G("portal", "Back home", "The ending", Base, A("hidden_portal"), "ach:hidden_imyourfather & ach:hidden_act_astro & ach:hidden_merch_bish", "after the three big NPC stories",
                "This is the main story's ending: credits, then the main menu. The game doesn't save there, so you can load your save afterwards and keep playing. The guide also keeps a copy of your save from before this, as an extra slot in the load menu.",
                St("Ask Snake to help you find the six magical items", "task:player_items", "npc:npc_cultist", "Cellar"),
                St("Get the Inquisitor to remove the guards from Witch Hill", "task:inquisitor_guards", "npc:npc_inquisitor", "Witch Hill"),
                St("Get the Mirror of Pride from the Bishop", "item:mirror_of_pride>=1 | said:@bishop_magic_100 | onetime:craft_emitter", "npc:npc_bishop", "Church", "'I'm looking for a certain mirror...', then 'Take the Mirror of Pride.' (relationship 100).", avail: "phrase:@bishop_magic_item"),
                St("Get the Salty Fork from the Merchant", "item:fork_salty>=1 | said:@merchant_magic_100 | onetime:craft_emitter", "npc:npc_merchant", null, "'I'm looking for a Salty Fork.', then 'Take the Salty Fork.' (relationship 100).", avail: "phrase:@merchant_magic_item"),
                St("Get the Eternal Burning Coal from the Inquisitor", "item:eternal_burning_coil>=1 | said:@inquisitor_magic_100 | onetime:craft_emitter", "npc:npc_inquisitor", "Witch Hill", "'I'm looking for an Eternal Burning Coal.', then take it (relationship 100).", avail: "phrase:@inquisitor_magic_item"),
                St("Get the Endless Notebook from Snake", "item:endless_book>=1 | said:@snake_magic_100 | onetime:craft_barrel", "npc:npc_cultist", "Church Cellar", "'I need your Endless Notebook.', then take it (relationship 100).", avail: "phrase:@snake_magic_item"),
                St("Build the first part of the Spirit Laser at the Marble pedestal", "onetime:craft_emitter | onetime:craft_barrel | ach:hidden_portal", "marble_stand_active", "By the portal, Witch Hill",
                    "The emitter takes the Mirror of Pride, Salty Fork and Eternal Burning Coal; the barrel takes the Necklace, Golden Angle and Endless Notebook. Build only one of them for now.", avail: "true"),
                St("Save your game, then build the second part: the ending starts by itself", "ach:hidden_portal", "marble_stand_active", "By the portal, Witch Hill",
                    "Anything you did since your last save is lost when the credits roll. To keep playing, load your save afterwards.", avail: "onetime:craft_emitter | onetime:craft_barrel")),
        };
    }
}
