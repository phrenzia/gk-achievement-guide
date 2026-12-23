using System;
using System.Collections.Generic;
using System.Linq;

namespace GKQuestHelper
{
    /// <summary>One line of a how-to: research this, build that, gather these, then make it.</summary>
    public class Sub
    {
        public string Text, Detail;
        public string Target;    // obj id to walk to (null = nothing to walk to)
        public string TechId;    // research: open the tech tree here
        public bool Done;
        public int Depth;        // indent: an ingredient of the line above
    }

    /// <summary>
    /// Works out how to get an item or a building from the game's own recipes and research tree, checked against the save:
    /// which research unlocks the recipe (and what it costs), which workbench makes it and whether you've built it,
    /// what goes in and how much of it you carry.
    /// </summary>
    public static class Howto
    {
        static Dictionary<string, List<CraftDefinition>> _byOut, _byBase = new Dictionary<string, List<CraftDefinition>>();
        static readonly Dictionary<string, bool> _exists = new Dictionary<string, bool>();
        static readonly Dictionary<string, int> _count = new Dictionary<string, int>();

        /// <summary>Forget world and bag lookups from the last refresh.</summary>
        public static void BeginRefresh() { _exists.Clear(); _count.Clear(); }
        static Dictionary<string, TechDefinition> _techOf;
        static Dictionary<string, ObjectCraftDefinition> _buildOf;
        static Dictionary<string, CraftDefinition> _upgradeTo;

        static void Init()
        {
            if (_byOut != null) return;
            var gb = GameBalance.me;
            _byOut = new Dictionary<string, List<CraftDefinition>>();
            foreach (var c in gb.craft_data)
            {
                if (c == null || c.hidden || c.id.StartsWith("surv:") || c.id.StartsWith("destroy_") || c.craft_type == CraftDefinition.CraftType.AlchemyDecompose) continue;
                foreach (var o in c.output)
                {
                    if (o == null || o.id == "r" || o.id == "g" || o.id == "b") continue;
                    if (!_byOut.TryGetValue(o.id, out var l)) _byOut[o.id] = l = new List<CraftDefinition>();
                    l.Add(c);
                    var ob = BaseId(o.id, out _);
                    if (!_byBase.TryGetValue(ob, out var lb)) _byBase[ob] = lb = new List<CraftDefinition>();
                    if (!lb.Contains(c)) lb.Add(c);
                }
            }
            _techOf = new Dictionary<string, TechDefinition>();
            foreach (var t in gb.techs_data)
                foreach (var k in t.crafts) _techOf[k.TrimStart('@')] = t;
            _buildOf = new Dictionary<string, ObjectCraftDefinition>();
            foreach (var c in gb.craft_obj_data)
            {
                if (c == null || string.IsNullOrEmpty(c.out_obj) || c.id.StartsWith(":r:")) continue;
                var key = c.out_obj.EndsWith("_place") ? c.out_obj.Substring(0, c.out_obj.Length - 6) : c.out_obj;
                if (!_buildOf.ContainsKey(key) || (!c.needs_unlock && _buildOf[key].needs_unlock)) _buildOf[key] = c;
            }
            _upgradeTo = new Dictionary<string, CraftDefinition>();
            foreach (var c in gb.craft_data)
                if (c != null && !string.IsNullOrEmpty(c.change_wgo)) _upgradeTo[c.change_wgo] = c;
        }

        // ---------- names and counts ----------

        static string BaseId(string id, out int q)
        {
            q = 0;
            int i = id.LastIndexOf(':');
            if (i > 0 && i == id.Length - 2 && char.IsDigit(id[id.Length - 1])) { q = id[id.Length - 1] - '0'; return id.Substring(0, i); }
            return id;
        }

