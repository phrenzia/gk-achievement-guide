using System;
using System.Text.RegularExpressions;

namespace GKQuestHelper
{
    public static class Text
    {
        static readonly Regex NguiTags = new Regex(@"\[(?:[0-9a-fA-F]{6,8}|-|/?[bicsu]|/?sub|/?sup|/?url[^\]]*)\]", RegexOptions.Compiled);
        static readonly Regex DayTags = new Regex(@"\(d([1-6])\)", RegexOptions.Compiled);
        static readonly Regex IconTags = new Regex(@"\([a-zA-Z0-9_*]+\)", RegexOptions.Compiled);
        static readonly Regex Spaces = new Regex(@"\s+", RegexOptions.Compiled);

        /// <summary>Localize a key; returns null when the game has no text for it.</summary>
        public static string L(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            try
            {
                var s = GJL.L(key);
                if (string.IsNullOrEmpty(s) || s == key || s.StartsWith("{") || s.Contains(key)) return null;
                return s;
            }
            catch { return null; }
        }

        public static string LOr(string key, string fallback) => Clean(L(key)) is string s && s.Length > 0 ? s : fallback;

        /// <summary>Strip NGUI colour tags and inline icon tags like (quest).</summary>
        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = NguiTags.Replace(s, "");
            s = DayTags.Replace(s, m => Week.NameOfSin(m.Groups[1].Value[0] - '0'));
            s = IconTags.Replace(s, "");
            s = s.Replace("<", "").Replace(">", "");
            s = s.Replace("\\n", " ").Replace("\n", " ").Replace("\r", " ");
            return Spaces.Replace(s, " ").Trim();
        }

        /// <summary>"quest_bishop_sermon" -> "Bishop sermon"</summary>
        public static string Humanize(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            var s = id.Replace("_", " ").Replace(":", " ").Trim();
            foreach (var p in new[] { "quest ", "ach ", "task ", "dlc " })
                if (s.StartsWith(p, StringComparison.OrdinalIgnoreCase)) s = s.Substring(p.Length);
            if (s.Length == 0) return id;
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        public static string Short(string s, int max)
        {
            if (string.IsNullOrEmpty(s) || s.Length <= max) return s ?? "";
            int cut = s.LastIndexOf(' ', max - 1);
            if (cut < max / 2) cut = max - 1;
            return s.Substring(0, cut).TrimEnd(',', '.', ';', ' ') + "…";
        }
    }

    /// <summary>The game's 6-day week. Each day is named after a sin.</summary>
    public static class Week
    {
        // index 1..6 matches Sins.SinType (Sloth..Pride)
        public static readonly string[] SinWords = { "Greed", "Sloth", "Wrath", "Envy", "Gluttony", "Lust", "Pride" };
        public static readonly string[] Short = { "Gr", "Sl", "Wr", "En", "Gl", "Lu", "Pr" };

        /// <summary>Same maths as the game's HUD / Flow_GetDayOfWeek.</summary>
        public static int SinOfDay(int absDay)
        {
            int dow = ((absDay % 6) + 6) % 6;
            return (12 - dow) % 6 + 1;
        }

        public static string NameOfDay(int absDay) => "Day of " + SinWords[SinOfDay(absDay)];
        public static string NameOfSin(int sin) => "Day of " + SinWords[Math.Max(0, Math.Min(6, sin))];

        /// <summary>Next absolute day (today included) whose sin is <paramref name="sin"/>.</summary>
        public static int NextDayWithSin(int today, int sin, bool allowToday = true)
        {
            for (int k = allowToday ? 0 : 1; k <= 6; k++)
                if (SinOfDay(today + k) == sin) return today + k;
            return today;
        }

        public static string RelDays(int dueDay, int today)
        {
            int d = dueDay - today;
            if (d < 0) return "passed";
            if (d == 0) return "today";
            if (d == 1) return "tomorrow";
            return "in " + d + "d";
        }

        public static int Today
        {
            get
            {
                try { return MainGame.me.save.day; } catch { return 0; }
            }
        }
    }
}
