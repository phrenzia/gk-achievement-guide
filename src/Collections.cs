using System;
using System.Collections.Generic;
using System.Linq;

namespace GKQuestHelper
{
    /// <summary>What's still missing for the counted achievements: fish not caught, dishes not cooked, mixtures not found.</summary>
    public static class Collections
    {
        const int Max = 12;

        public static List<Step> For(string achId)
        {
            try
            {
                if (achId.StartsWith("fish_") && achId != "fish_200") return Fish();
                if (achId.StartsWith("cook_")) return Crafts("cook_food");
                if (achId.StartsWith("craft_alch_")) return Crafts("craft_alchemy");
            }
            catch (Exception e) { Plugin.Log.LogDebug("collections " + achId + ": " + e.Message); }
            return new List<Step>();
        }

        // ---------- dishes and alchemy ----------

        static readonly Dictionary<string, List<CraftDefinition>> _byKey = new Dictionary<string, List<CraftDefinition>>();

        static List<Step> Crafts(string key)
        {
            if (!_byKey.TryGetValue(key, out var all))
                _byKey[key] = all = GameBalance.me.craft_data.Where(c => c != null && c.ach_key == key && !c.id.Contains(":_:")).ToList();
            var made = MainGame.me.save.completed_one_time_crafts;
            var open = all.Where(c => !made.Contains(c.id) && !c.IsLocked())
                .Select(c => new { c, missing = c.needs.Count(n => n != null && Howto.Count(n.id) < n.value) })
                .OrderBy(x => x.missing).ThenBy(x => x.c.needs.Count).ToList();
            var steps = open.Take(Max).Select(x =>
            {
                var o = x.c.output.FirstOrDefault(i => i != null && i.id != "r" && i.id != "g" && i.id != "b");
                var needs = string.Join(", ", x.c.needs.Where(n => n != null).Select(n => (n.value > 1 ? n.value + " " : "") + Howto.ItemName(n.id) + (Howto.Count(n.id) >= n.value ? "" : " (missing)")));
                var at = x.c.craft_in.Count > 0 ? Howto.ObjName(x.c.craft_in[0]) : null;
                return new Step((x.missing == 0 ? "Ready to make: " : "New: ") + (o != null ? Howto.ItemName(o.id) : Text.Humanize(x.c.id)), false) { Detail = (at != null ? at + ": " : "") + needs };
            }).ToList();
            if (open.Count > Max) steps.Add(new Step("...and " + (open.Count - Max) + " more you can make already", false));
            return steps;
        }

        // ---------- fish ----------

        class Spot { public string Fish, Text; public float Share; }
        static List<Spot> _spots;

        static readonly Dictionary<string, string> Water = new Dictionary<string, string>
        {
            { "river_fishing_spot", "River" }, { "sea_fishing_spot", "Sea" }, { "swamp_fishing_spot", "Swamp" },
            { "village_lake_fishing_spot", "Village lake" }, { "waterfall_fishing_spot", "Waterfall" },
        };

        static string Plain(string id)
        {
            int i = id.LastIndexOf(':');
            return i > 0 ? id.Substring(0, i) : id;
        }

        static List<Step> Fish()
        {
            if (_spots == null) _spots = FindSpots();
            var known = MainGame.me.save.known_fishes_clear;
            return _spots.Where(s => !known.Contains(s.Fish)).OrderByDescending(s => s.Share)
                .Select(s => new Step("Not caught yet: " + Howto.ItemName(s.Fish), false) { Detail = s.Text }).ToList();
        }

        /// <summary>For each fish, the water, time, distance, rod and bait where it makes up the biggest share of bites.</summary>
        static List<Spot> FindSpots()
        {
            var best = new Dictionary<string, Spot>();
            var fish = GameBalance.me.fishes_data.Where(f => f != null && !string.IsNullOrEmpty(f.item_id)).ToList();
            var baits = fish.SelectMany(f => f.baits_mod.Select(b => b.bait_name)).Where(b => !string.IsNullOrEmpty(b)).Distinct().ToList();
            baits.Insert(0, "");
            foreach (var water in GameBalance.me.reservoirs_data)
            {
                if (water == null || water.dist_avaliables == null) continue;
                var here = fish.Where(f => f.base_weight.Any(w => w.data_name == water.id)).ToList();
                for (int dist = 1; dist <= 3 && dist <= water.dist_avaliables.Length; dist++)
                {
                    if (!water.dist_avaliables[dist - 1]) continue;
                    foreach (var bait in baits)
                        for (int rod = 0; rod < 3; rod++)
                            foreach (var night in new[] { false, true })
                            {
                                var w = here.Select(f => f.rod_mods.Count > rod ? f.GetTotalWeight(water.id, night, dist, rod, bait) : 0f).ToList();
                                float sum = w.Sum();
                                if (sum < 0.01f) continue;
                                foreach (var grp in here.Select((f, i) => new { id = Plain(f.item_id), w = w[i] }).GroupBy(x => x.id))
                                {
                                    float share = grp.Sum(x => x.w) / sum;
                                    if (share <= 0.001f || best.TryGetValue(grp.Key, out var b) && b.Share >= share - 0.001f) continue;
                                    best[grp.Key] = new Spot
                                    {
                                        Fish = grp.Key, Share = share,
                                        Text = (Water.TryGetValue(water.id, out var n) ? n : Text.Humanize(water.id)) + ", " + (night ? "night" : "day") + ", distance " + dist + ", "
                                            + Howto.ItemName("fishing_rod_" + rod) + ", " + (bait == "" ? "no bait" : "bait: " + Howto.ItemName(bait)) + " (about " + Math.Max(1, (int)Math.Round(share * 100)) + "% of bites)",
                                    };
                                }
                            }
                }
            }
            return best.Values.ToList();
        }

        // ---------- refugee camp ----------

        /// <summary>Paradise is earned the moment the camp's score is exactly 16.</summary>
        public static List<Sub> Camp()
        {
            var subs = new List<Sub>();
            float now = 0;
            try { now = WorldZone.GetZoneByID("refugees_camp")?.GetTotalQuality() ?? 0; } catch { }
            subs.Add(new Sub { Text = "Camp score " + now.ToString("0.#") + " of 16", Done = now >= 16f });
            foreach (var c in GameBalance.me.craft_obj_data)
            {
                if (c == null || !c.id.StartsWith("refugee_builddesk:p:") || !c.one_time_craft || string.IsNullOrEmpty(c.out_obj)) continue;
                if (MainGame.me.save.completed_one_time_crafts.Contains(c.id)) continue;
                subs.Add(new Sub { Text = "Build: " + Howto.ObjName(c.out_obj) + (c.IsLocked() ? " (opens with the camp's story)" : ""), Target = "refugee_builddesk", Depth = 1 });
            }
            return subs;
        }
    }
}