        public static string ItemName(string id)
        {
            if (id == "money") return "silver";
            if (id == "faith") return "faith";
            var b = BaseId(id, out int q);
            string n = null;
            try
            {
                var d = GameBalance.me.GetDataOrNull<ItemDefinition>(id) ?? GameBalance.me.GetDataOrNull<ItemDefinition>(b)
                        ?? GameBalance.me.GetDataOrNull<ItemDefinition>(b + ":1");
                n = d?.GetItemName();
            }
            catch { }
            if (string.IsNullOrEmpty(n) || n == id || n == b)
            {
                var tail = b.Contains(":") ? b.Substring(b.LastIndexOf(':') + 1) : b;
                n = IsCategory(b) ? "any " + Text.Humanize(b).ToLower() : Text.Humanize(tail);
            }
            return (q == 3 ? "gold-star " : q == 2 ? "silver-star " : "") + n;
        }

        static readonly string[] Tools = { "chisel:", "pen:", "hammer", "saw", "shovel", "pickaxe", "axe", "sword", "scythe" };
        static bool IsTool(string id) => Tools.Any(x => id.StartsWith(x));

        static bool IsCategory(string id)
        {
            try { return GameBalance.me.GetDataOrNull<ItemDefinition>(id) == null && GameBalance.me.GetDataOrNull<ItemDefinition>(id + ":1") == null && !id.Contains(":"); }
            catch { return false; }
        }

        public static string ObjName(string id)
        {
            var n = Text.LOr(id, null);
            if (string.IsNullOrEmpty(n) && id.EndsWith("_place")) n = Text.LOr(id.Substring(0, id.Length - 6), null);
            return string.IsNullOrEmpty(n) ? Text.Humanize(id) : n;
        }

        /// <summary>How many you carry (bags included). A plain id counts every quality; "x:3" only gold-star.</summary>
        public static int Count(string id)
        {
            if (id == "money") return (int)(MainGame.me.player.data.money);
            if (_count.TryGetValue(id, out var cached)) return cached;
            int n = 0;
            var b = BaseId(id, out int q);
            bool exact = q > 0;
            foreach (var it in Inventory())
            {
                if (it == null) continue;
                if (exact ? it.id == id : (it.id == id || it.id.StartsWith(id + ":"))) n += it.value;
            }
            _count[id] = n;
            return n;
        }

        static IEnumerable<Item> Inventory()
        {
            var inv = MainGame.me.player.data.inventory;
            foreach (var it in inv)
            {
                yield return it;
                if (it != null && it.is_bag) foreach (var x in it.inventory) yield return x;
            }
        }

        static bool Exists(string obj)
        {
            if (_exists.TryGetValue(obj, out var hit)) return hit;
            bool has;
            try { has = WorldMap.GetWorldGameObjectsByObjId(obj)?.Any(o => o != null && !o.is_removed) ?? false; } catch { has = false; }
            _exists[obj] = has;
            return has;
        }

        static bool Unlocked(CraftDefinition c) => !c.needs_unlock || MainGame.me.save.unlocked_crafts.Contains(c.id);

        static string Items(IEnumerable<Item> l, int times = 1)
            => string.Join(", ", l.Where(i => i != null && i.id != "r" && i.id != "g" && i.id != "b").Select(i => (i.value * times) + " " + ItemName(i.id)));

        static string Points(GameRes p)
        {
            if (p == null) return "";
            var parts = new List<string>();
            int r = (int)p.Get("r"), g = (int)p.Get("g"), b = (int)p.Get("b");
            if (r > 0) parts.Add(r + " red");
            if (g > 0) parts.Add(g + " green");
            if (b > 0) parts.Add(b + " blue");
            return string.Join(", ", parts);
        }

        // ---------- research ----------

        public static List<Sub> ForTech(TechDefinition t, int depth = 0)
        {
            var subs = new List<Sub>();
            if (t == null || MainGame.me.save.unlocked_techs.Contains(t.id)) return subs;
            // the chain of research still to do, oldest first
            var chain = new List<TechDefinition>();
            var queue = new List<TechDefinition> { t };
            var seen = new HashSet<string>();
            while (queue.Count > 0 && chain.Count < 6)
            {
                var x = queue[0]; queue.RemoveAt(0);
                if (x == null || !seen.Add(x.id) || MainGame.me.save.unlocked_techs.Contains(x.id)) continue;
                chain.Insert(0, x);
                foreach (var p in x.parents) queue.Add(p);
            }
            foreach (var x in chain)
                subs.Add(new Sub
                {
                    Text = "Research " + TechName(x),
                    Detail = "Tech tree, costs " + Points(x.price),
                    TechId = x.id,
                    Depth = depth,
                });
            return subs;
        }

