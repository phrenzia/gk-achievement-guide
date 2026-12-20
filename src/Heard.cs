using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>Per-save storage for heard events, notes and pins.</summary>
    public static class Store
    {
        static string _loadedFor;
        public static SaveExtras Data = new SaveExtras();
        static bool _dirty;

        static string Dir => Path.Combine(BepInEx.Paths.ConfigPath, "GKQuestHelper");

        public static string SaveName
        {
            get
            {
                try
                {
                    var n = MainGame.me?.save_slot?.filename_no_extension;
                    if (!string.IsNullOrEmpty(n)) return n;
                }
                catch { }
                return "default";
            }
        }

        /// <summary>Load the extras file when the active save changes.</summary>
        public static void EnsureLoaded()
        {
            var name = SaveName;
            if (name == _loadedFor) return;
            Flush();
            _loadedFor = name;
            Data = new SaveExtras();
            try
            {
                var p = Path.Combine(Dir, name + ".json");
                if (File.Exists(p)) Data = JsonConvert.DeserializeObject<SaveExtras>(File.ReadAllText(p)) ?? new SaveExtras();
            }
            catch (Exception e) { Plugin.Log.LogWarning("Could not read helper data: " + e.Message); }
        }

        public static void MarkDirty() => _dirty = true;

        public static void Flush()
        {
            if (!_dirty || _loadedFor == null) return;
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(Path.Combine(Dir, _loadedFor + ".json"), JsonConvert.SerializeObject(Data, Formatting.Indented));
                _dirty = false;
            }
            catch (Exception e) { Plugin.Log.LogWarning("Could not save helper data: " + e.Message); }
        }

        public static string Note(string id) => id != null && Data.Notes.TryGetValue(id, out var n) ? n : "";
        public static void SetNote(string id, string text)
        {
            if (id == null) return;
            if (string.IsNullOrEmpty(text)) Data.Notes.Remove(id); else Data.Notes[id] = text;
            MarkDirty();
        }

        public static bool IsPinned(string id) => Data.Pinned.Contains(id);
        public static void TogglePin(string id)
        {
            if (!Data.Pinned.Remove(id)) Data.Pinned.Add(id);
            MarkDirty();
        }
    }

    /// <summary>Catches NPC lines that mention a future day and turns them into "Heard" tasks.</summary>
    public static class Heard
    {
        static readonly string[] Sins = { "greed", "sloth", "wrath", "envy", "glut", "lust", "pride" };
        static readonly Regex SinDay = new Regex(
            @"\(d([1-6])\)" +                                                                  // game day icon, e.g. (d2)
            @"|\(\s*(?:sin_)?(sloth|wrath|envy|glut|gluttony|lust|pride)\s*\)" +              // icon tag, e.g. (wrath)
            @"|\bday\s+of\s+(sloth|wrath|envy|gluttony|lust|pride)\b" +                    // "day of Wrath"
            @"|\b(sloth|wrath|envy|gluttony|lust|pride)(?:'s)?\s+day\b",                    // "Wrath day"
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex InDays = new Regex(@"\bin\s+(\d+|two|three|four|five|six|a\s+couple\s+of)\s+days?\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex AfterTomorrow = new Regex(@"\bday\s+after\s+tomorrow\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex Tomorrow = new Regex(@"\btomorrow\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex NextWeek = new Regex(@"\bnext\s+week\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex Tonight = new Regex(@"\b(tonight|this\s+evening|later\s+today)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        static readonly Dictionary<string, int> Words = new Dictionary<string, int>
            { { "two", 2 }, { "three", 3 }, { "four", 4 }, { "five", 5 }, { "six", 6 } };

        static string _lastLine;

        public static void OnLine(long speakerId, string key, bool isPlayer)
        {
            if (isPlayer || string.IsNullOrEmpty(key)) return;
            string raw;
            try { raw = GJL.L(key); } catch { return; }
            if (string.IsNullOrEmpty(raw) || raw == _lastLine) return;
            _lastLine = raw;

            string npcId = "", npcName = "Someone";
            try
            {
                var wgo = WorldMap.GetWorldGameObjectByUniqueId(speakerId, false);
                if (wgo != null)
                {
                    npcId = wgo.obj_id ?? "";
                    npcName = Text.LOr(npcId, Text.Humanize(npcId));
                }
            }
            catch { }

            int today = Week.Today;
            string clean = Text.Clean(raw);
            if (Plugin.CfgLogDialogue.Value) Log(today, npcName, npcId, clean);

            if (!TryFindDay(raw, today, out int due, out string when)) return;
            if (due < today) return;

            Store.EnsureLoaded();
            var list = Store.Data.Heard;
            if (list.Any(h => h.NpcId == npcId && h.DueDay == due && h.Line == clean)) return;

            var ev = new HeardEvent
            {
                Id = "heard_" + today + "_" + npcId + "_" + Math.Abs(clean.GetHashCode()),
                NpcId = npcId,
                NpcName = npcName,
                Line = clean,
                Summary = Summarize(clean),
                HeardOnDay = today,
                DueDay = due,
                When = when,
            };
            list.Add(ev);
            Store.MarkDirty();
            Store.Flush();
            Plugin.Log.LogInfo($"Heard from {npcName}: \"{clean}\" -> day {due} ({when})");
            Plugin.Instance?.Toast("Noted: " + ev.Summary, when + " · " + npcName);
        }

        public static bool TryFindDay(string raw, int today, out int due, out string when)
        {
            due = -1; when = null;
            var m = SinDay.Match(raw);
            if (m.Success)
            {
                int sin;
                if (m.Groups[1].Success) sin = m.Groups[1].Value[0] - '0';
                else
                {
                    string w = (m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Success ? m.Groups[3].Value : m.Groups[4].Value).ToLowerInvariant();
                    if (w == "gluttony") w = "glut";
                    sin = Array.IndexOf(Sins, w);
                }
                if (sin > 0)
                {
                    due = Week.NextDayWithSin(today, sin, allowToday: true);
                    when = Week.NameOfDay(due);
                    return true;
                }
            }
            var clean = Text.Clean(raw);
            if (AfterTomorrow.IsMatch(clean)) { due = today + 2; when = Week.NameOfDay(due); return true; }
            if (Tomorrow.IsMatch(clean)) { due = today + 1; when = "tomorrow (" + Week.NameOfDay(due) + ")"; return true; }
            var d = InDays.Match(clean);
            if (d.Success)
            {
                var g = d.Groups[1].Value.ToLowerInvariant();
                int n = int.TryParse(g, out var x) ? x : Words.TryGetValue(g, out var y) ? y : 2;
                if (n > 0 && n < 30) { due = today + n; when = Week.NameOfDay(due); return true; }
            }
            if (NextWeek.IsMatch(clean)) { due = today + 6; when = "next week (" + Week.NameOfDay(due) + ")"; return true; }
            if (Tonight.IsMatch(clean)) { due = today; when = "tonight"; return true; }
            return false;
        }

        static string Summarize(string line)
        {
            // keep the sentence that holds the time words
            var parts = Regex.Split(line, @"(?<=[.!?])\s+");
            foreach (var p in parts)
                if (SinDay.IsMatch(p) || Tomorrow.IsMatch(p) || InDays.IsMatch(p) || NextWeek.IsMatch(p) || Tonight.IsMatch(p))
                    return Text.Short(p.Trim(), 64);
            return Text.Short(line, 64);
        }

        static void Log(int day, string name, string id, string line)
        {
            try
            {
                var dir = Path.Combine(BepInEx.Paths.ConfigPath, "GKQuestHelper");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "dialogue_log.txt"), $"[day {day} {Week.NameOfDay(day)}] {name} ({id}): {line}\n");
            }
            catch { }
        }

        /// <summary>Visible heard events, oldest first. Events a day past their date drop off.</summary>
        public static IEnumerable<HeardEvent> Active()
        {
            int today = Week.Today;
            return Store.Data.Heard.Where(h => !h.Dismissed && h.DueDay >= today).OrderBy(h => h.DueDay);
        }
    }

    [HarmonyPatch(typeof(SpeechBubbleGUI), nameof(SpeechBubbleGUI.ShowMessage),
        new Type[] { typeof(long), typeof(string), typeof(Transform), typeof(GJCommons.VoidDelegate), typeof(bool), typeof(bool),
                     typeof(SpeechBubbleGUI.SpeechBubbleType), typeof(bool), typeof(SmartSpeechEngine.VoiceID) })]
    static class SpeechPatch
    {
        static void Postfix(long speaker_id, string txt, bool is_player)
        {
            try { Heard.OnLine(speaker_id, txt, is_player); }
            catch (Exception e) { Plugin.Log.LogWarning("Heard hook: " + e.Message); }
        }
    }
}
