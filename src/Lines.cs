using System;
using System.Collections.Generic;
using System.Linq;

namespace GKQuestHelper
{
    /// <summary>
    /// Which dialogue line moves which task, who has it, how much relationship it needs and which lines open it.
    /// Read out of the game's own dialogue scripts (ids only: the wording comes from the game at runtime).
    /// The guide uses it to name the exact line to pick, and to send you to the talk that opens a line you don't have yet.
    /// </summary>
    public static class Lines
    {
        public class Line { public string Id, Npc; public int Rel; public string[] OpenedBy, Pay; }

        static readonly Dictionary<string, Line> All = new Dictionary<string, Line>();
        /// <summary>task or achievement id -> lines that complete it; "+task" -> lines that give it to you</summary>
        static readonly Dictionary<string, string[]> Results = new Dictionary<string, string[]>();

        static Lines()
        {
            foreach (var row in Data.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = row.Split('|');
                if (p[0] == "L") All[p[1]] = new Line { Id = p[1], Npc = p[2], Rel = int.Parse(p[3]), OpenedBy = Split(p[4]), Pay = p[5].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries) };
                else if (p[0] == "F") Results[p[1]] = Split(p[2]);
            }
        }

        static string[] Split(string s) => s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        public static bool IsOpen(string id, Ctx c) => c.Phrases.Contains(id) && !c.Said.Contains(id);

        /// <summary>The lines that would meet the first way of finishing this condition, leaving out parts already met.</summary>
        static List<Line> For(string cond, Ctx c)
        {
            var list = new List<Line>();
            foreach (var raw in (cond ?? "").Split('|')[0].Split('&'))
            {
                var t = raw.Trim();
                int i = t.IndexOf(':');
                if (i < 0 || t[0] == '!' || c.Eval(t)) continue;
                string k = t.Substring(0, i), v = t.Substring(i + 1);
                IEnumerable<string> ids = new string[0];
                if (k == "task" || k == "ach") ids = Results.TryGetValue(v, out var r) ? r : ids;
                else if (k == "taskseen") ids = Results.TryGetValue("+" + v, out var r) ? r : ids;
                else if (k == "phrase") ids = All.TryGetValue(v, out var l) ? l.OpenedBy : ids;
                foreach (var id in ids) if (All.TryGetValue(id, out var l)) list.Add(l);
            }
            return list;
        }

        /// <summary>The line that finishes this step, when you have it right now and can pay what it costs.</summary>
        public static Line Ready(GStep st, Ctx c) => For(st.Done, c).FirstOrDefault(l => IsOpen(l.Id, c) && CanPay(l) && (l.Rel <= 0 || Relation(l.Npc) < 0 || Relation(l.Npc) >= l.Rel));
        /// <summary>The game has a talk that finishes this step (whether or not you have the line yet).</summary>
        public static bool ByTalk(GStep st, Ctx c) => For(st.Done, c).Count > 0;

        /// <summary>
        /// The talk this step needs. direct = you have the line that finishes it; otherwise it is an earlier line that leads there.
        /// Null when no talk is known, or the way there is blocked by something other than a talk.
        /// </summary>
        public static Line Next(GStep st, Ctx c, out bool direct)
        {
            direct = true;
            var want = For(st.Done, c);
            var open = want.FirstOrDefault(l => IsOpen(l.Id, c));
            if (open != null) return open;
            // a step that waits for a line of the very person it sends you to is about picking that line
            foreach (var a in (st.Avail ?? "").Split('|'))
                if (a.Trim().StartsWith("phrase:") && All.TryGetValue(a.Trim().Substring(7), out var own) && IsOpen(own.Id, c) && st.Target == "npc:" + own.Npc) return own;
            direct = false;
            if (want.Count == 0 && !c.Eval(Walkthrough.AvailOf(st))) want = For(Walkthrough.AvailOf(st), c);
            var seen = new HashSet<string>();
            var queue = new Queue<Line>(want);
            while (queue.Count > 0)
            {
                var l = queue.Dequeue();
                if (!seen.Add(l.Id) || c.Said.Contains(l.Id)) continue;     // a line you've used can't be used again
                if (IsOpen(l.Id, c)) { if (CanPay(l)) return l; continue; }     // no use sending you there empty-handed
                foreach (var id in l.OpenedBy) if (All.TryGetValue(id, out var o)) queue.Enqueue(o);
            }
            return null;
        }

        public static bool CanPay(Line l)
        {
            try
            {
                foreach (var x in l.Pay)
                {
                    var p = x.Split('*');
                    if (Math.Max(MainGame.me.player.data.GetTotalCount(p[0], true), Howto.Count(p[0])) < int.Parse(p[1])) return false;
                }
                return true;
            }
            catch { return l.Pay.Length == 0; }
        }

        public static string Say(Line l) => "'" + Text.LOr(l.Id, "the new line") + "'";
        public static string Who(Line l) => l.Npc == "crafting_skull_3" ? "Gerry" : l.Npc == "npc_royal_box" ? "the Royal Services box" : Text.LOr(l.Npc, Text.Humanize(l.Npc));

        /// <summary>Your relationship with someone, or -1 when it can't be read.</summary>
        public static int Relation(string npc)
        {
            try { return WorldGameObject.GetRelation(npc); } catch { return -1; }
        }