        public static string TechName(TechDefinition t) => Text.LOr(t.id, t.id);

        // ---------- buildings ----------

        /// <summary>Steps to have a workbench or building standing.</summary>
        public static List<Sub> ForBuilding(string obj, int depth = 0)
        {
            Init();
            var subs = new List<Sub>();
            if (Exists(obj)) return subs;
            if (Exists(obj + "_place"))
            {
                subs.Add(new Sub { Text = "Finish building the " + ObjName(obj) + ": put the materials in and work on it", Target = obj + "_place", Depth = depth });
                return subs;
            }
            if (_upgradeTo.TryGetValue(obj, out var up))
            {
                var from = up.craft_in.FirstOrDefault();
                if (!Unlocked(up) && _techOf.TryGetValue(up.id, out var ut)) subs.AddRange(ForTech(ut, depth));
                if (from != null) subs.AddRange(ForBuilding(from, depth));
                subs.Add(new Sub { Text = "Upgrade the " + ObjName(from ?? obj) + " to the " + ObjName(obj), Detail = Items(up.needs), Target = from, Depth = depth });
                return subs;
            }
            if (_buildOf.TryGetValue(obj, out var bc))
            {
                if (!Unlocked(bc) && _techOf.TryGetValue(bc.id, out var bt)) subs.AddRange(ForTech(bt, depth));
                var desk = bc.builder_ids.FirstOrDefault(Exists) ?? bc.builder_ids.FirstOrDefault();
                subs.Add(new Sub
                {
                    Text = "Build the " + ObjName(obj) + (desk != null ? " from the " + ObjName(desk) : ""),
                    Detail = Items(bc.needs),
                    Target = desk,
                    Depth = depth,
                });
                return subs;
            }
            subs.Add(new Sub { Text = "Get access to the " + ObjName(obj), Depth = depth });
            return subs;
        }

        // ---------- items ----------

        static CraftDefinition BestCraft(string id)
        {
            var b = BaseId(id, out _);
            var list = new List<CraftDefinition>();
            if (_byOut.TryGetValue(id, out var l1)) list.AddRange(l1);
            if (_byBase.TryGetValue(b, out var l2)) foreach (var c in l2) if (!list.Contains(c)) list.Add(c);
            if (list.Count == 0) return null;
            // skip "improve it" recipes that need the item itself; prefer unlocked, a bench you have, and the plain version
            return list.OrderByDescending(c => (c.needs.Any(n => n != null && (n.id == b || n.id.StartsWith(b + ":"))) ? -10 : 0)
                                              + (Unlocked(c) ? 4 : 0) + (c.craft_in.Any(Exists) ? 2 : 0)
                                              + (c.id.EndsWith("_2") || c.id.StartsWith("t_") || c.id.StartsWith("camp_") ? 0 : 1)).First();
        }

