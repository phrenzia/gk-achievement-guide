using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GKQuestHelper
{
    /// <summary>
    /// Where weekly NPCs are and on which day. Starts from what the game's own dialogue says
    /// ("I come here every (d6)") and learns from where you actually see each NPC.
    /// Days in game text are icons (d1)..(d6), which match Sins.SinType 1..6 (Sloth..Pride).
    /// </summary>
    public static class Schedule
    {
        public class Visit
        {
            public int Sin;          // 1..6
            public string ZoneId;    // game zone id, e.g. "church"
            public string Note;      // extra hint from the game's text
            public bool FromHint;    // the game only hints at it
        }

        // From the game's dialogue (see lang dump): bishop_1_8, inquisitor_2_9a_7 + task_inquisitor_talk,
        // horadric_2_1d_8, horadric_2_1h_12, actor_2_1c_3, actress_2b_1a_6_1 (Snake: "every (d3) he still tries to open that gate").
        static readonly Dictionary<string, Visit> Known = new Dictionary<string, Visit>
        {
            { "npc_astrologer", new Visit { Sin = 1, ZoneId = "sealight", Note = "at the Lighthouse" } },
            { "npc_inquisitor", new Visit { Sin = 2, ZoneId = "hill", Note = "on Witch Hill" } },
            { "npc_cultist",    new Visit { Sin = 3, ZoneId = "cellar", Note = "at the dungeon gate in the Church Cellar" } },
            { "npc_merchant",   new Visit { Sin = 4, ZoneId = "vilage", Note = "trades in the Village; his barn is just south of the tavern" } },
            { "npc_actress",    new Visit { Sin = 5, ZoneId = "tavern", Note = "at the tavern" } },
            { "npc_bishop",     new Visit { Sin = 6, ZoneId = "church", Note = "at the Church" } },
        };

        static readonly Regex DayTag = new Regex(@"\(d([1-6])\)", RegexOptions.Compiled);
        static readonly Regex Named = new Regex(@"<([^<>]+)>", RegexOptions.Compiled);
        static Dictionary<string, string> _nameToId;

        public static string ZoneName(string zoneId) => string.IsNullOrEmpty(zoneId) ? "" : Text.LOr("zone_" + zoneId, Text.Humanize(zoneId));

        /// <summary>The visit we believe in most: what you've seen yourself, else the game's text.</summary>
        public static Visit For(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return null;
            var seen = Store.Data.Sightings.Where(s => s.NpcId == npcId)
                .GroupBy(s => s.Sin).OrderByDescending(g => g.Sum(x => x.Count)).FirstOrDefault();
            Known.TryGetValue(npcId, out var known);
            if (seen != null)
            {
                var zone = seen.GroupBy(s => s.ZoneId).OrderByDescending(g => g.Sum(x => x.Count)).First().Key;
                return new Visit { Sin = seen.Key, ZoneId = zone, Note = known != null && known.Sin == seen.Key ? known.Note : "seen there by you" };
            }
            return known;
        }

        public static bool IsWeeklyVisitor(string npcId) => Known.ContainsKey(npcId) || Store.Data.Sightings.Any(s => s.NpcId == npcId);

        public static string Describe(string npcId, int today, out int nextDay)
        {
            nextDay = -1;
            var v = For(npcId);
            if (v == null) return null;
            nextDay = Week.NextDayWithSin(today, v.Sin);
            string where = ZoneName(v.ZoneId);
            string when = "every " + Week.NameOfSin(v.Sin) + " (" + Week.RelDays(nextDay, today) + ")";
            return (where.Length > 0 ? where + " · " : "") + when + (v.FromHint ? " · from a hint" : "");
        }

        /// <summary>Sins mentioned with (dN) icons in a raw game string.</summary>
        public static List<int> DaysIn(string raw)
        {
            var list = new List<int>();
            if (string.IsNullOrEmpty(raw)) return list;
            foreach (Match m in DayTag.Matches(raw)) list.Add(m.Groups[1].Value[0] - '0');
            return list;
        }

        /// <summary>NPC ids for &lt;Names&gt; in a raw game string, e.g. "Talk with the &lt;Merchant&gt;".</summary>
        public static List<string> NpcsIn(string raw)
        {
            var ids = new List<string>();
            if (string.IsNullOrEmpty(raw)) return ids;
            var map = NameMap();
            foreach (Match m in Named.Matches(raw))
                if (map.TryGetValue(m.Groups[1].Value.Trim().ToLowerInvariant(), out var id) && !ids.Contains(id)) ids.Add(id);
            return ids;
        }

        static Dictionary<string, string> NameMap()
        {
            if (_nameToId != null && _nameToId.Count > 0) return _nameToId;
            var map = new Dictionary<string, string>();
            var ids = new List<string>(Known.Keys);
            try { ids.AddRange(MainGame.me.save.known_npcs.npcs.Select(n => n.npc_id)); } catch { }
            ids.AddRange(new[] { "talking_skull", "donkey", "npc_witch", "npc_tavern owner", "npc_actor", "npc_miller", "npc_farmer", "npc_blacksmith", "npc_engineer", "npc_carpenter", "npc_beekeeper", "npc_light_keeper", "npc_potter", "npc_gypsy" });
            foreach (var id in ids.Distinct())
            {
                var n = Text.L(id);
                if (!string.IsNullOrEmpty(n) && !map.ContainsKey(n.ToLowerInvariant())) map[n.ToLowerInvariant()] = id;
            }
            map["great inquisitor"] = "npc_inquisitor";
            map["old astrologer"] = "npc_astrologer";
            _nameToId = map;
            return map;
        }

        // ---------- learning from what you see ----------
        static float _nextScan;

        /// <summary>Every few seconds, note which weekly NPCs are in the world today and in which zone.</summary>
        public static void Learn()
        {
            if (UnityEngine.Time.unscaledTime < _nextScan || !GameData.InGame) return;
            _nextScan = UnityEngine.Time.unscaledTime + 5f;
            int today = Week.Today, sin = Week.SinOfDay(today);
            foreach (var id in Known.Keys)
            {
                try
                {
                    var list = WorldMap.GetWorldGameObjectsByObjId(id);
                    if (list == null) continue;
                    foreach (var w in list)
                    {
                        if (w == null || !w.gameObject.activeInHierarchy) continue;
                        var zone = w.GetMyWorldZoneId();
                        if (string.IsNullOrEmpty(zone)) continue;
                        var rec = Store.Data.Sightings.FirstOrDefault(s => s.NpcId == id && s.Sin == sin && s.ZoneId == zone);
                        if (rec == null) { Store.Data.Sightings.Add(rec = new Sighting { NpcId = id, Sin = sin, ZoneId = zone }); Store.MarkDirty(); }
                        if (rec.LastDay != today) { rec.LastDay = today; rec.Count++; Store.MarkDirty(); }
                        break;
                    }
                }
                catch { }
            }
        }
    }

    public class Sighting
    {
        public string NpcId;
        public int Sin;
        public string ZoneId;
        public int Count;
        public int LastDay = -1;
    }
}