        const string Data = @"
L|@actor_inspiration|npc_actor|0|@actor_song|infusion*1
L|@actor_song|npc_actor|0|@actress_title|
L|@actress_ jewelry|npc_actress|0|@actress_marketing|bijouterie_gold*1
L|@actress_ song_done|npc_actress|0|@actress_title|actors_song*1
L|@actress_father|npc_actress|50|@astrologer_charm|
L|@actress_lute_done|npc_actress|0|@actress_story_gold|alice_paper*1
L|@actress_marketing|npc_actress|40||
L|@actress_money_back|npc_actress|0||
L|@actress_parfume_ready|npc_actress|0|@actress_money_back|parfum_1*1
L|@actress_story_gold|npc_actress|0|@actress_parfume_ready|story:3*1
L|@actress_title|npc_actress|0|@actress_lute_done|aristocrat_paper*1
L|@advanced_gravestones|npc_refugee_coffin_maker|0|@refugee_undertaker_4|
L|@advanced_gravestones_2|npc_refugee_coffin_maker|0|@refugee_undertaker_4|
L|@astrolog_expedition|npc_astrologer|0|@astrologer_charm_know|
L|@astrologer_charm|npc_astrologer|0|@gypsy_esmeralda_again|
L|@astrologer_charm_know|npc_astrologer|0|@actress_ song_done|
L|@astrologer_charm_no|npc_astrologer|0|@actress_father|
L|@astrologer_fix|npc_astrologer|60|@astrologer_fix_mill|
L|@astrologer_fix_mill|npc_astrologer|0|@miller_fix_mill|
L|@astrologer_gold|npc_astrologer|0||book:book_hard:3*1
L|@astrologer_last_0|npc_astrologer|90|@astrologer_title|
L|@astrologer_necronamicon|npc_astrologer|40||
L|@astrologer_silver|npc_astrologer|0|@astrolog_expedition|book:book_hard:2*1
L|@astrologer_title|npc_astrologer|0||aristocrat_paper*1
L|@bishop_aristocrat|npc_bishop|0||aristocrat_paper*1
L|@bishop_final_ceremony|npc_bishop|90|@merchant_ceremony|
L|@bishop_invitation|npc_bishop|0|@merchant_ceremony|accepted_invitation*1
L|@bishop_magic_item|npc_bishop|0|@snake_items_give|
L|@chain_parfume|npc_mrs chain|0|@actress_money_back|
L|@clotho_give_food|npc_witch|0|@chain_parfume|picnic_basket*1
L|@clotho_resipe_done_1|npc_witch|0||pumpkin_crop:2*1
L|@cognac_about_1|crafting_skull_3|0||
L|@cory_iron_parts_1|npc_engineer|0||detail_1*12
L|@cory_nails_1|npc_engineer|0||nails*12
L|@cory_tavern_talking_1|npc_engineer|0||
L|@cory_tavern_talking_4b_2_d|npc_engineer|0|@cory_tavern_talking_1|
L|@cory_wooden_planks_1|npc_engineer|0||wooden_plank*12
L|@dig_land_purchase_1|npc_dig|0|@horadric_land_deal_1|
L|@dig_recipe_done_1|npc_dig|0||honey*5
L|@farmer_alisa|npc_farmer|0|@actress_story_gold|
L|@farmer_farm_1|npc_farmer|0||
L|@gerry_about_machine_1|crafting_skull_3|0||
L|@gerry_morgue_after_9cs_1|crafting_skull_3|0||
L|@gerry_tavern_ready_1|crafting_skull_3|0||
L|@give_blod_bucket|npc_cultist|0||pail_blood*1
L|@gypsy_esmeralda|npc_gypsy|0||
L|@gypsy_esmeralda_again|npc_gypsy|10|@gypsy_esmeralda|
L|@gypsy_recipe_done_1|npc_gypsy|0||fillet_fish:fillet_fish_red:2*4
L|@honey_cake|npc_refugee_cook|0|@refugee_cook_4|
L|@horadric_beer_1|npc_tavern owner|0||cup_beer:3*1
L|@horadric_land_buy_1|npc_tavern owner|0|@dig_land_purchase_1|
L|@horadric_land_buy_1_1|npc_tavern owner|0||
L|@horadric_land_deal_1|npc_tavern owner|0|@gerry_about_machine_1|
L|@in_lentils_we_trust|npc_refugee_cook|0|@refugee_cook_4|
L|@inquisitor_ceremony|npc_inquisitor|60||
L|@inquisitor_gypsy|npc_inquisitor|60|@gypsy_esmeralda|
L|@inquisitor_magic_item|npc_inquisitor|0|@snake_items_give|
L|@inquisitor_portal_done|npc_inquisitor|60|@inquisitor_portal_guard|
L|@inquisitor_portal_guard|npc_inquisitor|0||
L|@inquisitor_tent|npc_inquisitor|50||
L|@inquisitor_tent_ready|npc_inquisitor|0||
L|@inquisitor_wine_ready|npc_inquisitor|0||bottle_red_vine:2*10
L|@light_keeper_book|npc_light_keeper|0|@astrologer_necronamicon|
L|@light_keeper_recipe_1|npc_light_keeper|0||
L|@light_keeper_rode_1|npc_light_keeper|0||
L|@light_keeper_rode_done_1|npc_light_keeper|0|@light_keeper_rode_1|moth*6
L|@logger_recipe_1|npc_wood_cutter|0||axe_1*1
L|@merchant_actress|npc_merchant|0|@actress_ jewelry|
L|@merchant_ceremony|npc_merchant|90|@inquisitor_ceremony|
L|@merchant_magic_item|npc_merchant|0|@snake_items_give|
L|@milk_processing|npc_refugee_cook|0|@refugee_cook_4|
L|@miller_fix_mill|npc_miller|0|@farmer_alisa|
L|@miller_wheat_mill|npc_miller|0||wheat_crop*10
L|@refguee_s62_1|npc_hunchback|0||
L|@refugee_city_1_3_5|npc_marquis_teodoro_jr|0||
L|@refugee_city_3_1|npc_marquis_teodoro_jr|0||
L|@refugee_cook_2|npc_refugee_cook|0||
L|@refugee_cook_3|npc_refugee_cook|0||
L|@refugee_cook_4|npc_refugee_cook|0||
L|@refugee_d_7|npc_witch|0||pumpkin_crop:3*1
L|@refugee_d_7_money|npc_witch|0|@refugee_d_7|
L|@refugee_d_8|npc_blacksmith|0||details_pile*2
L|@refugee_d_8_12|npc_blacksmith|0|@refugee_d_8|
L|@refugee_d_9|npc_blacksmith|0||
L|@refugee_s26_2|npc_witch|0||
L|@refugee_s26_3|npc_marquis_teodoro_jr|0||
L|@refugee_s28_q1_1|npc_marquis_teodoro_jr|0||
L|@refugee_s28_q2_1|npc_marquis_teodoro_jr|0||
L|@refugee_s28_q3_1|npc_marquis_teodoro_jr|0|@refugee_s28_q1_1,@refugee_s28_q2_1|
L|@refugee_s28_q4_1|npc_marquis_teodoro_jr|0|@refugee_s28_q1_1,@refugee_s28_q2_1|
L|@refugee_s32|npc_shepherd|0||
L|@refugee_s34|npc_mrs chain|0||
L|@refugee_s34_11|npc_mrs chain|0|@refugee_s34|
L|@refugee_s34_horadric|npc_tavern owner|0|@refugee_s34_11|
L|@refugee_s42_1|npc_hunchback|0||
L|@refugee_s42_1_3|npc_hunchback|0|@refugee_s42_1|
L|@refugee_s42_2|npc_master_alarich|0||
L|@refugee_s45|npc_marquis_teodoro_jr|0||
L|@refugee_s46|npc_master_alarich|0||
L|@refugee_s48|npc_hunchback|0|@refugee_s42_1_3|
L|@refugee_s52|npc_tavern owner|0||
L|@refugee_s52_3|npc_tavern owner|0||
L|@refugee_s53|npc_marquis_teodoro_jr|0||
L|@refugee_s53_2_again|npc_marquis_teodoro_jr|0|@refugee_s53|
L|@refugee_s54|npc_master_alarich|0||
L|@refugee_s68|npc_hunchback|0|@refguee_s62_1|
L|@refugee_s68_10|npc_hunchback|0|@refugee_s68|
L|@refugee_s80|npc_hunchback|0||
L|@refugee_tanner_2|npc_refugee_tanner|0||
L|@refugee_tanner_3|npc_refugee_tanner|0||
L|@refugee_tanner_4_1|npc_refugee_tanner|0||
L|@refugee_tanner_4_2|npc_shepherds_wife|0|@refugee_tanner_3|
L|@refugee_undertaker_2_1|npc_refugee_coffin_maker|0||chisel:chisel_1*5
L|@refugee_undertaker_2_2|npc_refugee_coffin_maker|0||spike_1*10
L|@refugee_undertaker_3|npc_refugee_coffin_maker|0||
L|@refugee_undertaker_4|npc_refugee_coffin_maker|0|@refugee_undertaker_3|chisel:chisel_2:3*5
L|@refugees_city_2_1|npc_marquis_teodoro_jr|0||
L|@refugees_s12_q2_1|npc_master_alarich|0||
L|@refugees_s12_q3_1|npc_master_alarich|0|@refugees_s12_q2_1|
L|@refugees_s12_q4_1|npc_master_alarich|0||
L|@refugees_s12_q5_1|npc_master_alarich|0|@refugees_s12_q4_1|
L|@refugees_s12_q6_1|npc_master_alarich|0||
L|@refugees_s12_q7_1|npc_master_alarich|0|@refugees_s12_q6_1|
L|@refugees_s12_q9_1|npc_master_alarich|0|@refugees_s12_q3_1,@refugees_s12_q7_1|
L|@refugees_s15_1_1|npc_master_alarich|0||
L|@refugees_s15_1_2|npc_inquisitor|0||
L|@refugees_s15_3|npc_tavern owner|0||vampire_sunscreen*1
L|@refugees_s17|npc_witch|0||vampire_jaw*1
L|@refugees_s19_1|npc_master_alarich|0||
L|@refugees_s19_3|npc_shepherd|0||
L|@refugees_s20|crafting_skull_3|0||
L|@refugees_s21|crafting_skull_3|0||
L|@refugees_s24_1|npc_shepherd|0||
L|@refugees_s26_1|npc_marquis_teodoro_jr|0||
L|@refugees_s26_1_ready|npc_marquis_teodoro_jr|0|@refugees_s26_1|witchers_eye*1
L|@refugees_s7_1|npc_mrs chain|0||
L|@refugees_s7_1_explanations|npc_mrs chain|0|@refugees_s7_1_sorry|
L|@refugees_s7_1_sorry|npc_tavern owner|0|@refugees_s7_1|
L|@refugees_s7_2|npc_farmers son|0||
L|@refugees_s7_3|npc_shepherds_wife|0||
L|@refugees_s9_1|npc_marquis_teodoro_jr|0||
L|@refugees_s9_2|npc_master_alarich|0||
L|@refugees_s_ev_7_1_1|npc_astrologer|40|@refugees_s7_1_explanations|
L|@snake_1\u0441|npc_cultist|0||
L|@snake_aple|npc_cultist|0||
L|@snake_aple_get|npc_cultist|0|@snake_aple|golden_apple*1
L|@snake_buisnes|npc_cultist|0||
L|@snake_help|npc_cultist|0|@snake_necronomicon|
L|@snake_help_done|npc_cultist|0|@snake_help|
L|@snake_instrument|npc_cultist|0||
L|@snake_items|npc_cultist|0||
L|@snake_items_give|npc_cultist|60|@snake_items|
L|@snake_magic_item|npc_cultist|0||
L|@snake_nacklase_0|npc_cultist|0||
L|@snake_nacklase_again|npc_cultist|30|@snake_nacklase_0|
L|@snake_necronomicon|npc_cultist|0||necronomicon*1
L|@snake_sword|npc_cultist|0|@snake_help_done|sword_damask_gem*1
L|@souls_s_s10_ask|npc_tavern owner|0|@souls_s_s9_ask|
L|@souls_s_s11_ask|npc_euric|0|@souls_s_s10_ask|
L|@souls_s_s12_1_ask|npc_actor|0|@souls_s_s11_ask|
L|@souls_s_s12_2_ask|npc_royal_box|0|@souls_s_s11_ask|pen:ink_pen*1
L|@souls_s_s14_ask|npc_royal_box|0||
L|@souls_s_s15_ask|npc_bishop|0|@souls_s_s12_1_ask,@souls_s_s14_ask|
L|@souls_s_s16_1_ask|npc_euric|0|@souls_s_s15_ask|
L|@souls_s_s19_ask|npc_euric|0||
L|@souls_s_s20_1_ask|npc_euric|0|@souls_s_s19_ask|
L|@souls_s_s20_2_ask|npc_euric|0|@souls_s_s19_ask|
L|@souls_s_s21_ask|npc_witch|0|@souls_s_s20_1_ask|
L|@souls_s_s21_ask_2|npc_witch|0|@souls_s_s21_ask|honey*2
L|@souls_s_s22_ask|npc_inquisitor|0|@souls_s_s21_ask_2|
L|@souls_s_s23_ask|npc_witch|0|@souls_s_s20_2_ask|
L|@souls_s_s24_ask|npc_merchant|0||
L|@souls_s_s28_ask|npc_euric|0||
L|@souls_s_s29_1_1_ask|npc_euric|0|@souls_s_s28_ask|
L|@souls_s_s29_1_2_ask|npc_euric|0|@souls_s_s28_ask|
L|@souls_s_s29_1_3_ask|npc_euric|0|@souls_s_s28_ask|
L|@souls_s_s2_1_ask|crafting_skull_3|0|@souls_s_s2_ask|
L|@souls_s_s2_ask|crafting_skull_3|0||
L|@souls_s_s30_ask|npc_astrologer|0|@souls_s_s29_1_1_ask|sin_shard*1
L|@souls_s_s31_ask|npc_actress|0|@souls_s_s29_1_2_ask|sin_shard*1
L|@souls_s_s33_ask|npc_cultist|0|@souls_s_s29_1_3_ask|
L|@souls_s_s34_ask|npc_euric|0||
L|@souls_s_s36_ask|npc_tavern owner|0||
L|@souls_s_s37_ask|npc_blacksmith|0|@souls_s_s36_ask|
L|@souls_s_s38_ask_1|npc_tavern owner|0||
L|@souls_s_s38_ask_2|npc_potter|0|@souls_s_s38_ask_1|
L|@souls_s_s38_ask_3|npc_beekeeper|0|@souls_s_s38_ask_1|
L|@souls_s_s39_ask_1|npc_tavern owner|0||
L|@souls_s_s39_ask_2|npc_shepherds_wife|0|@souls_s_s39_ask_1|
L|@souls_s_s39_ask_3|npc_shepherds_wife|0|@souls_s_s39_ask_2|ash*4
L|@souls_s_s40_ask|npc_tavern owner|0|@souls_s_s39_ask_3|
L|@souls_s_s41_ask|npc_tavern owner|0||
L|@souls_s_s41_ask_2|npc_carpenter|0|@souls_s_s41_ask|
L|@souls_s_s43_ask|npc_cultist|0||
L|@souls_s_s44_ask|crafting_skull_3|0|@souls_s_s43_ask|
L|@souls_s_s46_ask|npc_smiler|0||
L|@souls_s_s4_4_ask|npc_smiler|0|@souls_s_s4_ask_4|
L|@souls_s_s4_4_ask_2|npc_smiler|0|@souls_s_s4_4_ask|dessert:pie_1*1
L|@souls_s_s4_4_ask_3|npc_smiler|0|@souls_s_s4_4_ask_2|
L|@souls_s_s4_4_ask_4|npc_smiler|0|@souls_s_s4_4_ask_3|
L|@souls_s_s4_ask_4|npc_euric|0||
L|@souls_s_s6_a_ask|npc_euric|0||seed_oil*1
L|@souls_s_s6_a_repaired_ask|npc_euric|0||
L|@souls_s_s6_b_1_ask|crafting_skull_3|0||gerry_tooth*1
L|@souls_s_s8_ask|npc_smiler|0||
L|@souls_s_s8_ask_2|npc_euric|0|@souls_s_s8_ask|
L|@souls_s_s8_ask_3|npc_smiler|0|@souls_s_s8_ask_2|
L|@souls_s_s9_ask|npc_smiler|0||
L|@stone_statues|npc_refugee_coffin_maker|0||
L|@tech_bag_alchemy|npc_refugee_tanner|0|@refugee_tanner_4_1|
L|@tech_bag_farming|npc_refugee_tanner|0|@refugee_tanner_4_1|
L|@tech_bag_fishing|npc_refugee_tanner|0|@refugee_tanner_4_1|
L|@tech_bag_tools|npc_refugee_tanner|0||
L|@tr_quest_10_honey_found_1|npc_beekeeper|0||honey_barrel*1
L|@tr_quest_10_logger_plaster_1|npc_wood_cutter|0|@tr_quest_10_honey_found_1|honey_plaster*1
L|@tr_quest_11_adam_after_ghost_1|npc_potter|0||
L|@tr_quest_11_adam_postsherds_1|npc_potter|0||
L|@tr_quest_11_tavern_40_done_1|npc_potter|0|@tr_quest_11_adam_postsherds_1|
L|@tr_quest_12_after_first_rat_race_1|npc_cultist|0||
L|@tr_quest_12_curtains|npc_wood_cutter|0||curtain_blue*4
L|@tr_quest_12_lighthouse_am_1|npc_light_keeper|0||
L|@tr_quest_12_snake_asking_1|npc_cultist|0|@tr_quest_12_lighthouse_am_1|
L|@tr_quest_12_snake_asking_1_alias|npc_cultist|90|@tr_quest_12_snake_asking_1|
L|@tr_quest_13_research_1|npc_astrologer|0|@astrolog_expedition|
L|@tr_quest_14_after_tavern_improve_1|npc_hunchback|0||
L|@tr_quest_14_help_koukol_1|npc_witch|0|@tr_quest_14_koukol_1|
L|@tr_quest_14_koukol_1|npc_hunchback|0||
L|@tr_quest_14_koukol_next_w_1|npc_hunchback|0||
L|@tr_quest_14_scroll_show_1|npc_hunchback|0|@tr_quest_14_help_koukol_1|scroll_for_hunchback*1
L|@tr_quest_15_about_ancient_keys_1|npc_potter|0||
L|@tr_quest_15_adam_vases_1|npc_potter|0|@tr_quest_15_about_ancient_keys_1|ceramic_3*3
L|@tr_quest_15_beekeeper_vase_1|npc_beekeeper|0|@tr_quest_15_merchant_vase_1|
L|@tr_quest_15_merchant_vase_1|npc_merchant|0|@tr_quest_15_adam_vases_1|
L|@tr_quest_15_poisoned_pie_1|npc_beekeeper|0||pie_with_poison*1
L|@tr_quest_15_vases_again_1|npc_potter|0|@tr_quest_15_poisoned_pie_1|vases_with_poison*1
L|@tr_quest_17_clotho_mother_1|npc_witch|0|@tr_quest_17_miller_mother_1|
L|@tr_quest_17_farmer_again_1|npc_farmer|0|@tr_quest_17_clotho_mother_1|
L|@tr_quest_17_farmer_once_more_9|npc_farmer|0||
L|@tr_quest_17_farmers_wife_1|npc_farmer|0||
L|@tr_quest_17_miller_mother_1|npc_miller|0|@tr_quest_17_son_mother_1|
L|@tr_quest_17_son_mother_1|npc_farmers son|0|@tr_quest_17_farmers_wife_1|
L|@tr_quest_18_baron_rat_1|npc_gypsy|0|@tr_quest_18_dig_rat_1|
L|@tr_quest_18_baron_rat_12|npc_gypsy|0|@tr_quest_18_baron_rat_1|
L|@tr_quest_18_dig_accept_rat_1|npc_dig|0|@tr_quest_18_baron_rat_12|rat_for_dig*1
L|@tr_quest_18_dig_rat_1|npc_hunchback|0|@tr_quest_18_keeper_rat_1|
L|@tr_quest_18_keeper_rat_1|npc_light_keeper|0|@tr_quest_18_priests_signet_1|
L|@tr_quest_18_priests_signet_1|npc_dig|0||
L|@tr_quest_4_carrot_done_1|npc_farmer|0|@tr_quest_4_success_date_6|
L|@tr_quest_4_clotho_carrot_1|npc_witch|0|@tr_quest_4_farmer_visit_1|
L|@tr_quest_4_cory_clot_date_1|npc_engineer|0|@tr_quest_4_clotho_carrot_1|
L|@tr_quest_4_deny_date_1|npc_witch|0|@tr_quest_4_tress_advice_1|
L|@tr_quest_4_farmer_visit_1|npc_farmer|0||
L|@tr_quest_4_lucrative_deal_1|npc_engineer|0|@tr_quest_4_tress_advice_1|
L|@tr_quest_4_success_date_1|npc_witch|0|@tr_quest_4_lucrative_deal_1|
L|@tr_quest_4_success_date_6|npc_witch|0|@tr_quest_4_deny_date_1,@tr_quest_4_success_date_1|carrot_crop*1
L|@tr_quest_4_tress_advice_1|npc_carpenter|0|@tr_quest_4_cory_clot_date_1|
L|@tr_quest_6_anc_lock_1|npc_miller|0||
L|@tr_quest_6_miller_inv_1|npc_miller|0||millers_invitation*1
L|@tr_quest_7_about_booze_again_1|npc_cultist|70|@tr_quest_7_snake_booze_1|
L|@tr_quest_7_booze_1|npc_dig|0|@tr_quest_7_cake_1|bottle_booz_xxx*1
L|@tr_quest_7_booze_after_week_1|npc_cultist|0||
L|@tr_quest_7_cake_1|npc_dig|0||
L|@tr_quest_7_snake_booze_1|npc_cultist|0|@tr_quest_7_cake_1|
L|@tr_quest_8_cory_dagger_1|npc_engineer|0||
L|@tr_quest_8_krez_after_charm_1|npc_blacksmith|0|@tr_quest_8_singing_charm_8|
L|@tr_quest_8_krezvold_dgr_1|npc_blacksmith|0||
L|@tr_quest_8_logger_dagger_1|npc_wood_cutter|0||
L|@tr_quest_8_singing_charm_1|npc_actress|0|@tr_quest_8_krezvold_dgr_1|
L|@tr_quest_8_singing_charm_8|npc_actress|0|@tr_quest_8_singing_charm_1|
L|@tr_quest_8_tress_dagger_1|npc_carpenter|0|@tr_quest_8_cory_dagger_1|
L|@tr_quest_about_trip_1|npc_tavern owner|0||
L|@tr_quest_ch_stat_1|npc_mrs chain|0|@tr_quest_hor_stat_1|
L|@tr_quest_fl_pay5slv|npc_farmer|0|@tr_quest_fl_snitch_1|
L|@tr_quest_fl_snitch_1|npc_farmer|0|@tr_quest_wine_fl_ferm_son_1|
L|@tr_quest_hor_stat_1|npc_tavern owner|0||
L|@tr_quest_horadrics_secret_1|npc_mrs chain|0|@tr_quest_krezvold_once_more_1|
L|@tr_quest_krezvold_once_more_1|npc_blacksmith|0|@tr_quest_krezvold_trip_1|
L|@tr_quest_krezvold_trip_1|npc_blacksmith|0|@tr_quest_about_trip_1|
L|@tr_quest_wine_fl_ferm_son_1|npc_farmers son|0||
L|@vegetable_set|npc_refugee_cook|0|@refugee_cook_4|
F|+actor_song|@actor_song
F|+actress_Vagner|@actress_ song_done
F|+actress_alisa|@actress_story_gold
F|+actress_aristocrat|@actress_lute_done
F|+actress_parfume|@actress_money_back
F|+actress_song|@actress_title
F|+actress_story|@actress_parfume_ready
F|+astrologer_daghter|@astrologer_charm
F|+astrologer_find_help|@actress_ song_done
F|+astrologer_help|@astrologer_charm_no
F|+astrologer_sbook|@astrolog_expedition
F|+baron_help|@gypsy_esmeralda
F|+bishop_invitation_2|@inquisitor_ceremony
F|+dlc_refugees_city_1_3_well_2|@refugee_city_1_3_5
F|+dlc_refugees_city_2_1_campfire|@refugees_city_2_1
F|+dlc_refugees_city_2_1_tent|@refugees_city_2_1
F|+dlc_refugees_city_2_1_warehouse|@refugees_city_2_1
F|+dlc_refugees_city_3_1_stakes|@refugee_city_3_1
F|+dlc_refugees_city_cook_1_2|@refugee_cook_2
F|+dlc_refugees_city_cook_3|@refugee_cook_3
F|+dlc_refugees_city_tanner_2|@refugee_tanner_2
F|+dlc_refugees_city_tanner_3_1|@refugee_tanner_3
F|+dlc_refugees_city_tanner_3_2|@refugee_tanner_3
F|+dlc_refugees_city_tanner_3_3|@refugee_tanner_3
F|+dlc_refugees_city_und_2|@refugee_undertaker_2_1
F|+dlc_refugees_city_und_3|@refugee_undertaker_3
F|+dlc_refugees_s_ev_50_tedoro|@refugee_s48
F|+dlc_refugees_s_ev_52_apple|@refugee_s52
F|+dlc_refugees_s_ev_62_1|@refguee_s62_1
F|+dlc_refugees_s_ev_68_pay_koukol|@refugee_s68
F|+dlc_refugees_s_ev_68_teodoro|@refugee_s68
F|+dlc_refugees_s_ev_d7_money|@refugee_d_7
F|+dlc_refugees_s_ev_d8_parts|@refugee_d_8_12
F|+dlc_souls_s10|@souls_s_s10_ask
F|+dlc_souls_s11_1|@souls_s_s11_ask
F|+dlc_souls_s11_2|@souls_s_s11_ask
F|+dlc_souls_s12_1|@souls_s_s12_1_ask,@souls_s_s14_ask
F|+dlc_souls_s12_2|@souls_s_s12_2_ask
F|+dlc_souls_s15|@souls_s_s15_ask
F|+dlc_souls_s16_1|@souls_s_s16_1_ask
F|+dlc_souls_s19_2|@souls_s_s19_ask
F|+dlc_souls_s2|@souls_s_s2_ask
F|+dlc_souls_s20_1|@souls_s_s20_1_ask
F|+dlc_souls_s20_2_1|@souls_s_s20_2_ask
F|+dlc_souls_s21|@souls_s_s21_ask
F|+dlc_souls_s21_2|@souls_s_s21_ask_2
F|+dlc_souls_s23_1|@souls_s_s23_ask
F|+dlc_souls_s28_2|@souls_s_s28_ask
F|+dlc_souls_s29_1|@souls_s_s29_1_1_ask
F|+dlc_souls_s29_2|@souls_s_s29_1_2_ask
F|+dlc_souls_s29_3|@souls_s_s29_1_3_ask
F|+dlc_souls_s2_1|@souls_s_s2_1_ask
F|+dlc_souls_s36_1|@souls_s_s36_ask
F|+dlc_souls_s36_2|@souls_s_s36_ask
F|+dlc_souls_s37|@souls_s_s37_ask
F|+dlc_souls_s38_2|@souls_s_s38_ask_1
F|+dlc_souls_s38_3|@souls_s_s38_ask_1
F|+dlc_souls_s38_4|@souls_s_s38_ask_1
F|+dlc_souls_s38_5|@souls_s_s38_ask_2
F|+dlc_souls_s38_6|@souls_s_s38_ask_3
F|+dlc_souls_s39_2|@souls_s_s39_ask_1
F|+dlc_souls_s39_3|@souls_s_s39_ask_1
F|+dlc_souls_s39_4|@souls_s_s39_ask_2
F|+dlc_souls_s39_5|@souls_s_s39_ask_3
F|+dlc_souls_s4|@souls_s_s4_ask_4
F|+dlc_souls_s40_1|@souls_s_s40_ask
F|+dlc_souls_s40_2|@souls_s_s40_ask
F|+dlc_souls_s40_3|@souls_s_s40_ask
F|+dlc_souls_s41|@souls_s_s41_ask
F|+dlc_souls_s43|@souls_s_s43_ask
F|+dlc_souls_s44|@souls_s_s44_ask
F|+dlc_souls_s4_3|@souls_s_s4_ask_4
F|+dlc_souls_s4_4|@souls_s_s4_4_ask
F|+dlc_souls_s6_a_1|@souls_s_s6_a_ask
F|+dlc_souls_s8_2|@souls_s_s8_ask
F|+dlc_souls_s8_3|@souls_s_s8_ask_2
F|+dlc_souls_s8_4|@souls_s_s8_ask_2
F|+dlc_souls_s8_5|@souls_s_s8_ask_3
F|+dlc_souls_s9_2|@souls_s_s9_ask
F|+dlc_stories_2nd_dagger|@tr_quest_8_krez_after_charm_1
F|+dlc_stories_baron_rat|@tr_quest_18_dig_rat_1
F|+dlc_stories_belt_to_gerry|@tr_quest_10_logger_plaster_1
F|+dlc_stories_big_carrot_done|@tr_quest_4_success_date_6
F|+dlc_stories_booze_after_week|@tr_quest_7_about_booze_again_1
F|+dlc_stories_booze_for_dig|@tr_quest_7_cake_1
F|+dlc_stories_bring_amulet_to_gerry|@tr_quest_12_after_first_rat_race_1
F|+dlc_stories_bring_booze_dig|@tr_quest_7_booze_after_week_1
F|+dlc_stories_bring_pickaxe_tg|@tr_quest_14_after_tavern_improve_1
F|+dlc_stories_bring_postherds|@tr_quest_11_adam_after_ghost_1
F|+dlc_stories_bring_ring|@tr_quest_17_farmer_once_more_9
F|+dlc_stories_bring_scroll|@tr_quest_14_help_koukol_1
F|+dlc_stories_bring_vase_ta|@tr_quest_15_about_ancient_keys_1
F|+dlc_stories_buy_vase_from_bk|@tr_quest_15_merchant_vase_1
F|+dlc_stories_buy_vase_from_m|@tr_quest_15_adam_vases_1
F|+dlc_stories_carrot_to_clotho|@tr_quest_4_farmer_visit_1
F|+dlc_stories_clotho_mother|@tr_quest_17_miller_mother_1
F|+dlc_stories_cory_dagger|@tr_quest_8_logger_dagger_1
F|+dlc_stories_dagger_to_gerry|@tr_quest_8_krez_after_charm_1
F|+dlc_stories_date_deny|@tr_quest_4_tress_advice_1
F|+dlc_stories_date_success|@tr_quest_4_lucrative_deal_1
F|+dlc_stories_dig_bee_poison|@tr_quest_15_beekeeper_vase_1
F|+dlc_stories_farmer_mother_2|@tr_quest_17_clotho_mother_1
F|+dlc_stories_farmer_once_more|@tr_quest_17_farmer_again_1
F|+dlc_stories_farmer_rat|@tr_quest_18_priests_signet_1
F|+dlc_stories_gerry_statuette|@tr_quest_horadrics_secret_1
F|+dlc_stories_goal_10g_cory|@cory_tavern_talking_1
F|+dlc_stories_goal_buy_land|@dig_land_purchase_1
F|+dlc_stories_goal_dig_land|@horadric_land_deal_1
F|+dlc_stories_goal_gerry_meeting|@gerry_tavern_ready_1
F|+dlc_stories_goal_hite_cory|@horadric_land_buy_1_1
F|+dlc_stories_goal_land_horadric|@gerry_about_machine_1
F|+dlc_stories_goal_next_day_cory|@cory_wooden_planks_1
F|+dlc_stories_goal_soil_piles|@cognac_about_1
F|+dlc_stories_help_koukol|@tr_quest_14_koukol_1
F|+dlc_stories_horadrics_secret|@tr_quest_krezvold_once_more_1
F|+dlc_stories_improve_tavern|@tr_quest_14_koukol_next_w_1
F|+dlc_stories_koukol_next_week|@tr_quest_14_scroll_show_1
F|+dlc_stories_koukol_rat|@tr_quest_18_keeper_rat_1
F|+dlc_stories_krezvold_after_charm|@tr_quest_8_singing_charm_8
F|+dlc_stories_krezvold_trip|@tr_quest_about_trip_1
F|+dlc_stories_krezvold_trip_once_more|@tr_quest_krezvold_trip_1
F|+dlc_stories_lockpick_to_gerry|@tr_quest_6_miller_inv_1
F|+dlc_stories_logger_plaster|@tr_quest_10_honey_found_1
F|+dlc_stories_lucrative_deal|@tr_quest_4_tress_advice_1
F|+dlc_stories_medallion_for_gerry|@tr_quest_7_booze_1
F|+dlc_stories_miller_mother|@tr_quest_17_son_mother_1
F|+dlc_stories_miller_territory|@tr_quest_6_anc_lock_1
F|+dlc_stories_organize_rat_race|@tr_quest_12_snake_asking_1_alias
F|+dlc_stories_persuade_charm|@tr_quest_8_krezvold_dgr_1
F|+dlc_stories_rat_for_dig|@tr_quest_18_baron_rat_12
F|+dlc_stories_save_adam|@tr_quest_11_tavern_40_done_1
F|+dlc_stories_signet_to_gerry|@tr_quest_18_dig_accept_rat_1
F|+dlc_stories_son_mother|@tr_quest_17_farmers_wife_1
F|+dlc_stories_statuette_chain|@tr_quest_hor_stat_1
F|+dlc_stories_steal_amulet|@tr_quest_12_lighthouse_am_1
F|+dlc_stories_suggest_cory|@tr_quest_4_clotho_carrot_1
F|+dlc_stories_tavern_enhance|@tr_quest_11_adam_postsherds_1
F|+dlc_stories_tress_advice|@tr_quest_4_cory_clot_date_1
F|+dlc_stories_tress_dagger|@tr_quest_8_cory_dagger_1
F|+dlc_stories_vases_to_adam|@tr_quest_15_poisoned_pie_1
F|+dlc_stories_wine_fl_5slv|@tr_quest_fl_snitch_1
F|+dlc_stories_wine_fl_to_gerry|@tr_quest_wine_fl_ferm_son_1
F|+inquisitor_tent|@inquisitor_tent
F|+lightkeeper_moth|@light_keeper_rode_1
F|+s_ev_12_bring_blood|@refugees_s12_q9_1
F|+s_ev_17_tinctures|@refugees_s17
F|+s_ev_20_about_queen|@refugees_s20
F|+s_ev_21_take_hair|@refugees_s21
F|+s_ev_26_1_survey|@refugees_s26_1
F|+s_ev_26_1_take_eye|@refugees_s26_1
F|+s_ev_26_3_teodoro_ask|@refugee_s26_3
F|+s_ev_34_ask_horadric|@refugee_s34_11
F|+s_ev_34_find_chain|@refugee_s34_horadric
F|+s_ev_42_1_koukol|@refugee_s42_1_3
F|+s_ev_7_1_astrologer|@refugees_s7_1_explanations
F|+s_ev_7_1_explanations|@refugees_s7_1_sorry
F|+s_ev_7_1_say_sorry|@refugees_s7_1
F|+s_ev_9_2_night_wait|@refugees_s9_2
F|+snake_aple|@snake_aple
F|+snake_back|@snake_sword
F|+snake_dark|@snake_aple_get
F|+snake_help|@snake_necronomicon
F|+snake_stars|@snake_help
F|+snake_sword|@snake_help_done
F|actor_song|@actor_inspiration
F|actress_alisa|@actress_lute_done
F|actress_aristocrat|@actress_title
F|actress_necklace|@actress_money_back
F|actress_parfume|@actress_parfume_ready
F|actress_song|@actress_ song_done
F|actress_story|@actress_story_gold
F|astrologer_aristocrat|@astrologer_title
F|astrologer_baron|@astrologer_charm
F|astrologer_daghter|@astrologer_charm_no
F|astrologer_find_help|@astrologer_charm_know
F|astrologer_gbook|@astrologer_gold
F|astrologer_help|@astrologer_charm_know
F|astrologer_sbook|@astrologer_silver,@tr_quest_13_research_1
F|baron_help|@inquisitor_gypsy
F|bishop_invitation_1|@inquisitor_ceremony
F|bishop_invitation_2|@bishop_invitation
F|clotho_pumpkin|@clotho_resipe_done_1
F|dig_honey|@dig_recipe_done_1
F|dlc_refugees_city_cook_1_1|@refugee_cook_2
F|dlc_refugees_city_cook_1_2|@refugee_cook_3
F|dlc_refugees_city_tanner_3_2|@refugee_tanner_4_2
F|dlc_refugees_city_und_1_1|@refugee_undertaker_2_1
F|dlc_refugees_city_und_1_2|@refugee_undertaker_2_2
F|dlc_refugees_city_und_3|@refugee_undertaker_4
F|dlc_refugees_cook|@refugee_cook_4
F|dlc_refugees_s12|@refugees_s12_q9_1
F|dlc_refugees_s15_3|@refugees_s15_3
F|dlc_refugees_s_ev_45_alaric|@refugee_s46
F|dlc_refugees_s_ev_51_horadric|@refugee_s52
F|dlc_refugees_s_ev_52_gold|@refugee_s52_3
F|dlc_refugees_s_ev_52_rescue|@refugee_s53_2_again
F|dlc_refugees_s_ev_53_bye|@refugee_s54
F|dlc_refugees_s_ev_61_koukol|@refguee_s62_1
F|dlc_refugees_s_ev_62_1|@refugee_s68
F|dlc_refugees_s_ev_68_koukol|@refugee_s80
F|dlc_refugees_s_ev_68_pay_koukol|@refugee_s68_10
F|dlc_refugees_s_ev_d6_krezvold|@refugee_d_8
F|dlc_refugees_s_ev_d6_pumpkin_enchant|@refugee_d_7
F|dlc_refugees_s_ev_d7_money|@refugee_d_7_money
F|dlc_refugees_s_ev_d8_parts|@refugee_d_9
F|dlc_refugees_tanner|@refugee_tanner_4_1
F|dlc_refugees_undertaker|@refugee_undertaker_4
F|dlc_souls_s1|@souls_s_s2_1_ask
F|dlc_souls_s10|@souls_s_s11_ask
F|dlc_souls_s11_1|@souls_s_s12_1_ask
F|dlc_souls_s11_2|@souls_s_s12_2_ask
F|dlc_souls_s12_1|@souls_s_s15_ask
F|dlc_souls_s12_2|@souls_s_s14_ask
F|dlc_souls_s15|@souls_s_s16_1_ask
F|dlc_souls_s19_1|@souls_s_s19_ask
F|dlc_souls_s2|@souls_s_s2_1_ask
F|dlc_souls_s20_1|@souls_s_s21_ask
F|dlc_souls_s20_2_1|@souls_s_s23_ask
F|dlc_souls_s21|@souls_s_s21_ask_2
F|dlc_souls_s21_2|@souls_s_s22_ask
F|dlc_souls_s23_2|@souls_s_s24_ask
F|dlc_souls_s28_1|@souls_s_s28_ask
F|dlc_souls_s29_1|@souls_s_s30_ask
F|dlc_souls_s29_2|@souls_s_s31_ask
F|dlc_souls_s29_3|@souls_s_s33_ask
F|dlc_souls_s3|@souls_s_s4_ask_4
F|dlc_souls_s34_w8_day|@souls_s_s34_ask
F|dlc_souls_s35|@souls_s_s36_ask
F|dlc_souls_s36_1|@souls_s_s37_ask
F|dlc_souls_s38_1|@souls_s_s38_ask_1
F|dlc_souls_s38_2|@souls_s_s38_ask_2
F|dlc_souls_s39_1|@souls_s_s39_ask_1
F|dlc_souls_s39_3|@souls_s_s39_ask_2
F|dlc_souls_s39_4|@souls_s_s39_ask_3
F|dlc_souls_s39_5|@souls_s_s40_ask
F|dlc_souls_s40_4|@souls_s_s41_ask
F|dlc_souls_s41|@souls_s_s41_ask_2
F|dlc_souls_s42|@souls_s_s43_ask
F|dlc_souls_s43|@souls_s_s44_ask
F|dlc_souls_s45|@souls_s_s46_ask
F|dlc_souls_s4_3|@souls_s_s4_4_ask_4
F|dlc_souls_s4_4|@souls_s_s4_4_ask_2
F|dlc_souls_s6|@souls_s_s6_a_ask
F|dlc_souls_s6_a_1|@souls_s_s6_a_repaired_ask
F|dlc_souls_s6_a_2|@souls_s_s6_b_1_ask
F|dlc_souls_s8|@souls_s_s8_ask
F|dlc_souls_s8_2|@souls_s_s8_ask_2
F|dlc_souls_s8_3|@souls_s_s8_ask_3
F|dlc_souls_s8_4|@souls_s_s16_1_ask
F|dlc_souls_s9|@souls_s_s9_ask
F|dlc_souls_s9_2|@souls_s_s10_ask
F|dlc_souls_s_s_15|@souls_s_s15_ask
F|dlc_souls_s_s_16_1|@souls_s_s16_1_ask
F|dlc_souls_s_s_22|@souls_s_s22_ask
F|dlc_souls_s_s_24|@souls_s_s24_ask
F|dlc_souls_s_s_30|@souls_s_s30_ask
F|dlc_souls_s_s_31|@souls_s_s31_ask
F|dlc_souls_s_s_33|@souls_s_s33_ask
F|dlc_souls_s_s_41|@souls_s_s41_ask
F|dlc_souls_s_s_46|@souls_s_s46_ask
F|dlc_souls_s_s_4_3|@souls_s_s4_ask_4
F|dlc_souls_s_s_6a|@souls_s_s6_a_repaired_ask
F|dlc_souls_s_s_6b_2|@souls_s_s6_a_repaired_ask
F|dlc_stories_2nd_dagger|@tr_quest_8_tress_dagger_1
F|dlc_stories_after_9cs|@gerry_morgue_after_9cs_1
F|dlc_stories_amulet_searching|@tr_quest_12_after_first_rat_race_1
F|dlc_stories_ancient_lock|@tr_quest_6_miller_inv_1
F|dlc_stories_ask_koukold|@tr_quest_14_koukol_1
F|dlc_stories_baron_rat|@tr_quest_18_baron_rat_12
F|dlc_stories_belt_from_logger|@tr_quest_10_logger_plaster_1
F|dlc_stories_big_carrot_done|@tr_quest_4_carrot_done_1
F|dlc_stories_booze_after_week|@tr_quest_7_booze_1,@tr_quest_7_booze_after_week_1
F|dlc_stories_booze_for_dig|@tr_quest_7_booze_1
F|dlc_stories_bring_bee_poison|@tr_quest_15_poisoned_pie_1
F|dlc_stories_bring_booze_dig|@tr_quest_7_booze_1
F|dlc_stories_bring_scroll|@tr_quest_14_scroll_show_1
F|dlc_stories_bring_vase_ta|@tr_quest_15_adam_vases_1
F|dlc_stories_buy_land|@horadric_land_buy_1_1
F|dlc_stories_buy_vase_from_bk|@tr_quest_15_beekeeper_vase_1
F|dlc_stories_buy_vase_from_m|@tr_quest_15_merchant_vase_1
F|dlc_stories_carrot_to_clotho|@tr_quest_4_success_date_6
F|dlc_stories_clotho_mother|@tr_quest_17_clotho_mother_1
F|dlc_stories_cory_and_l_dagger|@tr_quest_8_cory_dagger_1,@tr_quest_8_logger_dagger_1
F|dlc_stories_cory_dagger|@tr_quest_8_cory_dagger_1
F|dlc_stories_dagger|@tr_quest_8_krez_after_charm_1
F|dlc_stories_date_deny|@tr_quest_4_deny_date_1
F|dlc_stories_date_success|@tr_quest_4_success_date_1
F|dlc_stories_farmer_mother_2|@tr_quest_17_farmer_again_1
F|dlc_stories_farmer_rat|@tr_quest_18_keeper_rat_1
F|dlc_stories_farmer_ring|@tr_quest_17_farmers_wife_1
F|dlc_stories_goal_10g_cory|@cory_tavern_talking_4b_2_d
F|dlc_stories_goal_about_machine|@gerry_about_machine_1
F|dlc_stories_goal_after_wine|@cognac_about_1
F|dlc_stories_goal_buy_land|@horadric_land_buy_1
F|dlc_stories_goal_cory_iron|@cory_iron_parts_1
F|dlc_stories_goal_cory_nails|@cory_nails_1
F|dlc_stories_goal_cory_planks|@cory_wooden_planks_1
F|dlc_stories_goal_dig_land|@dig_land_purchase_1
F|dlc_stories_goal_gerry_after_tavern|@gerry_tavern_ready_1
F|dlc_stories_goal_hite_cory|@cory_tavern_talking_1,@cory_tavern_talking_4b_2_d
F|dlc_stories_goal_land_horadric|@horadric_land_deal_1
F|dlc_stories_goal_next_day_cory|@cory_tavern_talking_1
F|dlc_stories_help_koukol|@tr_quest_14_help_koukol_1
F|dlc_stories_honey_barrel|@tr_quest_10_honey_found_1
F|dlc_stories_horadrics_secret|@tr_quest_horadrics_secret_1
F|dlc_stories_improve_tavern|@tr_quest_14_after_tavern_improve_1
F|dlc_stories_koukol_next_week|@tr_quest_14_koukol_next_w_1
F|dlc_stories_koukol_rat|@tr_quest_18_dig_rat_1
F|dlc_stories_krezvold_after_charm|@tr_quest_8_krez_after_charm_1
F|dlc_stories_krezvold_trip|@tr_quest_krezvold_trip_1
F|dlc_stories_krezvold_trip_once_more|@tr_quest_krezvold_once_more_1
F|dlc_stories_logger_plaster|@tr_quest_10_logger_plaster_1
F|dlc_stories_lucrative_deal|@tr_quest_4_lucrative_deal_1
F|dlc_stories_medalion_of_priest|@tr_quest_7_booze_1
F|dlc_stories_miller_invitation|@tr_quest_6_miller_inv_1
F|dlc_stories_miller_mother|@tr_quest_17_miller_mother_1
F|dlc_stories_nice_trip|@tr_quest_about_trip_1
F|dlc_stories_persuade_charm|@tr_quest_8_singing_charm_8
F|dlc_stories_postsherds_from_adam|@tr_quest_11_adam_after_ghost_1
F|dlc_stories_priests_signet|@tr_quest_18_dig_accept_rat_1
F|dlc_stories_problem_solved|@tr_quest_11_adam_after_ghost_1
F|dlc_stories_rat_for_dig|@tr_quest_18_dig_accept_rat_1
F|dlc_stories_return_cultist|@tr_quest_12_after_first_rat_race_1
F|dlc_stories_roof_curtains|@tr_quest_12_curtains
F|dlc_stories_son_mother|@tr_quest_17_son_mother_1
F|dlc_stories_statuette_ag|@tr_quest_horadrics_secret_1
F|dlc_stories_statuette_chain|@tr_quest_ch_stat_1
F|dlc_stories_steal_amulet|@tr_quest_12_snake_asking_1
F|dlc_stories_suggest_cory|@tr_quest_4_cory_clot_date_1
F|dlc_stories_tavern_enhance|@tr_quest_11_tavern_40_done_1
F|dlc_stories_tress_advice|@tr_quest_4_tress_advice_1
F|dlc_stories_tress_dagger|@tr_quest_8_tress_dagger_1
F|dlc_stories_vases_to_adam|@tr_quest_15_vases_again_1
F|dlc_stories_wine_fl_5slv|@tr_quest_fl_pay5slv
F|dlc_stories_wine_flask|@tr_quest_wine_fl_ferm_son_1
F|gold_book|@astrologer_gold
F|gypsy_fish|@gypsy_recipe_done_1
F|horadric_gold_beer|@horadric_beer_1
F|inquisitor_guards|@inquisitor_portal_done
F|inquisitor_tent|@inquisitor_tent_ready
F|inquisitor_wine|@inquisitor_wine_ready
F|lightkeeper_moth|@light_keeper_rode_done_1
F|logger_axe|@logger_recipe_1
F|merchant_show|@merchant_ceremony
F|merchant_support|@merchant_actress
F|necronomicon|@snake_necronomicon
F|player_items|@snake_items
F|s_ev31_shepherd_help|@refugee_s32
F|s_ev_12_details|@refugees_s12_q3_1,@refugees_s12_q7_1
F|s_ev_13_lie|@refugees_s15_3
F|s_ev_15_1_alar_beatrice|@refugees_s15_1_1
F|s_ev_15_1_inq_beatrice|@refugees_s15_1_2
F|s_ev_15_1_teodoro_inform|@refugees_city_2_1
F|s_ev_16_jaw|@refugees_s17
F|s_ev_18_alarich_woman|@refugees_s19_1
F|s_ev_18_shepherd_woman|@refugees_s19_3
F|s_ev_19_ask_gerry|@refugees_s20
F|s_ev_20_about_queen|@refugees_s21
F|s_ev_23_help|@refugees_s24_1
F|s_ev_25_clotho_ask|@refugee_s26_2
F|s_ev_25_teodoro_ask|@refugee_s26_3,@refugees_s26_1
F|s_ev_26_1_take_eye|@refugees_s26_1_ready
F|s_ev_26_3_teodoro_ask|@refugees_s26_1_ready
F|s_ev_27_1_tell|@refugee_city_3_1
F|s_ev_34_ask_horadric|@refugee_s34_horadric
F|s_ev_41_alarich|@refugee_s42_1_3,@refugee_s42_2
F|s_ev_41_koukol|@refugee_s42_1_3
F|s_ev_41_player|@refugee_s42_1_3
F|s_ev_42_1_koukol|@refugee_s48
F|s_ev_44_teodoro|@refugee_s45
F|s_ev_5_find_the_vampire|@refugees_s15_3
F|s_ev_6_chain_vampire|@refugees_s7_1
F|s_ev_6_fs_vampire|@refugees_s7_2
F|s_ev_6_rose_vampire|@refugees_s7_3
F|s_ev_7_1_astrologer|@refugees_s_ev_7_1_1
F|s_ev_7_1_explanations|@refugees_s7_1_explanations
F|s_ev_7_1_say_sorry|@refugees_s7_1_sorry
F|s_ev_8_alarich|@refugees_s9_2
F|s_ev_8_teodoro|@refugees_s9_1
F|satans_will|@snake_help_done
F|snake_aple|@snake_aple_get
F|snake_blood|@give_blod_bucket
F|snake_necronomicon|@snake_necronomicon
F|snake_stars|@snake_help_done
F|snake_sword|@snake_sword
F|witch_hill_keeper|@inquisitor_portal_done
";
    }
}