        /// <summary>Steps to end up carrying <paramref name="want"/> of an item.</summary>
        public static List<Sub> ForItem(string id, int want, int depth = 0, HashSet<string> seen = null)
        {
            Init();
            seen = seen ?? new HashSet<string>();
            var subs = new List<Sub>();
            int have = Count(id);
            string name = ItemName(id);
            if (have >= want) { subs.Add(new Sub { Text = "Have " + want + " " + name + " (" + have + ")", Done = true, Depth = depth }); return subs; }
            if (!seen.Add(BaseId(id, out int q)) || depth >= 2) { subs.Add(new Sub { Text = "Get " + want + " " + name + " (" + have + "/" + want + ")", Depth = depth }); return subs; }

            var c = BestCraft(id);
            if (c == null)
            {
                subs.Add(new Sub { Text = "Get " + want + " " + name + " (" + have + "/" + want + ")", Detail = Source(BaseId(id, out _)), Depth = depth });
                return subs;
            }
            if (!Unlocked(c) && _techOf.TryGetValue(c.id, out var t)) subs.AddRange(ForTech(t, depth));
            var bench = c.craft_in.FirstOrDefault(Exists);
            if (bench == null && c.craft_in.Count > 0)
            {
                // a resource node (marble deposit, tree) isn't something you build
                if (_buildOf.ContainsKey(c.craft_in[0]) || _upgradeTo.ContainsKey(c.craft_in[0])) subs.AddRange(ForBuilding(c.craft_in[0], depth));
                bench = c.craft_in[0];
            }
            int per = Math.Max(1, c.output.Where(o => o != null && (o.id == id || o.id == BaseId(id, out _))).Select(o => o.value).DefaultIfEmpty(1).First());
            int times = (int)Math.Ceiling((want - have) / (double)per);
            foreach (var need in c.needs)
            {
                if (need == null || need.id == "faith" || need.id == "money") continue;
                int n = need.value * times;
                if (IsCategory(need.id))
                {
                    int h = Count(need.id);
                    subs.Add(new Sub { Text = (h >= n ? "Have " : "Get ") + n + " " + ItemName(need.id) + " (" + h + "/" + n + ")", Done = h >= n, Depth = depth + 1 });
                    continue;
                }
                // tools ("chisel:chisel_2") are used, not consumed: one is enough
                if (IsTool(need.id)) n = 1;
                var inner = ForItem(need.id, n, depth + 1, seen);
                subs.AddRange(inner);
            }
            var extra = c.needs.Where(x => x != null && (x.id == "faith" || x.id == "money")).Select(x => (x.value * times) + " " + ItemName(x.id)).ToList();
            var det = new List<string> { "Each batch: " + Items(c.needs) + " → " + Items(c.output.Where(o => o.id == id || o.id == BaseId(id, out _))) };
            if (extra.Count > 0) det.Add("Also costs " + string.Join(", ", extra));
            if (q == 3) det.Add("It has to come out gold-star: better ingredients and perks raise the odds. Save before crafting.");
            else if (q == 2) det.Add("It has to be at least silver-star.");
            subs.Add(new Sub
            {
                Text = (times > 1 ? "Craft " + times + " batches of " : "Make ") + name + (bench != null ? " at the " + ObjName(bench) : "") + " (" + have + "/" + want + ")",
                Detail = string.Join("\n", det),
                Target = bench,
                Depth = depth,
            });
            return subs;
        }

        /// <summary>Steps to run a one-off craft, such as building the marble quarry or a tent.</summary>
        public static List<Sub> ForCraft(string craftId, int depth = 0)
        {
            Init();
            var subs = new List<Sub>();
            CraftDefinition c = null;
            try { c = GameBalance.me.GetDataOrNull<CraftDefinition>(craftId) ?? GameBalance.me.GetDataOrNull<ObjectCraftDefinition>(craftId); } catch { }
            if (c == null) return subs;
            if (!Unlocked(c) && _techOf.TryGetValue(c.id, out var t)) subs.AddRange(ForTech(t, depth));
            foreach (var need in c.needs)
            {
                if (need == null || need.id == "faith" || need.id == "money") continue;
                subs.AddRange(ForItem(need.id, IsTool(need.id) ? 1 : need.value, depth + 1));
            }
            var at = c.craft_in.FirstOrDefault(Exists) ?? (c as ObjectCraftDefinition)?.builder_ids.FirstOrDefault(Exists);
            if (at != null) subs.Add(new Sub { Text = "Then use the " + ObjName(at), Target = at, Depth = depth });
            return subs;
        }

