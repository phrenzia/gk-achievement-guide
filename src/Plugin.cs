using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace GKQuestHelper
{
    [BepInPlugin(Guid, "GK Quest Helper", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "gkquesthelper.ledger";
        public const string Version = "0.1.0";

        public static Plugin Instance;
        public static ManualLogSource Log;

        public ConfigEntry<bool> CfgEnabled;
        public ConfigEntry<float> CfgX, CfgY, CfgScale, CfgTrailOpacity;
        public ConfigEntry<bool> CfgShowDoNext, CfgHideInMenus, CfgAnchor, CfgBehindGameUi;
        public ConfigEntry<float> CfgGap;
        public float UiScale = 1f;

        /// <summary>Panel top in panel units (screen pixels up to 1440p): under the tracker when anchored, else the saved Y.</summary>
        public float PanelY
        {
            get
            {
                if (CfgAnchor.Value && TrackerBottom > 0 && UiScale > 0) return TrackerBottom / UiScale + CfgGap.Value;
                return CfgY.Value;
            }
        }
        public static ConfigEntry<bool> CfgLogDialogue, CfgDumpText, CfgBackups;
        public ConfigEntry<KeyCode> CfgJournalKey, CfgGuideKey, CfgFoldKey;

        public Snapshot Snap = new Snapshot();
        public const string ActiveGuideId = "g_active";
        public string GuideId = ActiveGuideId;   // by default the trail follows the guide's current step
        public bool Folded, Hidden, TrailOn = true, TypingInNotes;

        readonly Overlay _overlay = new Overlay();
        readonly Journal _journal = new Journal();
        readonly Guide _guide = new Guide();
        float _nextRefresh, _nextFlush;
        string _toast, _toastSub;
        float _toastUntil;

        /// <summary>While true, the game's own keyboard/mouse reading returns nothing.</summary>
        public static bool BlockGameInput => Instance != null && Instance._journal.Open;

        void Awake()
        {
            Instance = this;
            Log = Logger;
            CfgEnabled = Config.Bind("General", "Enabled", true, "Turn the whole helper on or off.");
            CfgX = Config.Bind("Overlay", "X", 14f, "Left edge of the quest panel (in 1080p pixels). You can also drag the panel by its title.");
            CfgY = Config.Bind("Overlay", "Y", 200f, "Top edge of the quest panel (in 1080p pixels). Only used when AnchorUnderDayTracker is off.");
            CfgAnchor = Config.Bind("Overlay", "AnchorUnderDayTracker", true, "Keep the panel just under the game's day-tracker circle at any resolution. Dragging the panel away turns this off; dropping it back under the circle turns it on again.");
            CfgGap = Config.Bind("Overlay", "GapUnderDayTracker", 10f, "Space between the day tracker and the panel (in 1080p pixels).");
            CfgScale = Config.Bind("Overlay", "Scale", 1f, "Size of the overlay and journal (1 = normal).");
            CfgShowDoNext = Config.Bind("Overlay", "ShowDoNext", true, "Show the Do Next (progression) panel under the quests.");
            CfgBehindGameUi = Config.Bind("Overlay", "BehindGameUi", true, "Draw the panel and arrow underneath the game's own speech bubbles, windows and hints. Turn off to draw them on top as before.");
            CfgHideInMenus = Config.Bind("Overlay", "HideInMenus", true, "(No longer used: the panel now always stays up; the direction arrow hides while a game window is open.)");
            CfgTrailOpacity = Config.Bind("Guide", "TrailOpacity", 0.35f, "How visible the direction arrow is (0..1, at least 0.6).");
            CfgLogDialogue = Config.Bind("Heard", "LogDialogue", true, "Write every NPC line to BepInEx/config/GKQuestHelper/dialogue_log.txt (helps improve day detection).");
            CfgDumpText = Config.Bind("Heard", "DumpGameText", false, "Once per language, write the game's text table to BepInEx/config/GKQuestHelper (used to improve the helper).");
            CfgBackups = Config.Bind("General", "SafetyCopies", true, "Before a one-way story choice, keep a copy of your last save as an extra slot in the load menu, and keep your last 10 saves in BepInEx/config/GKQuestHelper/backups.");
            CfgJournalKey = Config.Bind("Keys", "Journal", KeyCode.J, "Open/close the full journal.");
            CfgGuideKey = Config.Bind("Keys", "ToggleTrail", KeyCode.G, "Show/hide the trail, marker and glow.");
            CfgFoldKey = Config.Bind("Keys", "FoldOverlay", KeyCode.F6, "Press once to fold the overlay to one line, again to hide it, again to show it.");

            try
            {
                new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
                Log.LogInfo("GK Quest Helper " + Version + " loaded.");
            }
            catch (Exception e) { Log.LogError("Harmony patching failed: " + e); }
        }

        void Update()
        {
            if (!CfgEnabled.Value) return;
            if (Time.unscaledTime > 8f) Diagnostics.DumpLanguageOnce();
            if (CfgDumpText.Value) { Diagnostics.DumpRecipesOnce(); Diagnostics.DumpAchievementsOnce(); Diagnostics.DumpWorldOnce(); }
            if (!GameData.InGame) { if (_journal.Open) _journal.Open = false; return; }

            if (!TypingInNotes)
            {
                if (Input.GetKeyDown(CfgJournalKey.Value)) { _journal.Open = !_journal.Open; RefreshSoon(); }
                if (Input.GetKeyDown(CfgGuideKey.Value) && !_journal.Open) { TrailOn = !TrailOn; Toast(TrailOn ? "Trail on" : "Trail off", null); }
                if (Input.GetKeyDown(CfgFoldKey.Value) && !_journal.Open)
                {
                    if (Hidden) { Hidden = false; Folded = false; }
                    else if (Folded) Hidden = true;
                    else Folded = true;
                }
            }
            if (_journal.Open && Input.GetKeyDown(KeyCode.Escape)) { _journal.Open = false; TypingInNotes = false; }
            if (!_journal.Open) TypingInNotes = false;

            MeasureTracker();
            try { Schedule.Learn(); } catch { }
            // a refresh runs one section per frame (see GameData.Step) so it never stalls a single frame
            if (GameData.Refreshing || Time.unscaledTime > _nextRefresh)
            {
                if (!GameData.Refreshing) _nextRefresh = Time.unscaledTime + 1.5f;
                try
                {
                    var done = GameData.Step();
                    if (done != null)
                    {
                        Snap = done;
                        if (GameData.SlowestMs > 8 && Time.unscaledTime > _nextSlowLog) { _nextSlowLog = Time.unscaledTime + 30f; Log.LogInfo("Slow refresh part: " + GameData.SlowestStage()); }
                    }
                }
                catch (Exception e) { Log.LogWarning("Refresh failed: " + e.Message); }
            }
            try { _guide.Update(Snap.Find(GuideId)); } catch (Exception e) { Log.LogDebug("guide: " + e.Message); }

            if (Time.unscaledTime > _nextFlush) { _nextFlush = Time.unscaledTime + 10f; Store.Flush(); }
        }

        void OnApplicationQuit() => Store.Flush();

        /// <summary>Bottom edge of the game's day-tracker circle in screen pixels (GUI y-down), or -1.</summary>
        public float TrackerBottom = -1;
        /// <summary>Right edge of the day tracker in screen pixels, measured together with its bottom.</summary>
        public float TrackerRight;
        float _rawRight;

        /// <summary>The highest the panel may sit at this x (panel units): just under the day tracker where it is above the panel, else the screen's top.</summary>
        public float TopLimit(float x)
            => OverTracker(x) ? TrackerBottom / UiScale + CfgGap.Value : 0f;

        public bool OverTracker(float x) => TrackerBottom > 0 && UiScale > 0 && x < TrackerRight / UiScale;
        float _nextSlowLog;
        float _nextTrackerCheck;

        void MeasureTracker()
        {
            if (Time.unscaledTime < _nextTrackerCheck) return;
            _nextTrackerCheck = Time.unscaledTime + 1f;
            // the day tracker slides away while a game window is open and back in after: measuring then makes the panel
            // jump and creep. Keep the last good spot; take a new one only with no window open, the same twice in a row,
            // or after the screen size changes.
            bool screenChanged = Screen.width != _lastW || Screen.height != _lastH;
            _lastW = Screen.width; _lastH = Screen.height;
            bool calm = true;
            try { calm = BaseGUI.all_guis_closed; } catch { }
            if (!calm && !screenChanged && TrackerBottom > 0) return;
            float raw = MeasureTrackerRaw();
            if (raw <= 0) { if (screenChanged) TrackerBottom = -1; return; }
            if (TrackerBottom <= 0 || screenChanged || Mathf.Abs(raw - _lastRaw) < 0.5f) { TrackerBottom = raw; TrackerRight = _rawRight; }
            _lastRaw = raw;
        }

        int _lastW, _lastH;
        float _lastRaw = -1;

        float MeasureTrackerRaw()
        {
            float bottom = -1;
            try
            {
                var hud = GUIElements.me?.hud;
                var cam = MainGame.me?.gui_cam;
                if (hud == null || cam == null || hud.sins_circle == null) return -1;
                var widgets = new System.Collections.Generic.List<UIWidget>();
                widgets.AddRange(hud.sins_circle.GetComponentsInChildren<UIWidget>(false));
                if (hud.sin_icons != null)
                    foreach (var icon in hud.sin_icons)
                        if (icon != null) widgets.AddRange(icon.GetComponentsInChildren<UIWidget>(false));
                float lowest = float.MaxValue, right = 0;
                foreach (var w in widgets)
                {
                    if (w == null || w == hud.sin_glow || !w.gameObject.activeInHierarchy || w.alpha <= 0.01f) continue;
                    foreach (var c in w.worldCorners)
                    {
                        var sp = cam.WorldToScreenPoint(c);
                        if (sp.y < lowest) lowest = sp.y; // screen y is bottom-up
                        if (sp.x > right) right = sp.x;
                    }
                }
                _rawRight = right;
                bottom = lowest == float.MaxValue ? -1 : Screen.height - lowest;
            }
            catch (Exception e) { bottom = -1; Log.LogDebug("tracker measure: " + e.Message); }
            return bottom;
        }

        void OnGUI()
        {
            if (!CfgEnabled.Value || !GameData.InGame || !Snap.Ok) { Defer.Clear(); return; }
            GUI.depth = -1000;
            var oldMatrix = GUI.matrix;
            bool recording = false;
            try
            {
                float ui = GameArt.UiK * Mathf.Max(0.5f, CfgScale.Value);
                UiScale = ui;

                bool menus = false;
                try { menus = !BaseGUI.all_guis_closed; } catch { }  // the arrow hides in menus; the panel stays up

                // the research screen's pointer sits on top of the game's own window, in real screen pixels
                ResearchPointer.Draw();

                if (_journal.Open)
                {
                    // the journal is our own window you opened on purpose: it stays on top
                    Defer.Clear();
                    float js = Mathf.Min(Screen.width / Journal.VW, Screen.height / Journal.VH) * Mathf.Min(1f, Mathf.Max(0.5f, CfgScale.Value));
                    float ox = Mathf.Round((Screen.width - Journal.VW * js) / 2f), oy = Mathf.Round((Screen.height - Journal.VH * js) / 2f);
                    GUI.matrix = Matrix4x4.TRS(new Vector3(ox, oy, 0), Quaternion.identity, new Vector3(js, js, 1));
                    GameArt.TextBoost = 1.5f; // the journal is a big window: text at the game's own 2x like its windows
                    GameArt.RefK = 1080f / Journal.VH;
                    try { _journal.Draw(Snap, this); }
                    finally { GameArt.TextBoost = 1f; GameArt.RefK = 0f; }
                    if (Event.current.type == EventType.MouseDown) Event.current.Use(); // a click on a blank part must not reach the mod buttons underneath
                    return;
                }

                // the arrow and the panel go under the game's own UI (speech bubbles, windows, hints)
                var ev = Event.current;
                if (ev.type == EventType.Repaint) recording = CfgBehindGameUi.Value && Defer.Begin();
                // a click on a game bubble or window that covers the panel belongs to the game
                bool gameTakesMouse = CfgBehindGameUi.Value && (ev.isMouse || ev.type == EventType.ScrollWheel) && !_overlay.Holding && Defer.MouseOverGameUi;
                if (gameTakesMouse) return;

                // arrow + glow live in the world, so they use real screen pixels
                if (!menus) _guide.Draw(Snap.Find(GuideId), this, ui);

                if (!Hidden)
                {
                    GUI.matrix = Matrix4x4.Scale(new Vector3(ui, ui, 1));
                    GameArt.RefK = 1f;
                    _overlay.Draw(Snap, this);
                    if (recording)
                    {
                        var r = _overlay.LastRect;
                        PlaceScores.PanelAt(new Rect(r.x * ui, r.y * ui, r.width * ui, r.height * ui));
                    }
                    DrawToast();
                }
            }
            catch (Exception e) { Log.LogWarning("Draw failed: " + e.Message); }
            finally
            {
                GUI.matrix = oldMatrix;
                GameArt.RefK = 0f;
                if (recording) Defer.End();
            }
        }

        void DrawToast()
        {
            if (_toast == null || Time.unscaledTime > _toastUntil) return;
            float x = _overlay.LastRect.xMax + 12, y = _overlay.LastRect.y;
            float w = 320, h = string.IsNullOrEmpty(_toastSub) ? 50 : 70;
            float sw = Screen.width / UiScale, sh = Screen.height / UiScale;
            if (x + w > sw - 4) x = _overlay.LastRect.x - w - 12; // panel dragged to the right: show it on the left
            x = Mathf.Clamp(x, 4, Mathf.Max(4, sw - w - 4)); y = Mathf.Clamp(y, 4, Mathf.Max(4, sh - h - 4));
            float pad = Mathf.Max(12f, Ledger.Margin + 4f);
            Ledger.Window(new Rect(x, y, w, h));
            Ledger.Label(new Rect(x + pad, y + pad - 2, w - pad * 2, 22), _toast, 14, Ledger.Yellow, FontStyle.Bold, TextAnchor.MiddleLeft);
            if (!string.IsNullOrEmpty(_toastSub))
                Ledger.Label(new Rect(x + pad, y + pad + 22, w - pad * 2, 18), _toastSub, 12, Ledger.Text, FontStyle.Normal, TextAnchor.MiddleLeft);
        }

        public void Toast(string title, string sub)
        {
            _toast = Text.Short(title, 40);
            _toastSub = sub;
            _toastUntil = Time.unscaledTime + 4.5f;
            RefreshSoon();
        }

        public void SetGuide(string id)
        {
            GuideId = id;
            TrailOn = true;
            _guide.Reset();
            if (id != null)
            {
                var e = Snap.Find(id);
                if (e != null && e.NoWalk) Toast("No walk needed", string.IsNullOrEmpty(e.TechId) ? "Open the tech tree for this one." : "Click it to open it in the research screen.");
            }
        }

        public void OpenJournalAt(Entry e) { _journal.Show(Snap, e); RefreshSoon(); }

        /// <summary>Research entries: close the journal, open the game's research screen on the right tab and point at the tech.</summary>
        public void GoToResearch(Entry e)
        {
            if (e == null || string.IsNullOrEmpty(e.TechId)) return;
            _journal.Open = false;
            TypingInNotes = false;
            ResearchPointer.Go(e.TechId);
        }
        public void RefreshSoon() => _nextRefresh = 0;
    }

    /// <summary>While the journal is open, the game doesn't see key presses or clicks.</summary>
    [HarmonyPatch]
    static class InputBlock
    {
        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKey)), HarmonyPrefix]
        static bool Key(ref bool __result) { if (!Plugin.BlockGameInput) return true; __result = false; return false; }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKeyDown)), HarmonyPrefix]
        static bool KeyDown(ref bool __result) { if (!Plugin.BlockGameInput) return true; __result = false; return false; }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.AnyKeyDown)), HarmonyPrefix]
        static bool Any(ref bool __result) { if (!Plugin.BlockGameInput) return true; __result = false; return false; }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.AnyClick)), HarmonyPrefix]
        static bool Click(ref bool __result) { if (!Plugin.BlockGameInput) return true; __result = false; return false; }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetDirection)), HarmonyPrefix]
        static bool Dir(ref Vector2 __result) { if (!Plugin.BlockGameInput) return true; __result = Vector2.zero; return false; }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetDirection2)), HarmonyPrefix]
        static bool Dir2(ref Vector2 __result) { if (!Plugin.BlockGameInput) return true; __result = Vector2.zero; return false; }
    }
}
