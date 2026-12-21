using System;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>
    /// Opens the game's research screen on the right branch tab and draws a pulsing frame
    /// over the tech to research, until it's bought or the research screen is closed.
    /// </summary>
    public static class ResearchPointer
    {
        static string _tech;
        static float _since;
        static bool _scrolled, _seenOpen;

        public static string Target => _tech;

        public static void Go(string techId)
        {
            if (string.IsNullOrEmpty(techId)) return;
            _tech = techId;
            _since = Time.unscaledTime;
            _scrolled = _seenOpen = false;
            try { GUIElements.me.tech_tree.OpenTech(techId); }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't open research: " + e.Message); _tech = null; }
        }

        /// <summary>Call from OnGUI with the real screen matrix.</summary>
        public static void Draw()
        {
            if (_tech == null) return;
            var tree = GUIElements.me?.tech_tree;
            if (tree == null) { _tech = null; return; }
            if (!tree.is_shown)
            {
                // give the screen a moment to open; once it has been open and closes, stop pointing
                if (_seenOpen || Time.unscaledTime - _since > 3f) _tech = null;
                return;
            }
            _seenOpen = true;

            TechDefinition def = null;
            try { def = GameBalance.me.GetDataOrNull<TechDefinition>(_tech); } catch { }
            if (def == null) { _tech = null; return; }
            try { if (def.GetState() == TechDefinition.TechState.Purchased) { _tech = null; return; } } catch { }
            if (tree.current_branch != def.branch_type) return; // the player switched tabs: nothing to point at here

            TechTreeGUIItem item = null;
            foreach (var it in tree.GetComponentsInChildren<TechTreeGUIItem>(false))
                if (it != null && it.gameObject.activeInHierarchy && it.tech != null && it.tech_id == _tech) { item = it; break; }
            if (item == null) return;

            if (!_scrolled && Time.unscaledTime - _since > 0.15f) { _scrolled = true; ScrollIntoView(item); }

            var r = RectOf(item);
            if (r.width < 4) return;
            float k = Screen.height / 1080f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            var gold = new Color(1f, 0.82f, 0.35f, 0.55f + 0.45f * pulse);
            float pad = (4 + 3 * pulse) * k, t = 3 * k;
            var f = new Rect(r.x - pad, r.y - pad, r.width + 2 * pad, r.height + 2 * pad);
            var shadow = new Color(0.1f, 0.06f, 0.02f, 0.6f);
            Frame(new Rect(f.x - 1, f.y - 1, f.width + 2, f.height + 2), t + 2, shadow);
            Frame(f, t, gold);

            // a small tag above it, like the game's own tooltips
            string label = "Research this";
            var st = Ledger.S(Mathf.RoundToInt(14 * k), Ledger.Parchment2, FontStyle.Bold, TextAnchor.MiddleCenter);
            var size = st.CalcSize(new GUIContent(label));
            var lr = new Rect(f.center.x - size.x / 2f - 10 * k, f.y - 30 * k - 6 * pulse * k, size.x + 20 * k, 24 * k);
            Ledger.Fill(lr, Ledger.Dark);
            Ledger.Fill(new Rect(lr.x, lr.yMax - 2 * k, lr.width, 2 * k), gold);
            GUI.Label(lr, label, st);
        }

        static void Frame(Rect r, float t, Color c)
        {
            Ledger.Fill(new Rect(r.x, r.y, r.width, t), c);
            Ledger.Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
            Ledger.Fill(new Rect(r.x, r.y, t, r.height), c);
            Ledger.Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        /// <summary>Screen rect (IMGUI, y down) of the tech card: its largest widget, so the unlock icons don't stretch it.</summary>
        static Rect RectOf(TechTreeGUIItem item)
        {
            var cam = MainGame.me?.gui_cam;
            if (cam == null) return Rect.zero;
            UIWidget best = null;
            foreach (var w in item.GetComponentsInChildren<UIWidget>(false))
            {
                if (w == null || !w.isVisible || w is UILabel) continue;
                if (best == null || w.width * w.height > best.width * best.height) best = w;
            }
            if (best == null) return Rect.zero;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var c in best.worldCorners)
            {
                var s = cam.WorldToScreenPoint(c);
                minX = Mathf.Min(minX, s.x); maxX = Mathf.Max(maxX, s.x);
                minY = Mathf.Min(minY, s.y); maxY = Mathf.Max(maxY, s.y);
            }
            return new Rect(minX, Screen.height - maxY, maxX - minX, maxY - minY);
        }

        /// <summary>If the tech sits outside the scrolling area, scroll so it's in the middle.</summary>
        static void ScrollIntoView(TechTreeGUIItem item)
        {
            try
            {
                var sv = item.GetComponentInParent<UIScrollView>();
                if (sv == null || sv.panel == null) return;
                var panel = sv.panel;
                Vector3 local = panel.transform.InverseTransformPoint(item.transform.position);
                Vector4 clip = panel.finalClipRegion; // centre x, y and size, in panel space
                float halfW = clip.z / 2f - 60f, halfH = clip.w / 2f - 40f;
                float dx = local.x - clip.x, dy = local.y - clip.y;
                if (Mathf.Abs(dx) <= halfW && Mathf.Abs(dy) <= halfH) return;
                sv.MoveRelative(new Vector3(sv.canMoveHorizontally ? -dx : 0f, sv.canMoveVertically ? -dy : 0f, 0f));
                sv.RestrictWithinBounds(true);
            }
            catch (Exception e) { Plugin.Log.LogDebug("research scroll: " + e.Message); }
        }
    }
}