        /// <summary>Everything an event in your tavern costs, with what you have: alcohol to sell, reputation stars, flyers, faith.</summary>
        public static List<Sub> ForEvent(string craftId)
        {
            Init();
            var subs = new List<Sub>();
            CraftDefinition c = GameBalance.me.GetDataOrNull<ObjectCraftDefinition>(craftId) ?? GameBalance.me.GetDataOrNull<CraftDefinition>(craftId);
            if (c == null) return subs;
            const string star = "tavern_reputation_item";
            int want = c.needs.Where(n => n != null && n.id == star).Sum(n => n.value);
            if (want > 0)
            {
                var bar = WorldMap.GetWorldGameObjectByCustomTag("tavern_reputation_bar", true);
                int have = bar?.data?.inventory?.Where(i => i != null && i.id == star).Sum(i => i.value) ?? 0;
                if (have >= want) subs.Add(new Sub { Text = "Have " + want + " reputation stars (" + have + ")", Done = true });
                else
                {
                    int stock = 0;
                    try
                    {
                        var sells = MainGame.me.save.players_tavern_engine.ITEMS_SELLING_IN_TAVERN;
                        foreach (var inv in WorldZone.GetZoneByID("player_tavern_cellar")?.GetMultiInventory() ?? new List<Inventory>())
                            stock += inv.data.inventory.Where(i => i != null && sells.Contains(i.id)).Sum(i => i.value);
                    }
                    catch { }
                    subs.Add(new Sub
                    {
                        Text = stock > 0 ? "Keep the cellar stocked with alcohol (" + stock + " for sale now)" : "Put beer, wine or booze on the pallet in your tavern's cellar (nothing for sale now)",
                        Detail = "The pallet stands downstairs, close to Gerry. Open it like a chest and move the bottles and mugs in, or carry over a crate of 20 from the Crate factory. More pallets ('Box rack') can be built at the cellar's desk. Yorick sells it around the clock.",
                        Target = "tavern_cellar_rack_2|tavern_cellar_rack|players_tavern_cellar_builddesk",
                        Done = stock > 0,
                    });
                    int pct = (int)Math.Floor((bar?.GetParam("tavern_reputation") ?? 0f) * 100f);
                    subs.Add(new Sub { Text = "Earn " + want + " reputation stars (" + have + "/" + want + ", next one " + pct + "% full)", Detail = "Only the number of drinks sold from the cellar counts: about " + Tavern.DrinksPerStar(Tavern.Quality()) + " for each star at your tavern's quality. Bronze beer fills the bar as fast as gold, so sell the cheap ones there and give Yorick the good ones for events." });
                }
            }
            foreach (var n in c.needs)
                if (n != null && n.id != star && n.id != "faith" && n.id != "money") subs.AddRange(ForItem(n.id, n.value));
            subs.Add(new Sub { Text = "Start \"" + ObjName(craftId.Substring(craftId.LastIndexOf(':') + 1)) + "\" at the Talking skull in your tavern", Detail = "Costs " + Items(c.needs), Target = "players_tavern_builddesk" });
            return subs;
        }

        /// <summary>Where to get things no recipe makes.</summary>
        static string Source(string id)
        {
            switch (id)
            {
                case "marble": return "Mine it at the marble quarry (west of the stone workyard).";
                case "stone": return "Break rocks with a pickaxe, or the stone quarry.";
                case "wood": return "Chop trees with an axe.";
                case "flitch": case "wooden_plank": case "wood_balk_1": return "Made from logs at the sawhorse and Carpenter's workbench.";
                case "ore_metal": return "Mine iron ore in the mines or the dungeon.";
                case "fish_frog_green": return "Clotho sells up to 10; catch more at the swamp fishing spot with Moth bait.";
                case "honey": return "Two wild hives north of the old graveyard refill daily, or build beehives.";
                case "fruit:berry": return "Pick berries from bushes in the forest.";
                case "skull": return "Take them from bodies on the morgue table, or skeletons in the dungeon.";
                case "blood": return "Drain it from bodies on the morgue table.";
                case "ink:ink_jar": return "Buy it from the Astrologer.";
                case "cover:cover_hard": return "Buy it from the Astrologer.";
                case "nails_bloody": return "Iron Maidens in the dungeon drop them.";
                case "seed_oil": return "Press hemp seeds in the vine press.";
                case "merchant_traide_license": return "Buy it at the Royal Services box (needs Rightful Citizen status).";
            }
            return "Found, bought or dropped in the world.";
        }
    }
}
