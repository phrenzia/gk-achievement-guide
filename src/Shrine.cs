using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace GKQuestHelper
{
    /// <summary>
    /// Zone scores, read the way the game reads them, and the Dark Church's count.
    /// The game scores a zone from a list it keeps per zone. A decoration can stand in the room and be missing from that
    /// list, and then it earns nothing: Snake asks for 20 and the room stays short. Such a piece is put back on the list.
    /// </summary>
    public static class Shrine
    {
        public const string Zone = "sacrifice";
        static readonly string[] Pieces =
            { "blood_fountain", "blood_fountain_activated", "skeleton_crucified", "skeleton_crucified_on_wall", "skulls_in_wall", "skulls_on_column" };
        static string _logged;

        static bool Alive(WorldGameObject o) => o != null && !o.is_removed && o.obj_def != null;

        public static float Score(string zoneId)
        {
            var z = WorldZone.GetZoneByID(zoneId, false);
            if (z == null) return 0f;
            return z.GetZoneWGOs().Where(o => Alive(o) && !o.obj_def.ignore_counting_at_zone).Sum(o => o.quality);
        }

        static List<WorldGameObject> Built(string id)
            => WorldMap.GetWorldGameObjectsByObjId(id)?.Where(Alive).ToList() ?? new List<WorldGameObject>();

        /// <summary>Counts every piece standing in the Dark Church, and logs the sum whenever it changes.</summary>
        public static void Check()
        {
            try
            {
                var zone = WorldZone.GetZoneByID(Zone, false);
                if (zone == null) return;
                var list = zone.GetZoneWGOs();
                var lines = new List<string>();
                int added = 0;
                foreach (var o in Pieces.SelectMany(Built))
                {
                    bool counted = list.Contains(o), inside = o.GetMyWorldZone() == zone;
                    string note = counted ? "" : inside ? " [was not counted, added]" : " [outside the zone]";
                    if (!counted && inside)
                    {
                        var all = AccessTools.Field(typeof(WorldZone), "_all_zones")?.GetValue(null) as List<WorldZone>;
                        if (all != null) foreach (var z in all) if (z != null && z != zone) z.GetZoneWGOs().Remove(o);
                        list.Add(o);
                        AccessTools.Field(typeof(WorldGameObject), "_zone")?.SetValue(o, zone);
                        added++;
                    }
                    lines.Add(o.obj_id + " " + o.quality.ToString("0.##") + " at " + (int)o.pos.x + "," + (int)o.pos.y + note);
                }
                // anything else in the room that moves the score, such as something worth less than nothing
                foreach (var o in list.Where(o => Alive(o) && !Pieces.Contains(o.obj_id) && Math.Abs(o.quality) > 0.001f))
                    lines.Add("other: " + o.obj_id + " " + o.quality.ToString("0.##"));
                var sum = "Dark Church score " + Score(Zone).ToString("0.##") + ": " + string.Join("; ", lines);
                if (added == 0 && sum == _logged) return;
                _logged = sum;
                Plugin.Log.LogInfo(sum);
            }
            catch (Exception e) { if (_logged != "x") Plugin.Log.LogWarning("Dark Church check: " + e); _logged = "x"; }
        }

        /// <summary>What the room still needs to reach <paramref name="want"/>.</summary>
        public static List<Sub> Subs(int want)
        {
            var subs = new List<Sub>();
            float have = Score(Zone);
            if (have >= want) return subs;
            subs.Add(new Sub { Text = "Dark Church score: " + have.ToString("0.#") + "/" + want });
            int dry = Built("blood_fountain").Count;
            if (dry > 0)
                subs.Add(new Sub { Text = "Fill the empty Blood fountain with 10 blood (+3" + (dry > 1 ? " each" : "") + ")", Target = "blood_fountain" });
            subs.Add(new Sub
            {
                Text = "Build more at the Dark Design Desk",
                Detail = "Skulls in the wall or in a column: +1 (5 skulls)\nCrucified skeleton: +2 (1 skull, 2 wooden beams, silver-star pumpkin), on the wall: +1\nBlood fountain: +2, and +5 in all once filled",
                Target = "sacrifice_builddesk",
            });
            return subs;
        }
    }
}
