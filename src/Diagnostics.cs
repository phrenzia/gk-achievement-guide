using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using HarmonyLib;

namespace GKQuestHelper
{
    /// <summary>
    /// Writes the game's text table (key = text) to BepInEx/config/GKQuestHelper/lang_dump_&lt;lang&gt;.txt once,
    /// so day icons, NPC descriptions and task texts can be inspected while improving the helper.
    /// </summary>
    public static class Diagnostics
    {
        static bool _done;
        static float _next;
        static int _tries;

        public static void DumpLanguageOnce()
        {
            if (_done || !Plugin.CfgDumpText.Value || UnityEngine.Time.unscaledTime < _next) return;
            _next = UnityEngine.Time.unscaledTime + 5f;
            if (++_tries > 30) { _done = true; return; }
            try
            {
                var cur = AccessTools.Field(typeof(GJL), "cur_lng")?.GetValue(null);
                if (cur == null) { Plugin.Log.LogInfo("Text dump: language not loaded yet"); return; }
                var lang = AccessTools.Field(typeof(GJL), "id")?.GetValue(cur) as string ?? "lang";
                var dir = Path.Combine(BepInEx.Paths.ConfigPath, "GKQuestHelper");
                Directory.CreateDirectory(dir);
                var path = Path.Combine(dir, "lang_dump_" + lang + ".txt");
                if (File.Exists(path)) { _done = true; return; }

                var ids = AccessTools.Field(typeof(GJL), "txt_ids")?.GetValue(cur) as IList;
                var txts = AccessTools.Field(typeof(GJL), "txts")?.GetValue(cur) as IList;
                var sb = new StringBuilder();
                if (AccessTools.Field(typeof(GJL), "dict")?.GetValue(cur) is IDictionary dict && dict.Count > 0)
                {
                    foreach (DictionaryEntry kv in dict)
                        sb.Append(kv.Key).Append(" = ").Append((kv.Value?.ToString() ?? "").Replace("\n", "\\n")).Append('\n');
                }
                else if (ids != null && txts != null)
                {
                    for (int i = 0; i < Math.Min(ids.Count, txts.Count); i++)
                        sb.Append(ids[i]).Append(" = ").Append((txts[i] as string ?? "").Replace("\n", "\\n")).Append('\n');
                }
                if (sb.Length == 0) { Plugin.Log.LogInfo("Text dump: table empty (ids=" + (ids?.Count ?? -1) + ")"); return; }
                try
                {
                    var seen = new System.Collections.Generic.HashSet<string>();
                    foreach (var font in UnityEngine.Resources.FindObjectsOfTypeAll<UIFont>())
                        foreach (var sym in font.symbols)
                            if (seen.Add(sym.sequence + "=" + sym.spriteName))
                                sb.Append("#symbol ").Append(sym.sequence).Append(" = ").Append(sym.spriteName).Append('\n');
                }
                catch (Exception e) { sb.Append("#symbols failed: ").Append(e.Message).Append('\n'); }
                File.WriteAllText(path, sb.ToString());
                _done = true;
                Plugin.Log.LogInfo("Wrote text table to " + path);
            }
            catch (Exception e) { Plugin.Log.LogWarning("Text dump failed: " + e.Message); }
        }

        static string L(string k) { try { var v = GJL.L(k); return v == k ? "" : (v ?? "").Replace("\n", " "); } catch { return ""; } }

        static bool _recipesDone;

