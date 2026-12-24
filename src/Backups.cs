using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>
    /// Safety copies of the save. While a goal with a one-way choice is open, the last save from before that choice is kept as its own
    /// slot in the load menu. Also keeps the last few saves in a folder. Only ever copies: the slot being played is never written.
    /// </summary>
    public static class Backups
    {
        const string Mark = "-before-";
        const int Keep = 10;

        // goal id, the condition that says the choice is behind you (from then on its copy is left alone),
        // and optionally when to start copying, for a choice that can come straight after its goal opens
        static readonly string[][] Risky =
        {
            new[] { "betray", "phrase:@inquisitor_evidence | ach:betray_gerry" },
            new[] { "gc_golems", "ach:dlc_refugees_s28 | ach:dlc_refugees_s37" },
            new[] { "gc_ending", "ach:dlc_refugees_s40 | taskseen:dlc_refugees_s_ev_61_koukol", "taskseen:s_ev_33_ask_chain" },
            new[] { "bss_smiler", "task:dlc_souls_s44 | ach:dlc_souls_s_s_46" },
            new[] { "portal", "ach:hidden_portal" },
        };

        static string _slot;
        static DateTime _seen;

        public static void Tick(Ctx c)
        {
            if (!Plugin.CfgBackups.Value) return;
            var slot = MainGame.me?.save_slot?.filename_no_extension;
            if (string.IsNullOrEmpty(slot) || slot.Contains(Mark)) return;
            var dir = Application.persistentDataPath;
            var dat = Path.Combine(dir, slot + ".dat");
            var info = Path.Combine(dir, slot + ".info");
            if (!File.Exists(dat) || !File.Exists(info)) return;
            var at = File.GetLastWriteTimeUtc(dat);
            if (slot == _slot && at == _seen) return;
            if ((DateTime.UtcNow - at).TotalSeconds < 1) return; // let the game finish writing
            _slot = slot; _seen = at;
            try
            {
                Archive(slot, dat, info, at);
                foreach (var r in Risky)
                {
                    var g = AchievementRoute.Goals.FirstOrDefault(x => x.Id == r[0]);
                    if (g == null || !c.Eval(r.Length > 2 ? r[2] : g.Unlock) || c.Eval(r[1])) continue;
                    CopySlot(slot, slot + Mark + r[0], "Before: " + g.Title, dat, info);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("Safety copy failed: " + e.Message); }
        }

        static void CopySlot(string slot, string name, string label, string dat, string info)
        {
            var dir = Application.persistentDataPath;
            var data = SaveSlotData.FromJSON(File.ReadAllText(info));
            if (data == null) return;
            // a copy you have loaded and played on is yours now: leave it alone
            var old = Path.Combine(dir, name + ".info");
            if (File.Exists(old) && !(SaveSlotData.FromJSON(File.ReadAllText(old))?.real_time ?? "").StartsWith("Before: ")) return;
            data.real_time = label + " (" + data.real_time + ")";
            File.Copy(dat, Path.Combine(dir, name + ".dat"), true);
            File.WriteAllText(Path.Combine(dir, name + ".info"), data.ToJSON());
            // the guide's own notes and pins for that slot
            var cfg = Path.Combine(BepInEx.Paths.ConfigPath, "GKQuestHelper");
            var extras = Path.Combine(cfg, slot + ".json");
            if (File.Exists(extras)) File.Copy(extras, Path.Combine(cfg, name + ".json"), true);
            Plugin.Log.LogInfo("Safety copy: " + name);
        }

        static void Archive(string slot, string dat, string info, DateTime at)
        {
            var dir = Path.Combine(BepInEx.Paths.ConfigPath, "GKQuestHelper", "backups");
            Directory.CreateDirectory(dir);
            var stem = Path.Combine(dir, slot + "_" + at.ToLocalTime().ToString("yyyy-MM-dd_HH-mm-ss"));
            if (File.Exists(stem + ".dat")) return;
            File.Copy(dat, stem + ".dat");
            File.Copy(info, stem + ".info", true);
            foreach (var old in Directory.GetFiles(dir, slot + "_*.dat").OrderByDescending(f => f).Skip(Keep))
            {
                File.Delete(old);
                File.Delete(Path.ChangeExtension(old, ".info"));
            }
        }
    }
}
