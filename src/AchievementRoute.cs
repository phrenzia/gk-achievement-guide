using System.Collections.Generic;

namespace GKQuestHelper
{
    /// <summary>
    /// The step-by-step achievement guide. Goals are in the recommended order; the guide walks you through the first open one
    /// (or the one you pick). Each step: what to do, where (a real object in the world for the trail), on which day, and how
    /// the helper tells it's done (see Ctx.Eval). "@live:npc" steps show that NPC's current task from the game itself.
    /// Sources: the game's own task texts and unlock conditions, the "100% Achievements Guide (+ DLCs)" Steam guide,
    /// and the Stranger Sins / Better Save Soul achievement guides on steamah.com and gamepretty.com.
    /// </summary>
    public static class AchievementRoute
    {
        const string Base = null, SS = "Stranger Sins", GC = "Game of Crone", BSS = "Better Save Soul";

        static GStep St(string text, string done, string target = null, string where = null, string detail = null, int sin = 0)
            => new GStep { Text = text, Done = done, Target = target, Where = where, Detail = detail, Sin = sin };

        static Goal G(string id, string title, string chain, string dlc, string[] ach, string unlock, string hint, string warn, params GStep[] steps)
            => new Goal { Id = id, Title = title, Chain = chain, Dlc = dlc, Ach = ach ?? new string[0], Unlock = unlock, UnlockHint = hint, Warn = warn, Steps = steps };

        static string[] A(params string[] x) => x;

        // places (object ids from the world)
        const string DeadHorse = "Tavern", RoyalBox = "npc_royal_box", ChurchDoor = "church_0", Morgue = "morgue_1", Gerry = "crafting_skull_3",
            WitchHill = "witch_pylon", ChurchDesk = "church_builddesk", GraveDesk = "graveyard_builddesk", Kitchen = "cooking_table",
            Garden = "garden_builddesk", StoneCutter = "mf_hammer_0", Workbench = "mf_workbench_1", MyTavern = "players_tavern_builddesk",
            TimeMachine = "tag:tavern_time_machine", Camp = "refugee_builddesk", SoulsRoom = "souls_builddesk", DarkDesk = "sacrifice_builddesk",
            Dungeon = "dungeon_enter", Mill = "mill_broken_obj", SeaFishing = "sea_fishing_spot", SwampFishing = "swamp_fishing_spot", Portal = "portal_marble";

