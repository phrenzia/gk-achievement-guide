using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>
    /// What a tavern event needs to be an "excellent" one. The guests only buy what Yorick himself holds (his own inventory, not the
    /// cellar), up to a limit set by the tavern's quality. Every item sold adds how well it suits that event, and the total has to
    /// pass the event's mark. Star rating matters only through that number: silver beer suits a Graveyard Fest better than gold.
    /// </summary>
    public static class Tavern
    {
        const string Barman = "npc_tavern_barman";

        // goods to suggest for each event, easiest first
        static readonly Dictionary<string, string[]> Goods = new Dictionary<string, string[]>
        {
            { "alcofest", new[] { "cup_beer:1", "cup_beer:2", "cup_beer:3" } },
            { "stand_up", new[] { "cup_beer:2", "cup_beer:3" } },
            { "rat_race", new[] { "cup_beer:3" } },
            { "sharmel_song", new[] { "bottle_red_vine:1", "bottle_red_vine:2", "bottle_red_vine:3", "meal:burger:2", "meal:burger:3" } },
        };

        static readonly Dictionary<string, string> Tips = new Dictionary<string, string>
        {
            { "alcofest", "Bronze or silver-star beer and mead suit it best, gold is a little worse. Wine hardly counts." },
            { "stand_up", "Silver or gold-star beer and mead suit it best. Wine hardly counts." },
            { "rat_race", "Gold-star beer and mead suit it best, and cakes and pastries. Wine hardly counts." },
            { "sharmel_song", "Red wine of any quality, silver or gold-star burgers and pasta suit it best, and you can mix them. Beer counts for half." },
        };

        static float Mark(TavernEventDefinition.TavernEventType t)
        {
            switch (t)
            {
                case TavernEventDefinition.TavernEventType.Aclofest: return TavernEventDefinition.ACHIEVEMENT_COEFF_ALCOFEST;
                case TavernEventDefinition.TavernEventType.Standup: return TavernEventDefinition.ACHIEVEMENT_COEFF_STAND_UP;
                case TavernEventDefinition.TavernEventType.Sharmel_song: return TavernEventDefinition.ACHIEVEMENT_COEFF_SHARMEL_SONG;
                default: return TavernEventDefinition.ACHIEVEMENT_COEFF_RAT_RACE;
            }
        }

        /// <summary>The event's total for these goods: the best suited sell first, until the guests have had enough.</summary>
        public static float Score(IEnumerable<KeyValuePair<float, int>> goods, int max)
        {
            float sum = 0f;
            foreach (var g in goods.OrderByDescending(x => x.Key))
            {
                int n = Math.Min(max, g.Value);
                if (n <= 0) break;
                sum += g.Key * n; max -= n;
            }
            return sum;
        }

        /// <summary>How many more of one kind lift these goods past the mark (-1: more than the guests will buy).</summary>
        public static int Needed(List<KeyValuePair<float, int>> goods, float suits, float mark, int max)
        {
            for (int n = 0; n <= max; n++)
                if (Score(goods.Concat(new[] { new KeyValuePair<float, int>(suits, n) }), max) > mark) return n;
            return -1;
        }

        /// <summary>Drinks to sell from the cellar for one reputation star: the count matters, their quality and price don't.</summary>
        public static int DrinksPerStar(float quality)
        {
            float perItem = PlayersTavernEngine.CalculateCorrecterCoeff(quality, 1f) * PlayersTavernEngine.MONEY_TO_REPUTATION
                * (quality > 55f ? 1.2f : quality > 30f ? 1.1f : 1f);
            return perItem > 0f ? Mathf.CeilToInt(1f / perItem) : 0;
        }

        public static float Quality() => WorldZone.GetZoneByID("players_tavern")?.GetTotalQuality() ?? 0f;

        static string Label(string id)
        {
            var star = id.EndsWith(":3") ? "gold-star " : id.EndsWith(":2") ? "silver-star " : "bronze-star ";
            return star + (id.StartsWith("cup_beer") ? "beer" : id.StartsWith("bottle_red_vine") ? "red wine" : "burgers");
        }

        static int InCellar(string id)
        {
            int n = 0;
            foreach (var inv in WorldZone.GetZoneByID("player_tavern_cellar")?.GetMultiInventory() ?? new List<Inventory>())
                n += inv.data.inventory.Where(i => i != null && i.id == id).Sum(i => i.value);
            return n;
        }

        /// <summary>The line about Yorick's stock, and how to make more goods when you don't own enough.</summary>
        public static List<Sub> Stock(string eventId)
        {
            var subs = new List<Sub>();
            var ev = GameBalance.me.GetDataOrNull<TavernEventDefinition>(eventId);
            var yorick = WorldMap.GetWorldGameObjectByObjId(Barman, true);
            if (ev == null || yorick == null) return subs;
            int type = (int)ev.type;
            float mark = Mark(ev.type);
            int max = Mathf.RoundToInt(ev.max_food_sold.EvaluateFloat(yorick, MainGame.me.player));
            float Suits(string id) => GameBalance.me.GetDataOrNull<ItemDefinition>(id)?.tavern_event_coeffs[type] ?? 0f;

            var has = yorick.data.inventory.Where(i => i?.definition != null && i.definition.can_insert_into_barmen)
                .Select(i => new KeyValuePair<float, int>(i.definition.tavern_event_coeffs[type], i.value)).ToList();
            float score = Score(has, max);
            string state = "suits the event: " + Mathf.FloorToInt(score) + ", needs more than " + mark;
            if (score > mark)
            {
                subs.Add(new Sub { Text = "Yorick has enough of the right goods (" + state + ")", Done = true });
                return subs;
            }

            // the first kind you own enough of; otherwise the kind you are closest with
            string pick = null; int need = -1, own = 0; float best = -1f;
            foreach (var id in Goods[eventId])
            {
                int n = Needed(has, Suits(id), mark, max);
                if (n < 0) continue;
                int o = Howto.Count(id) + InCellar(id);
                float part = Math.Min(1f, o / (float)Math.Max(1, n));
                if (part <= best) continue;
                pick = id; need = n; own = o; best = part;
            }
            if (pick == null)
            {
                subs.Add(new Sub { Text = "Raise your tavern's quality first: the guests buy only " + max + " items", Detail = "That is too few for an excellent event, whatever Yorick sells.", Target = "players_tavern_builddesk" });
                return subs;
            }
            int cellar = InCellar(pick);
            subs.Add(new Sub
            {
                Text = "Give Yorick " + need + (has.Count > 0 ? " more " : " ") + Label(pick) + " (" + state + ")",
                Detail = "Talk to Yorick behind the bar, pick 'Show me your inventory' and move the goods in. The cellar doesn't count for events. "
                    + "You carry " + Howto.Count(pick) + (cellar > 0 ? ", and " + cellar + " are in the cellar, where they get sold day by day" : "") + ". " + Tips[eventId],
                Target = Barman + "|players_tavern_builddesk",
            });
            if (own < need) subs.AddRange(Howto.ForItem(pick, need));
            return subs;
        }
    }
}
