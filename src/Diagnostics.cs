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
    }
}