        public static readonly List<Goal> Goals = new List<Goal>
        {
            // ---------------- quick wins ----------------
            G("first_days", "Your first days", "Getting started", Base, A("bury_1_body", "first_slice", "fix_garden", "fix_bridge", "meet_bishop", "meet_merch", "meet_inq", "meet_astro", "meet_snake", "astro_skull", "bury_10_bodies"), null, null, null,
                St("Bury your first body in a prepared grave", "ach:bury_1_body", GraveDesk, "Graveyard"),
                St("Cut a slice of flesh from a body on the morgue table", "ach:first_slice", Morgue, "Morgue"),
                St("Repair the garden next to your house", "ach:fix_garden", Garden),
                St("Repair the stone bridge", "ach:fix_bridge"),
                St("Take a skull from a body and give it to the Astrologer", "ach:astro_skull", "npc:npc_astrologer", "Lighthouse"),
                St("Bury 10 bodies", "ach:bury_10_bodies", GraveDesk, "Graveyard")),

            G("meet_charm", "Meet Ms Charm", "Getting started", Base, A("meet_actress"), null, null, null,
                St("Talk to Ms Charm at the Dead Horse tavern in the Village", "ach:meet_actress", "npc:npc_actress", "Dead Horse tavern")),

            G("fishstick", "Tastes like home", "Food", Base, A("eat_fishstick"), "zone:tavern", "after you first visit the Dead Horse tavern", null,
                St("Buy a Fish nugget from Horadric at the Dead Horse tavern", "item:nuggets_fish>=1 | ach:eat_fishstick", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Eat it", "ach:eat_fishstick")),

            // ---------------- Better Save Soul: you're mid-way ----------------
            G("bss_room", "Euric's room", "Euric", BSS, A("dlc_souls_s_s_1", "dlc_souls_s_s_4_3", "dlc_souls_s_s_6a", "dlc_souls_s_s_6b_2"), "ach:dlc_souls_s_s_1", "when the Donkey delivers two bodies at once", null,
                St("Clean Gerry with a mug of beer and some river sand to get the old key", "task:dlc_souls_s2 | ach:dlc_souls_s_s_4_3", Gerry, "Morgue"),
                St("Open the hidden room in the morgue with the key", "ach:dlc_souls_s_s_4_3", SoulsRoom, "Morgue, hidden room"),
                St("Repair the three strange machines in the souls room: soul extractor, soul healer and soul portal", "task:dlc_souls_s4", "soul_extractor_broken", "Souls room"),
                St("Bring Smiler a Berry pie so he'll talk", "task:dlc_souls_s4_4 | task:dlc_souls_s4_3", "npc:npc_smiler", "Souls room"),
                St("Bring Euric a bottle of oil", "task:dlc_souls_s6", "npc:npc_euric", "Souls room"),
                St("Repair everything in Euric's room: woodbox, table, side rack, old carpet and old bed", "ach:dlc_souls_s_s_6a", "eurics_room_table_broken", "Euric's room",
                    "11 flitch, 4 wooden planks, 4 sticks, 1 beam, 18 nails, 3 skin"),
                St("Take the stained glass window to the church with Euric", "ach:dlc_souls_s_s_6b_2", ChurchDoor, "Church")),

            // ---------------- Game of Crone camp: you're mid-way ----------------
            G("gc_guest", "An unexpected guest", "The refugee camp", GC, A("dlc_refugees_s1"), "met:npc_bishop", "after the church is unlocked", null,
                St("Wake up at home after unlocking the church: Marquis Teodoro Jr. is waiting", "ach:dlc_refugees_s1", "house_1", "Your house")),
            G("gc_camp1", "Camp", "The refugee camp", GC, A("dlc_refugees_city_1_fin"), "ach:dlc_refugees_s1", "when Marquis Teodoro Jr. shows up at your house", null,
                St("Build a well at the refugee camp", "task:dlc_refugees_city_1_1_well", Camp, "Refugee camp"),
                St("Build a tent", "task:dlc_refugees_city_1_1_tent", Camp, "Refugee camp"),
                St("Build a garden", "task:dlc_refugees_city_1_2_garden", Camp, "Refugee camp"),
                St("Build one more tent", "task:dlc_refugees_city_1_2_tent", Camp, "Refugee camp"),
                St("Reach 7 people in the camp", "task:dlc_refugees_city_1_3_7ref", Camp, "Refugee camp"),
                St("Build an automatic well", "ach:dlc_refugees_city_1_fin", Camp, "Refugee camp")),

            // ---------------- Stranger Sins: you're on step one ----------------
            G("ss_land", "Landlord", "Your own tavern", SS, A("dlc_stories_buy_land"), "taskseen:dlc_stories_goal_soil_piles", "Gerry asks you to find a box of cognac", null,
                St("Dig up the cognac keg: the mound just north of Dig's barrel, between the Village and the Lighthouse", "task:dlc_stories_goal_soil_piles", "pile_on_ground_custom", "Between the Village and the Lighthouse"),
                St("Talk to Gerry about the machine you found", "task:dlc_stories_goal_about_machine", Gerry, "Morgue"),
                St("Ask Horadric about buying land", "task:dlc_stories_goal_land_horadric", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Talk to Dig about the land purchase", "task:dlc_stories_goal_dig_land", "npc:npc_dig"),
                St("Go back to Horadric and buy the land (30)", "ach:dlc_stories_buy_land", "npc:npc_tavern owner", "Dead Horse tavern")),

            G("ss_tavern", "Talking Skull", "Your own tavern", SS, A("dlc_stories_build_tavern"), "ach:dlc_stories_buy_land", "after you buy the land", null,
                St("Hire Cory to build the tavern", "task:dlc_stories_goal_hite_cory", "npc:npc_engineer"),
                St("Bring Cory 12 simple iron parts", "task:dlc_stories_goal_cory_iron", "npc:npc_engineer"),
                St("Bring Cory 12 wooden planks", "task:dlc_stories_goal_cory_planks", "npc:npc_engineer"),
                St("Bring Cory 12 nails", "task:dlc_stories_goal_cory_nails", "npc:npc_engineer"),
                St("Bring Cory 50 silver", "task:dlc_stories_goal_10g_cory", "npc:npc_engineer"),
                St("Talk to Cory the next day, then sleep: the tavern is built when you wake", "ach:dlc_stories_build_tavern", "npc:npc_engineer")),

            G("ss_barman", "Employee of the month", "Your own tavern", SS, A("dlc_stories_barman"), "ach:dlc_stories_build_tavern", "after the tavern is built", null,
                St("Craft the Barman doll at Carpenter's workbench II", "item:barman_doll>=1 | ach:dlc_stories_barman", Workbench, "Your yard", "4 wooden planks, 4 complex iron parts, 2 wooden beams"),
                St("Take it to Yorick behind the bar of your tavern", "ach:dlc_stories_barman", MyTavern, "The Talking Skull")),

            G("ss_time", "Forward to the past", "Your own tavern", SS, A("dlc_stories_cut_scene_1"), "ach:dlc_stories_build_tavern", "after the tavern is built", null,
                St("Get the statuette of the Ancient God from Horadric", "task:dlc_stories_statuette_ag | ach:dlc_stories_cut_scene_1", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Put the statuette into the time machine in your tavern's cellar", "ach:dlc_stories_cut_scene_1", TimeMachine, "Your tavern cellar")),

            // ---------------- the Merchant ----------------
            G("veggies", "Graveyard Veggies", "The Merchant", Base, A("merch_deal"), "met:npc_merchant", "after you meet the Merchant", null,
                St("Cure the Merchant's curse: ask Clotho in the swamp for the cure, make it and bring it to him", "task:merchant_curse", "npc:npc_witch", "Clotho, swamp"),
                St("Help the Merchant make peace (his 'Make nice' task)", "task:merchant_get_along", "npc:npc_merchant"),
                St("Bring the Merchant 5 gold-star Dinners", "task:merchant_dinner", "npc:npc_merchant", null, "See the 'Dream dinner' goal for the recipe."),
                St("Buy a Trade License (50) at the Royal Services box left of the church", "item:trade_license>=1 | task:merchant_trade", RoyalBox, "Royal Services box", "You need Rightful Citizen status (3) first."),
                St("Give the Trade License to the Merchant", "ach:merch_deal", "npc:npc_merchant")),

            G("dinner", "Dream dinner", "Food", Base, A("cook_golddinner"), "tech:French cuisine | taskseen:merchant_dinner", "once you can cook dinners", null,
                St("Unlock Cake: bring Dig 5 honey pots", "task:dig_honey", "npc:npc_dig", null, "Wild honey: two marked trees north of the old graveyard refill daily (hold F)."),
                St("Cook a gold-star Burger", "manual", Kitchen, "Your kitchen", "A gold-star Burger gives about a 97% chance of a gold-star Dinner; a plain one about 63%."),
                St("Cook a Dinner from the Burger, Onion rings and Cake", "ach:cook_golddinner", Kitchen, "Your kitchen", "Onion rings: Horadric sells them once he likes you more.")),

            G("fame", "On every shelf", "The Merchant", Base, A("merch_5_fame"), "ach:merch_deal", "after Graveyard Veggies", null,
                St("Discuss strategy with the Merchant", "task:merchant_strategy", "npc:npc_merchant"),
                St("Get Ink from the Astrologer", "manual", "npc:npc_astrologer", "Lighthouse"),
                St("Make Clean paper at the church workbench (from skin or bat wings)", "manual", ChurchDesk, "Church"),
                St("Print 50 Flyers at the printing press", "manual", null, null, "Each 10 Flyers handed in at the Trade Office table = 1 Fame."),
                St("Get Ms Charm's support", "task:merchant_support", "npc:npc_actress"),
                St("Hand the Flyers in at the Trade Office table until the company has 5 Fame", "ach:merch_5_fame", "npc:npc_merchant")),

            // ---------------- the Bishop ----------------
            G("church1", "His house", "The Bishop", Base, A("church_up_1"), "met:npc_bishop", "after you meet the Bishop", "You can't preach in the upgraded church without Rightful Citizen papers.",
                St("Raise graveyard quality to 5 white skulls", "task:bishop_5_qual", GraveDesk, "Graveyard"),
                St("Raise graveyard quality to 30 white skulls", "task:bishop_30_qual | ach:church_up_1", GraveDesk, "Graveyard", "Stone or marble headstones and fences on every grave; fix worn ones."),
                St("Raise church quality to 20 crosses", "task:bishop_20_qual | ach:church_up_1", ChurchDesk, "Church", "Benches, candelabras and a praying stand from the church build desk."),
                St("Get the Building permission from the Royal Services box", "item:building_permission>=1 | task:bishop_building_permission | ach:church_up_1", RoyalBox, "Royal Services box"),
                St("Give the Building permission to the Bishop", "ach:church_up_1", "npc:npc_bishop", "Church")),

            G("church2", "His mansion", "The Bishop", Base, A("church_up_2"), "ach:church_up_1", "after the first church upgrade", null,
                St("Get Rightful Citizen papers from the Royal Services box", "task:bishop_rcitezen | item:rightful_citizen_paper>=1", RoyalBox, "Royal Services box"),
                St("Make 3 gold-star Marble Statues (carved marble) and give them to the Bishop", "task:bishop_statue | ach:church_up_2", StoneCutter, "Stone cutter", "Needs the marble quarry (see the Marble goal). Save before carving; quality is a roll."),
                St("Talk to the Bishop", "ach:church_up_2", "npc:npc_bishop", "Church")),

            G("marble", "Marble", "Building", Base, A("marble"), "tech:Marble Quarrying", "research Marble Quarrying", null,
                St("Repair the broken build desk at the quarry west of the stone workyard", "!obj:mining_builddesk_broken | ach:marble", "mining_builddesk_broken", "Quarry"),
                St("Build the regular Marble quarry on the marble deposits", "ach:marble", "steep_marble", "Quarry", "12 flitch, 4 simple iron parts, 4 nails. The zombie marble quarry doesn't count.")),

            G("fence", "Stone fence", "Building", Base, A("stone_fence"), "met:npc_inquisitor", "after you meet the Inquisitor", null,
                St("Get the Inquisitor's permission to open the west side of the graveyard", "task:inq_get_perm | ach:stone_fence", "npc:npc_inquisitor", "Witch Hill"),
                St("Fix the graveyard fence", "manual | ach:stone_fence", GraveDesk, "Graveyard", "10 nails, 10 wooden planks, 6 stone"),
                St("Build the stone fence all the way round", "ach:stone_fence", GraveDesk, "Graveyard", "24 polished stone bricks, 2 carved stone, 12 complex iron parts")),

            // ---------------- the Inquisitor ----------------
            G("witchhill", "Night watch", "The Inquisitor", Base, A("witch_hill"), "met:npc_inquisitor", "after you meet the Inquisitor", null,
                St("Meet the Inquisitor on Witch Hill", "task:inquisitor_talk", "npc:npc_inquisitor", "Witch Hill"),
                St("Make 10 silver-star wines for the guards", "task:inquisitor_wine | ach:witch_hill", null, "Vineyard, west of Witch Hill", "Grow grapes with Quality fertilizer, then make red wine."),
                St("Get rid of the guards at Witch Hill", "ach:witch_hill", WitchHill, "Witch Hill")),

            G("winemaker", "Winemaker", "Food", Base, A("craft_gold_wine"), "tech:Winemaking", "research Winemaking", null,
                St("Plant grapes at the vineyard with Quality fertilizer", "manual | ach:craft_gold_wine", null, "Vineyard, west of Witch Hill", "If the Merchant is at tier III you can buy better grape seeds."),
                St("Make red wine until a bottle comes out gold-star", "ach:craft_gold_wine")),

            G("burgers", "Not a hot dog", "The Inquisitor", Base, A("burger_seller"), "taskseen:inquisitor_tent | ach:witch_hill", "after the Witch Hill guards", null,
                St("Build the Buffet tent on Witch Hill", "task:inquisitor_tent | ach:burger_seller", WitchHill, "Witch Hill", "5 hemp rope, 15 wooden planks, 20 nails"),
                St("Make 10 Beers and 5 Burgers", "task:inquisitor_snaks | ach:burger_seller", Kitchen, null, "Onion seeds from the Farmer, hops seeds from the Miller; hops only grow at the vineyard."),
                St("Sell burgers at the next burning on Witch Hill", "ach:burger_seller", WitchHill, "Witch Hill")),

            G("darkorgans", "Match 3", "The Inquisitor", Base, A("all_darkparts"), "taskseen:inquisitor_evidence", "the Inquisitor asks for evidence of a cult", null,
                St("Harvest three dark organs from corpses on the morgue table", "task:inquisitor_evidence | ach:all_darkparts", Morgue, "Morgue"),
                St("Give them to the Inquisitor", "ach:all_darkparts", "npc:npc_inquisitor", "Witch Hill")),

            G("betray", "He trusted you...", "The Inquisitor", Base, A("betray_gerry"), "ach:all_darkparts", "after you give the Inquisitor the dark organs",
                "A story choice. Back up your save first. Picking Gerry means the Inquisitor stops looking for him.",
                St("A week after the dark organs the Inquisitor asks for more evidence: choose 'About Gerry'", "ach:betray_gerry", "npc:npc_inquisitor", "Witch Hill")),

            // ---------------- Snake ----------------
            G("necro", "A book with funny pictures", "Snake", Base, A("necronomicon"), "met:npc_cultist", "after you meet Snake in the cellar", null,
                St("Study the Key and open the metal gate", "task:snake_key | ach:necronomicon", "npc:npc_cultist", "Cellar"),
                St("Get the Necronomicon", "task:snake_necronomicon | ach:necronomicon", null, null, "@live:npc_cultist"),
                St("Give it to Snake", "ach:necronomicon", "npc:npc_cultist", "Cellar")),

            G("chicken", "Summon a chicken", "Snake", Base, A("summon_snake"), "ach:necronomicon", "after the Necronomicon", null,
                St("Get 5 Bloody nails and a Bucket of blood", "task:snake_blood | ach:summon_snake", Dungeon, "Dungeon",
                    "Bloody nails drop from Iron Maidens, or make them at the church workbench (10 blood + 3 flitch). The bucket is in the chest on dungeon level 5."),
                St("Bring them to Snake and watch his ritual", "ach:summon_snake", "npc:npc_cultist", "Cellar")),

            G("dungeon", "Dungeon depths", "The dungeon", Base, A("dungeon_1", "dungeon_2", "dungeon_3"), "zone:sacrifice | ach:dungeon_1", "Snake's story opens the dungeon", null,
                St("Get a strong sword: the Damask sword with a gem, from Koukol at the Mountain Fort at night (150)", "manual | ach:dungeon_2", "npc:npc_hunchback", "Mountain Fort, at night"),
                St("Clear dungeon level 5", "ach:dungeon_1", Dungeon, "Dungeon"),
                St("Clear dungeon level 10", "ach:dungeon_2", Dungeon, "Dungeon", "Level 11 stays blocked until you're further into Snake's quests."),
                St("Clear dungeon level 15 (grab the Golden Apple for Snake)", "ach:dungeon_3", Dungeon, "Dungeon")),

            G("shrine", "Simple but stylish", "Snake", Base, A("decore_dtemple"), "ach:summon_snake | taskseen:snake_stars", "later in Snake's story", null,
                St("Decorate the sacrifice zone at the Dark Design Desk", "ach:decore_dtemple", DarkDesk, "Dark shrine",
                    "24 skulls, 8 wooden beams, 4 pumpkins, 10 polished stone bricks, 10 polishing paste, 2 stone repair kits, 20 blood (fills both fountains)")),

            G("hunter", "Side quest", "Snake", Base, A("kill_witcher"), "taskseen:snake_trap", "Snake asks for help with a trap", null,
                St("Bring a wooden plank to Snake's trap near Witch Hill and deal with the Vampire Hunter", "ach:kill_witcher", WitchHill, "Near Witch Hill")),

            G("father", "A father and a son", "Snake", Base, A("hidden_imyourfather"), "ach:summon_snake", "after Snake's ritual", null,
                St("Get a Damask Sword for Snake", "task:snake_sword | ach:hidden_imyourfather", "npc:npc_hunchback", "Koukol, Mountain Fort at night"),
                St("Return to the Dark Church", "task:snake_back | ach:hidden_imyourfather", "npc:npc_cultist"),
                St("Bring a Golden Apple from dungeon level 15", "task:snake_aple | ach:hidden_imyourfather", Dungeon),
                St("Bring a Dark Heart for the ritual", "task:snake_dark | ach:hidden_imyourfather", "npc:npc_cultist"),
                St("Keep helping Snake: @live:npc_cultist", "ach:hidden_imyourfather", "npc:npc_cultist")),

            // ---------------- the Astrologer ----------------
            G("book", "Best seller", "The Astrologer", Base, A("astro_book"), "met:npc_astrologer", "after you meet the Astrologer",
                "Never give him Research Obsidian instead of a book: it skips this achievement for good.",
                St("Collect the old keeper's Diary from the church cellar", "task:astrologer_diary", "cellar_builddesk", "Church cellar"),
                St("Get some Acid to read the second part of the Diary", "task:astrologer_acid", "alchemy_builddesk", "Alchemy room"),
                St("Get Restoration Tools", "task:astrologer_tools", "npc:npc_astrologer", "Lighthouse"),
                St("Write a silver-star book", "task:astrologer_sbook", null, null, "Buy a Hard cover from the Astrologer and bind it with a Chapter. Save before crafting: quality is a roll."),
                St("Write a gold-star book and give it to him", "ach:astro_book", "npc:npc_astrologer", "Lighthouse")),

            G("family", "Prodigal father", "The Astrologer", Base, A("hidden_act_astro"), "ach:astro_book | taskseen:astrologer_baron", "later in the Astrologer's story", null,
                St("Ask the Gypsy Baron what he knows about Esmeralda and her child", "task:astrologer_baron", "npc:npc_gypsy", "Gypsy camp"),
                St("Ask the Inquisitor to release the gypsy woman", "task:baron_help", "npc:npc_inquisitor", "Witch Hill"),
                St("Find out what Ms Charm knows about her father", "task:astrologer_daghter", "npc:npc_actress", "Dead Horse tavern"),
                St("Help the Astrologer earn Ms Charm's forgiveness", "task:astrologer_help", "npc:npc_astrologer"),
                St("Offer to help Ms Charm free Vagner", "task:astrologer_find_help", "npc:npc_actress"),
                St("Keep going with the Astrologer: @live:npc_astrologer", "ach:hidden_act_astro", "npc:npc_astrologer")),

            // ---------------- Ms Charm and Vagner ----------------
            G("perfume", "Perfume", "Ms Charm", Base, A("parfume"), "ach:meet_actress", "after you meet Ms Charm", null,
                St("Show Ms Charm you're worth talking to", "task:actress_faith | ach:parfume", "npc:npc_actress", "Dead Horse tavern"),
                St("Give Snake the Fake Coins and come back", "task:actress_money | ach:parfume", "npc:npc_cultist"),
                St("Bring back the Necklace from Snake", "task:actress_necklace | ach:parfume", "npc:npc_cultist"),
                St("Make a vial of perfume", "manual | ach:parfume", "alchemy_builddesk", "Alchemy", "Needs 12 frogs: buy up to 10 from Clotho, catch the rest at the swamp fishing spot with Moth bait."),
                St("Give it to Ms Charm", "ach:parfume", "npc:npc_actress", "Dead Horse tavern")),

            G("song", "Ideal song", "Ms Charm", Base, A("ideal_song"), "ach:parfume", "after the perfume", null,
                St("Get a gold-star love story for Ms Charm", "task:actress_story | ach:ideal_song", null, null, "Write it like the Astrologer's books."),
                St("Trade Vagner a bottle of wine for a story", "task:actor_wine_story | ach:ideal_song", "npc:npc_actor", "Dead Horse tavern"),
                St("Bring Vagner 10 Paper and 1 Ink", "task:actor_paper_ink | ach:ideal_song", "npc:npc_actor", "Dead Horse tavern"),
                St("Bring Vagner an infusion of fly agaric", "task:actor_song | ach:ideal_song", "npc:npc_actor", "Dead Horse tavern"),
                St("Meet Vagner at night on the sea cliffs near the Mountain Fort", "task:actor_meeting | ach:ideal_song", null, "Sea cliffs, at night"),
                St("Bring the song back to Ms Charm", "ach:ideal_song", "npc:npc_actress", "Dead Horse tavern")),

            G("pumpkin", "Golden pumpkin", "Farming", Base, A("gold_pumpkin"), "met:npc_farmer", "after you meet the Farmer", null,
                St("Buy pumpkin seeds from the Farmer (his third tier)", "manual | ach:gold_pumpkin", "npc:npc_farmer", "Farm"),
                St("Grow pumpkins with Quality fertilizer until one is gold-star", "ach:gold_pumpkin", Garden, "Your garden")),

            G("goldfish", "Gold fish", "Fishing", Base, A("fish_goldfish"), "met:npc_light_keeper", "after you meet the Lighthouse keeper", null,
                St("Buy an Excellent fishing rod and a Lure with a gem from the Lighthouse keeper (his third tier)", "manual | ach:fish_goldfish", "npc:npc_light_keeper", "Lighthouse"),
                St("Fish at night until a goldfish bites (about 5% a catch at night, 2% by day)", "ach:fish_goldfish", SeaFishing, "Sea fishing spot")),

            G("mill", "The Mill", "Building", Base, A("fix_mill"), "zone:wheat_land", "after you reach the farm", null,
                St("Get Calculation papers from the Astrologer (they come later in his story)", "manual | ach:fix_mill", "npc:npc_astrologer", "Lighthouse"),
                St("Repair the mill north of the Farmer's house", "ach:fix_mill", Mill, "North of the farm", "5 complex iron parts, 6 wooden planks, 1 Calculation papers")),

            G("brothers", "Two brothers", "The Merchant", Base, A("hidden_merch_bish"), "ach:merch_5_fame", "after On every shelf", null,
                St("Help the Merchant attend the big ceremony", "task:merchant_show | ach:hidden_merch_bish", "npc:npc_merchant"),
                St("Raise the Merchant's relationship to 100", "task:merchant_last | ach:hidden_merch_bish", "npc:npc_merchant"),
                St("Finish the Bishop's last tasks: @live:npc_bishop", "ach:hidden_merch_bish", "npc:npc_bishop", "Church")),

            // ---------------- Stranger Sins: the tavern ----------------
            G("ss_events", "First events", "Your own tavern", SS, A("dlc_stories_first_alcoparty", "dlc_stories_first_stand_up", "dlc_stories_first_sharmel_song", "dlc_stories_first_rat_race"), "ach:dlc_stories_barman", "after your bartender is set up", null,
                St("Throw an alco-party in your tavern", "ach:dlc_stories_first_alcoparty", MyTavern),
                St("Get a drum set and put on a Comedy Show", "ach:dlc_stories_first_stand_up", MyTavern),
                St("Persuade Ms Charm to sing, then hold a concert", "ach:dlc_stories_first_sharmel_song", "npc:npc_actress"),
                St("Borrow a rat (Lighthouse keeper, Gypsy Baron or Koukol) and organise a rat race", "ach:dlc_stories_first_rat_race", MyTavern)),

            G("ss_quality", "Tavern quality 20 / 40 / 80", "Your own tavern", SS, A("dlc_stories_tavern_q_20", "dlc_stories_tavern_q_40", "dlc_stories_tavern_q_80"), "ach:dlc_stories_build_tavern", "after the tavern is built", null,
                St("Improve tables, chairs and decorations to reach quality 20", "ach:dlc_stories_tavern_q_20", MyTavern),
                St("Upgrade the tavern and reach quality 40", "ach:dlc_stories_tavern_q_40", MyTavern, null, "Koukol's and Adam's tasks ask for this too."),
                St("Build a rat-race table and a Cabinet with artifacts (put every artifact in it) to reach 80", "ach:dlc_stories_tavern_q_80", MyTavern, null, "Rat-race table: 4 Tavern table II and 3 barrels.")),

            G("ss_artifacts", "Gerry's artifacts", "Your own tavern", SS, A("dlc_stories_cut_scene_6", "dlc_stories_cut_scene_9", "dlc_stories_cut_scene_10", "dlc_stories_cut_scene_14", "dlc_stories_cut_scene_18"), "ach:dlc_stories_cut_scene_1", "after the first time-machine trip", null,
                St("Find Gerry's next artifact: @live:crafting_skull_3", "ach:dlc_stories_cut_scene_18", Gerry, "Morgue",
                    "Each artifact you bring Gerry opens another scene in the time machine. These can't be missed; just keep going.")),

            G("ss_best", "Excellent events", "Your own tavern", SS, A("dlc_stories_good_alcoparty", "dlc_stories_good_stand_up", "dlc_stories_good_sharmel_song", "dlc_stories_good_rat_race", "dlc_stories_15_events"), "ach:dlc_stories_first_alcoparty", "after your first events",
                "Tip: save while asleep with everything stocked, run one event, then reload for the next.",
                St("Stock the bar with gold-star goods and hold an excellent party", "ach:dlc_stories_good_alcoparty", MyTavern, null, "100 beer + 100 red wine"),
                St("Hold an excellent comedy show", "ach:dlc_stories_good_stand_up", MyTavern, null, "100 beer + 60 onion rings"),
                St("Hold an excellent rat race", "ach:dlc_stories_good_rat_race", MyTavern, null, "100 beer + 60 onion rings"),
                St("Hold an excellent concert", "ach:dlc_stories_good_sharmel_song", MyTavern, null, "100 red wine + 40 pasta + 40-60 burgers"),
                St("Hold 15 events in total", "ach:dlc_stories_15_events", MyTavern)),

            // ---------------- Game of Crone: the vampire ----------------
            G("gc_vampire", "The vampire", "The vampire", GC, A("dlc_refugees_s5", "dlc_refugees_s10", "dlc_refugees_s12"), "taskseen:s_ev_5_find_the_vampire | ach:dlc_refugees_s5", "the villagers start talking about a vampire", null,
                St("Find the vampire: question Miss Chain, the Farmer's son and Rosa", "task:s_ev_6_chain_vampire & task:s_ev_6_fs_vampire & task:s_ev_6_rose_vampire | ach:dlc_refugees_s5", "npc:npc_mrs chain", "Village"),
                St("Settle things at the Dead Horse tavern (ask Horadric to apologise, ask the Astrologer)", "ach:dlc_refugees_s5", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Ask Teodoro and Alaric about the vampire", "task:s_ev_8_teodoro & task:s_ev_8_alarich | ach:dlc_refugees_s10", "refugee_camp_tent_1", "Refugee camp"),
                St("Stay near Alaric's tent at night", "ach:dlc_refugees_s10", "refugee_camp_tent_2", "Refugee camp, at night"),
                St("Hear Alaric out", "ach:dlc_refugees_s12", "refugee_camp_tent_2", "Refugee camp")),

            G("gc_blood", "Beatrice and the blood", "The vampire", GC, A("dlc_refugees_s15_1", "dlc_refugees_s15_2", "dlc_refugees_s15_3"), "ach:dlc_refugees_s12", "after Alaric asks for help", null,
                St("Learn the details from Alaric and bring him a drop of blood", "task:s_ev_12_bring_blood | ach:dlc_refugees_s15_2", "refugee_camp_tent_2", "Refugee camp"),
                St("Bring Alaric corpse blood", "ach:dlc_refugees_s15_2", "refugee_camp_tent_2", "Refugee camp"),
                St("Tell Horadric the vampire is dead", "ach:dlc_refugees_s15_3", "npc:npc_tavern owner", "Dead Horse tavern"),
                St("Wake up at home to meet Lady Beatrice", "ach:dlc_refugees_s15_1", "house_1", "Your house")),

            G("gc_memory", "Memories and spirits", "The vampire", GC, A("dlc_refugees_s18", "dlc_refugees_s23", "dlc_refugees_s33", "dlc_refugees_s37"), "ach:dlc_refugees_s15_1", "after you meet Lady Beatrice", null,
                St("Ask Clotho to disenchant the jawbone", "task:s_ev_16_jaw | ach:dlc_refugees_s18", "npc:npc_witch", "Swamp"),
                St("Make Memory tincture and apply it to the jawbone", "ach:dlc_refugees_s18", "alchemy_builddesk", "Alchemy"),
                St("Make the Pagan amulet on the church workbench (ask Gerry first; take a piece of hair)", "task:s_ev_22_make_amulet | ach:dlc_refugees_s23", ChurchDesk, "Church"),
                St("Take the amulet to the last room of dungeon level 8", "ach:dlc_refugees_s23", Dungeon, "Dungeon level 8"),
                St("Interrogate vampire Carl when the Donkey brings him", "ach:dlc_refugees_s33", null, null, "@live:npc_vampire_carl"),
                St("Make Memory tincture and apply it to the vampire's shoe", "ach:dlc_refugees_s37", "alchemy_builddesk", "Alchemy")),

            G("gc_golems", "Exterminate!", "The vampire", GC, A("dlc_refugees_s28"), "taskseen:s_ev_26_1_survey | ach:dlc_refugees_s28", "after the first golem ambush with Teodoro",
                "Missable: the golems vanish once the story moves past the Viewing tower. Kill all three before building it.",
                St("Kill the golem north-west of the graveyard (south of the quarry)", "manual | ach:dlc_refugees_s28", "steep_stone", "South of the quarry"),
                St("Kill the golem north-east of the graveyard (south of the burned house)", "manual | ach:dlc_refugees_s28", null, "South of the burned house"),
                St("Kill the golem north-east of the Village (south of the camp)", "ach:dlc_refugees_s28", "npc:npc_gypsy", "South of the gypsy camp")),

            G("gc_camp2", "Developed camp", "The refugee camp", GC, A("dlc_refugees_city_2_fin"), "ach:dlc_refugees_city_1_fin", "after the first camp stage", null,
                St("Improve the warehouse", "task:dlc_refugees_city_2_1_warehouse", Camp, "Refugee camp"),
                St("Improve the campfire", "task:dlc_refugees_city_2_1_campfire", Camp, "Refugee camp"),
                St("Build two more tents", "task:dlc_refugees_city_2_2_tent", Camp, "Refugee camp"),
                St("Build a workbench", "task:dlc_refugees_city_2_2_workbench", Camp, "Refugee camp"),
                St("Reach 11 people in the camp", "ach:dlc_refugees_city_2_fin", Camp, "Refugee camp")),

            G("gc_people", "The refugees' own problems", "The refugee camp", GC, A("dlc_refugees_cook", "dlc_refugees_undertaker", "dlc_refugees_tanner"), "ach:dlc_refugees_city_1_fin", "after the first camp stage", null,
                St("Cook: build a kitchen, improve it, then build 2 beehives", "ach:dlc_refugees_cook", "npc:npc_refugee_cook", "Refugee camp"),
                St("Undertaker: 5 iron chisels, 10 wood wedges, a workbench, then 5 steel chisels", "ach:dlc_refugees_undertaker", "npc:npc_refugee_coffin_maker", "Refugee camp"),
                St("Tanner: tanning workbench, animal farm, a cow (1 from Rosa) and hens (50 at the egg basket)", "ach:dlc_refugees_tanner", "npc:npc_refugee_tanner", "Refugee camp")),

            G("gc_revolution", "The revolution", "The revolution", GC, A("dlc_refugees_d1", "dlc_refugees_d3", "dlc_refugees_d6", "dlc_refugees_d10", "dlc_refugees_d16"), "taskseen:dlc_refugees_s_ev_d1_box | ach:dlc_refugees_d1", "the Donkey asks for help", null,
                St("Make and install a contraband box", "task:dlc_refugees_s_ev_d1_box | ach:dlc_refugees_d3", null),
                St("Send a cookbook and 5 red apples via the box", "ach:dlc_refugees_d3"),
                St("Send anti-money aphorisms and 5 faith", "ach:dlc_refugees_d6"),
                St("Battle horseshoes and iron unicorn horns (Krezvold assembles them) and a magic pumpkin (Clotho, 50 silver)", "ach:dlc_refugees_d10", "npc:npc_blacksmith"),
                St("2 white and 2 black paint, 5 Jelly of Incredible Power, then a donkey banner", "ach:dlc_refugees_d16")),

            G("gc_camp3", "Strengthened camp", "The refugee camp", GC, A("dlc_refugees_city_3_fin"), "ach:dlc_refugees_city_2_fin", "after the second camp stage",
                "Before you build the Viewing tower: kill the three golems (Exterminate!) and back up your save, because the ending choice follows.",
                St("Set up stakes around the camp", "task:dlc_refugees_city_3_1_stakes", Camp, "Refugee camp"),
                St("Make a rack of swords", "task:dlc_refugees_city_3_2_swords", Camp, "Refugee camp"),
                St("Build the viewing tower", "ach:dlc_refugees_city_3_fin", Camp, "Refugee camp")),

            G("gc_ending", "Lesser evil, and saving the refugees", "The vampire", GC, A("dlc_refugees_s40", "dlc_refugees_s46_or_s53"), "ach:dlc_refugees_s37 | ach:dlc_refugees_city_3_fin", "later in the vampire story",
                "The ending choice. The 'Sad Ending' (agree, then betray Beatrice) does NOT give Refugees are safe. This route refuses her. Back up your save first.",
                St("When Lady Beatrice makes her offer, refuse it", "ach:dlc_refugees_s40", "house_1"),
                St("Tell Koukol about Beatrice's plan and pick his LAST dialogue option", "task:dlc_refugees_s_ev_61_koukol | ach:dlc_refugees_s46_or_s53", "npc:npc_hunchback", "Mountain Fort, at night"),
                St("Meet Koukol the next night and pay him 3 gold", "task:dlc_refugees_s_ev_68_pay_koukol | ach:dlc_refugees_s46_or_s53", "npc:npc_hunchback", "Mountain Fort, at night"),
                St("Tell Teodoro the camp is safe", "ach:dlc_refugees_s46_or_s53", "refugee_camp_tent_1", "Refugee camp")),

            G("gc_paradise", "Paradise", "The refugee camp", GC, A("dlc_refugees_paradise"), "ach:dlc_refugees_city_3_fin", "after the camp is fortified", null,
                St("Pay back the Moneylender and finish every refugee's tasks", "ach:dlc_refugees_paradise", "npc:npc_refugee_moneylender", "Refugee camp")),

            // ---------------- Better Save Soul: the therapy ----------------
            G("bss_therapy1", "First therapy session", "Euric", BSS, A("dlc_souls_s_s_15", "dlc_souls_s_s_16_1"), "ach:dlc_souls_s_s_6b_2", "after Euric's room", null,
                St("Get a Sin shard by cleansing a soul at the Soul healer", "manual | ach:dlc_souls_s_s_15", SoulsRoom, "Souls room"),
                St("Build the Human soul healing upgrade and the Healing from pride extension (tech tree)", "manual | ach:dlc_souls_s_s_15", SoulsRoom, "Souls room", "Upgrade: 4 planks, 4 nails, 2 complex iron parts. Extension: 1 conical flask, 2 simple iron parts."),
                St("Write to Vagner at the Royal Services box for an ode (1 Pen and ink), then wait a day", "task:dlc_souls_s11_2 | ach:dlc_souls_s_s_15", RoyalBox, "Royal Services box"),
                St("Read the ode to the Bishop with a sin shard in your bag", "ach:dlc_souls_s_s_15", "npc:npc_bishop", "Church"),
                St("Go back to Euric", "ach:dlc_souls_s_s_16_1", "npc:npc_euric", "Souls room")),

            G("bss_therapy2", "Second therapy session", "Euric", BSS, A("dlc_souls_s_s_22", "dlc_souls_s_s_24", "dlc_souls_s_s_25"), "ach:dlc_souls_s_s_16_1", "a day after the first session",
                "The Merchant's curse has to be cured before he'll take the sauce.",
                St("Build the Healing from wrath and gluttony extensions", "manual | ach:dlc_souls_s_s_22", SoulsRoom, "Souls room"),
                St("Bring Clotho 2 honey for the witch's ash", "task:dlc_souls_s21 | ach:dlc_souls_s_s_22", "npc:npc_witch", "Swamp"),
                St("Show the Inquisitor the ash, with a sin shard in your bag", "ach:dlc_souls_s_s_22", "npc:npc_inquisitor", "Witch Hill"),
                St("Make the Mysterious food sauce at the church workbench", "task:dlc_souls_s23_1 | ach:dlc_souls_s_s_24", ChurchDesk, "Church", "1 seed oil, 2 chicken eggs, 1 salt"),
                St("Give the sauce to the Merchant, with a sin shard in your bag", "ach:dlc_souls_s_s_24", "npc:npc_merchant"),
                St("Go back to Euric", "ach:dlc_souls_s_s_25", "npc:npc_euric", "Souls room")),

            G("bss_therapy3", "Third therapy session", "Euric", BSS, A("dlc_souls_s_s_30", "dlc_souls_s_s_31", "dlc_souls_s_s_33", "dlc_souls_s_s_34"), "ach:dlc_souls_s_s_25", "a day after the second session", null,
                St("Build the Healing from sloth, lust and envy extensions", "manual | ach:dlc_souls_s_s_30", SoulsRoom, "Souls room"),
                St("Ask the Astrologer about his day, with a sin shard", "ach:dlc_souls_s_s_30", "npc:npc_astrologer", "Lighthouse"),
                St("Ask Ms Charm about dance lessons, with a sin shard", "ach:dlc_souls_s_s_31", "npc:npc_actress", "Dead Horse tavern"),
                St("Share Euric's rumor with Snake, with a sin shard", "ach:dlc_souls_s_s_33", "npc:npc_cultist", "Cellar"),
                St("Go back to Euric with the three charged shards", "ach:dlc_souls_s_s_34", "npc:npc_euric", "Souls room")),

            G("bss_village", "Help the villagers", "Euric", BSS, A("dlc_souls_s_s_35", "dlc_souls_s_s_41"), "ach:dlc_souls_s_s_34", "after the third session", null,
                St("Ask Euric how he feels, then sleep: the villagers wake you", "ach:dlc_souls_s_s_35", "npc:npc_euric", "Souls room"),
                St("Fix the table at the Dead Horse tavern and Krezvold's toilet door", "task:dlc_souls_s37 | ach:dlc_souls_s_s_41", DeadHorse, "Village",
                    "Table: 4 flitch, 5 nails, 2 complex iron parts. Door: 2 planks, 4 nails, 1 wood repair kit."),
                St("Fix Adam's potter's wheel, the egg basket and the Beekeeper's two hives", "task:dlc_souls_s38_6 | ach:dlc_souls_s_s_41", "egg_seller", "Village",
                    "Wheel: 2 flitch, 1 stone, 3 nails. Basket: 2 sticks, 1 wood repair kit. Each hive: 2 flitch, 3 nails, 5 bees."),
                St("Fix the Farmer's lantern and give Rosa 4 ash to wash the cow", "task:dlc_souls_s39_4 | ach:dlc_souls_s_s_41", "npc:npc_farmer", "Farm", "Lantern: 2 stone, 2 simple iron parts, 1 glass."),
                St("Clean up outside the Dead Horse, fix the clothesline and clear the garbage at the Town's southern border", "ach:dlc_souls_s_s_41", DeadHorse, "Village", "Clothesline: 2 sticks, 2 hemp rope.")),

            G("bss_smiler", "Return to the beginning", "Euric", BSS, A("dlc_souls_s_s_46"), "ach:dlc_souls_s_s_41", "after the village repairs",
                "Back up your save before this one: you can lose the ghost.",
                St("Talk to Smiler", "task:dlc_souls_s42 | ach:dlc_souls_s_s_46", "npc:npc_smiler", "Souls room"),
                St("Ask Snake about the Keeper's Book, then Gerry", "task:dlc_souls_s43 | ach:dlc_souls_s_s_46", Gerry, "Morgue"),
                St("Search Gerry's crate: the missing pages are in the gravedigger's book", "task:dlc_souls_s44 | ach:dlc_souls_s_s_46", Gerry, "Morgue"),
                St("Give Smiler the pages and send him through the portal", "ach:dlc_souls_s_s_46", "npc:npc_smiler", "Souls room")),

            // ---------------- the ending: last ----------------
            G("portal", "Back home", "The ending", Base, A("hidden_portal"), "ach:hidden_imyourfather & ach:hidden_act_astro & ach:hidden_merch_bish", "after the three big NPC stories",
                "This is the main story's ending. Do it last and back up your save first.",
                St("Ask Snake to help you find the six magical items", "task:player_items", "npc:npc_cultist", "Cellar"),
                St("Craft the Spirit Laser from the six items", "task:player_gun | task:player_laser", ChurchDesk),
                St("Get the Inquisitor to remove the guard from the portal", "task:inquisitor_guard", "npc:npc_inquisitor", "Witch Hill"),
                St("Activate the portal on Witch Hill", "ach:hidden_portal", Portal, "Witch Hill")),
        };
    }
}