        /// <summary>Every recipe, building, tech and item name, for writing the guide's steps (runs at the main menu).</summary>
        public static void DumpRecipesOnce()
        {
            if (_recipesDone || UnityEngine.Time.unscaledTime < 15f) return;
            _recipesDone = true;
            try
            {
                var gb = GameBalance.me;
                if (gb == null || gb.craft_data == null) { _recipesDone = false; return; }
                string Items(System.Collections.Generic.IEnumerable<Item> l) => l == null ? "" : string.Join(", ", l.Where(i => i != null).Select(i => i.id + (i.value > 1 ? " x" + i.value : "")));
                var techOf = new System.Collections.Generic.Dictionary<string, string>();
                foreach (var t in gb.techs_data)
                    foreach (var c in t.crafts ?? new System.Collections.Generic.List<string>())
                        techOf[c] = (techOf.TryGetValue(c, out var o) ? o + "; " : "") + t.id;
                var sb = new StringBuilder();
                sb.Append("## crafts: id | name | in | needs | output | out_obj | builders | needs_unlock | hidden | onetime | techs\n");
                foreach (var c in gb.craft_data.Cast<CraftDefinition>().Concat(gb.craft_obj_data.Cast<CraftDefinition>()))
                {
                    var oc = c as ObjectCraftDefinition;
                    var keys = techOf.Keys.Where(k => k == c.id || k.EndsWith(":" + c.id)).ToList();
                    sb.Append(c.id).Append(" | ").Append(L(c.id)).Append(" | ").Append(string.Join(",", c.craft_in ?? new System.Collections.Generic.List<string>()))
                      .Append(" | ").Append(Items(c.needs)).Append(" | ").Append(Items(c.output))
                      .Append(" | ").Append(oc?.out_obj ?? "").Append(" | ").Append(oc == null ? "" : string.Join(",", oc.builder_ids))
                      .Append(" | ").Append(c.needs_unlock).Append(" | ").Append(c.hidden).Append(" | ").Append(c.one_time_craft)
                      .Append(" | ").Append(string.Join("; ", keys.Select(k => k + "<=" + techOf[k]))).Append('\n');
                }
                sb.Append("\n## techs: id | name | price | parents | crafts | works | phrases\n");
                foreach (var t in gb.techs_data)
                    sb.Append(t.id).Append(" | ").Append(L(t.id)).Append(" | ").Append(t.price?.ToString() ?? "")
                      .Append(" | ").Append(string.Join(",", (t.parents ?? new System.Collections.Generic.List<TechDefinition>()).Where(x => x != null).Select(x => x.id)))
                      .Append(" | ").Append(string.Join(",", t.crafts)).Append(" | ").Append(string.Join(",", t.works)).Append(" | ").Append(string.Join(",", t.phrases)).Append('\n');
                sb.Append("\n## items: id | name | type\n");
                foreach (var d in gb.items_data)
                {
                    string n = ""; try { n = d.GetItemName(); } catch { }
                    sb.Append(d.id).Append(" | ").Append(n).Append(" | ").Append(d.type).Append('\n');
                }
                sb.Append("\n## objects: id | name\n");
                foreach (var o in gb.objs_data) sb.Append(o.id).Append(" | ").Append(L(o.id)).Append('\n');
                var dir = Path.Combine(BepInEx.Paths.ConfigPath, "GKQuestHelper");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "recipes_dump.txt"), sb.ToString());
                Plugin.Log.LogInfo("Wrote recipes_dump.txt");
            }
            catch (Exception e) { Plugin.Log.LogWarning("Recipe dump failed: " + e); }
        }

        static bool _worldDone;
        static float _worldAt = -1f;

        /// <summary>
        /// Once per session, a few seconds after a save loads: world objects (ids, names, zones, positions), every NPC task
        /// and its state, quests, techs, crafts, zones and dialogue flags, to BepInEx/config/GKQuestHelper/world_dump.txt.
        /// Used to point the achievement guide at real places and to know what the story has unlocked.
        /// </summary>
        public static void DumpWorldOnce()
        {
            if (_worldDone || !MainGame.game_started || MainGame.me?.save == null) return;
            if (_worldAt < 0) { _worldAt = UnityEngine.Time.unscaledTime + 6f; return; }
            if (UnityEngine.Time.unscaledTime < _worldAt) return;
            _worldDone = true;
            try
            {
                var save = MainGame.me.save;
                var sb = new StringBuilder();
                Func<string, string> L = k => { try { var v = GJL.L(k); return v == k ? "" : (v ?? "").Replace("\n", " "); } catch { return ""; } };

                sb.Append("## day ").Append(save.day).Append('\n');
                sb.Append("## player zone ").Append(SafeZone(MainGame.me.player)).Append('\n');

                sb.Append("\n## world objects: obj_id | name | count | zones | custom tags | first pos\n");
                var objs = WorldMap.objs.Where(o => o != null && !o.is_removed && !string.IsNullOrEmpty(o.obj_id)).ToList();
                foreach (var g in objs.GroupBy(o => o.obj_id).OrderBy(g => g.Key))
                {
                    var list = g.ToList();
                    var tags = list.Select(o => o.custom_tag).Where(t => !string.IsNullOrEmpty(t)).Distinct().Take(8).ToList();
                    if (list.Count > 25 && tags.Count == 0) { sb.Append(g.Key).Append(" | ").Append(L(g.Key)).Append(" | ").Append(list.Count).Append(" | (many)\n"); continue; }
                    var zones = list.Select(SafeZone).Distinct().Take(6);
                    var p = list[0].pos;
                    sb.Append(g.Key).Append(" | ").Append(L(g.Key)).Append(" | ").Append(list.Count).Append(" | ").Append(string.Join(",", zones))
                      .Append(" | ").Append(string.Join(",", tags)).Append(" | ").Append((int)p.x).Append(',').Append((int)p.y).Append('\n');
                }

                sb.Append("\n## npc tasks: npc | task | state | text\n");
                foreach (var npc in save.known_npcs.npcs)
                    foreach (var t in npc.tasks)
                        sb.Append(npc.npc_id).Append(" | ").Append(t.id).Append(" | ").Append(t.state).Append(" | ").Append(L("task_" + t.id)).Append('\n');

                var qs = save.quests;
                foreach (var f in new[] { "_succed_quests", "_failed_quests", "_executed_quests" })
                {
                    var l = AccessTools.Field(typeof(QuestSystem), f)?.GetValue(qs) as System.Collections.Generic.List<string>;
                    sb.Append("\n## quests ").Append(f).Append(" (").Append(l?.Count ?? 0).Append(")\n").Append(string.Join(", ", l ?? new System.Collections.Generic.List<string>())).Append('\n');
                }
                sb.Append("\n## current quests\n").Append(string.Join(", ", qs.GetCurrentQuests().Select(q => q?.definition?.id))).Append('\n');
                sb.Append("\n## all quest definitions: id | visible | arrow tag | arrow obj | start keys\n");
                foreach (var q in GameBalance.me.quests_data)
                    sb.Append(q.id).Append(" | ").Append(q.quest_visible).Append(" | ").Append(q.arrow_wgo_custom_tag).Append(" | ").Append(q.arrow_wgo_obj_id)
                      .Append(" | ").Append(string.Join(",", q.start_key ?? new System.Collections.Generic.List<string>())).Append('\n');

                sb.Append("\n## unlocked techs\n").Append(string.Join(", ", save.unlocked_techs)).Append('\n');
                sb.Append("\n## all techs: id | name | state | parents\n");
                foreach (var t in GameBalance.me.techs_data)
                {
                    string st; try { st = t.GetState().ToString(); } catch { st = "?"; }
                    sb.Append(t.id).Append(" | ").Append(L(t.id)).Append(" | ").Append(st).Append(" | ").Append(string.Join(",", (t.parents ?? new System.Collections.Generic.List<TechDefinition>()).Where(x => x != null).Select(x => x.id))).Append('\n');
                }
                sb.Append("\n## known zones\n").Append(string.Join(", ", save.known_world_zones)).Append('\n');
                sb.Append("\n## unlocked phrases (dialogue flags)\n").Append(string.Join(", ", save.unlocked_phrases)).Append('\n');
                sb.Append("\n## unlocked crafts\n").Append(string.Join(", ", save.unlocked_crafts)).Append('\n');
                sb.Append("\n## one-time crafts done\n").Append(string.Join(", ", save.completed_one_time_crafts)).Append('\n');
                sb.Append("\n## player inventory\n").Append(string.Join(", ", MainGame.me.player.data.inventory.Where(i => i != null && !i.IsEmpty()).Select(i => i.id + "x" + i.value))).Append('\n');

                var dir = Path.Combine(BepInEx.Paths.ConfigPath, "GKQuestHelper");
                Directory.CreateDirectory(dir);
                var path = Path.Combine(dir, "world_dump.txt");
                File.WriteAllText(path, sb.ToString());
                Plugin.Log.LogInfo("Wrote world dump (" + objs.Count + " objects) to " + path);
            }
            catch (Exception e) { Plugin.Log.LogWarning("World dump failed: " + e); }
        }

        static string SafeZone(WorldGameObject o) { try { return o.GetMyWorldZoneId() ?? ""; } catch { return ""; } }

        static bool _achDone;

        /// <summary>
        /// Once per session, after a save is loaded: every achievement's id, Steam name and description,
        /// unlock condition, counter and this save's progress, to BepInEx/config/GKQuestHelper/achievements_dump.txt.
        /// </summary>
        public static void DumpAchievementsOnce()
        {
            if (_achDone || !MainGame.game_started || MainGame.me?.save?.achievements == null) return;
            _achDone = true;
            try
            {
                var sys = MainGame.me.save.achievements;
                var full = AccessTools.Field(typeof(AchievementsSystem), "_completed_fully")?.GetValue(sys) as System.Collections.Generic.List<string>;
                var part = AccessTools.Field(typeof(AchievementsSystem), "_completed")?.GetValue(sys) as System.Collections.Generic.List<string>;
                var nums = AccessTools.Field(typeof(AchievementsSystem), "_completed_n")?.GetValue(sys) as System.Collections.Generic.List<int>;
                bool steam = false;
                try { steam = SteamManager.Initialized; } catch { }
                var sb = new StringBuilder();
                sb.Append("# id | steam name | steam desc | hidden | steam achieved | save done | progress/counter | start keys | success expr\n");
                foreach (var a in GameBalance.me.achievements_data)
                {
                    string name = "", desc = "", hidden = "", got = "";
                    if (steam)
                    {
                        try
                        {
                            name = Steamworks.SteamUserStats.GetAchievementDisplayAttribute(a.id, "name");
                            desc = Steamworks.SteamUserStats.GetAchievementDisplayAttribute(a.id, "desc");
                            hidden = Steamworks.SteamUserStats.GetAchievementDisplayAttribute(a.id, "hidden");
                            if (Steamworks.SteamUserStats.GetAchievement(a.id, out bool g)) got = g ? "yes" : "no";
                        }
                        catch { }
                    }
                    int n = 0;
                    if (part != null && nums != null) { int i = part.IndexOf(a.id); if (i >= 0 && i < nums.Count) n = nums[i]; }
                    var exprs = string.Join(" && ", (a.success_expressions ?? new System.Collections.Generic.List<SmartExpression>())
                        .Where(x => x != null && x.has_expression).Select(x => x.GetRawExpressionString()));
                    if (a.success_trigger != null && a.success_trigger.has_expression)
                        exprs = (exprs.Length > 0 ? exprs + " ; " : "") + "trigger: " + a.success_trigger.GetRawExpressionString();
                    sb.Append(a.id).Append(" | ").Append(name).Append(" | ").Append(desc).Append(" | ").Append(hidden)
                      .Append(" | ").Append(got).Append(" | ").Append(full != null && full.Contains(a.id) ? "yes" : "no")
                      .Append(" | ").Append(n).Append('/').Append(a.counter)
                      .Append(" | ").Append(string.Join(",", a.start_key ?? new System.Collections.Generic.List<string>()))
                      .Append(" | ").Append(exprs.Replace("\n", " ")).Append('\n');
                }
                var dir = Path.Combine(BepInEx.Paths.ConfigPath, "GKQuestHelper");
                Directory.CreateDirectory(dir);
                var path = Path.Combine(dir, "achievements_dump.txt");
                File.WriteAllText(path, sb.ToString());
                Plugin.Log.LogInfo("Wrote " + GameBalance.me.achievements_data.Count + " achievements to " + path + (steam ? "" : " (Steam not ready: no names)"));
            }
            catch (Exception e) { Plugin.Log.LogWarning("Achievement dump failed: " + e.Message); }
        }
    }
}
