using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>
    /// The panel sits under the game's UI, and the point icons floating over graves and decorations count as UI, so they
    /// showed through it. Hides just those icons while they are behind the panel. Hints and speech bubbles are left alone.
    /// </summary>
    [HarmonyPatch(typeof(WidgetsBubbleGUI), nameof(WidgetsBubbleGUI.LateUpdate))]
    static class PlaceScores
    {
        static Rect _panel; // screen pixels, y down
        static int _panelFrame = -10;
        static bool _failed;

        static readonly AccessTools.FieldRef<WidgetsBubbleGUI, List<BubbleWidgetBase>> Parts =
            AccessTools.FieldRefAccess<WidgetsBubbleGUI, List<BubbleWidgetBase>>("bubble_widgets");
        /// <summary>Icons we hid, with the opacity to put back.</summary>
        static readonly Dictionary<UIWidget, float> Hidden = new Dictionary<UIWidget, float>();

        /// <summary>Call each time the panel is drawn under the game UI.</summary>
        public static void PanelAt(Rect screen) { _panel = screen; _panelFrame = Time.frameCount; }

        static void Postfix(WidgetsBubbleGUI __instance)
        {
            if (_failed) return;
            bool panelUp = Time.frameCount - _panelFrame <= 2;
            if (!panelUp && Hidden.Count == 0) return;
            if (!(__instance is InteractionBubbleGUI)) return;
            try
            {
                var data = __instance.data?.data_list;
                var parts = Parts(__instance);
                if (data == null || parts == null) return;
                int n = 0; // parts are made in the same order as the data, skipping empty ones
                foreach (var d in data)
                {
                    if (d.IsEmpty()) continue;
                    if (n >= parts.Count) break;
                    var part = parts[n++];
                    if (d.widget_id != BubbleWidgetData.WidgetID.Quality || part == null) continue;
                    var w = part.GetComponent<UIWidget>();
                    if (w != null) Set(w, panelUp && Overlaps(w));
                }
            }
            catch (Exception e) { _failed = true; Plugin.Log.LogWarning("Point icons: " + e); }
        }

        static bool Overlaps(UIWidget w)
        {
            var cam = MainGame.me.gui_cam;
            var c = w.worldCorners; // bottom-left, top-left, top-right, bottom-right
            Vector2 a = cam.WorldToScreenPoint(c[0]), b = cam.WorldToScreenPoint(c[2]);
            return _panel.Overlaps(Rect.MinMaxRect(a.x, Screen.height - b.y, b.x, Screen.height - a.y));
        }

        /// <summary>Only touches the icon when something changes, so the game doesn't rebuild its UI every frame.</summary>
        static void Set(UIWidget w, bool hide)
        {
            if (hide)
            {
                if (w.alpha <= 0f) return;
                if (Hidden.Count > 100) Prune();
                Hidden[w] = w.alpha;
                w.alpha = 0f;
            }
            else if (Hidden.Count > 0 && Hidden.TryGetValue(w, out float was))
            {
                Hidden.Remove(w);
                w.alpha = was;
            }
        }

        static void Prune()
        {
            var gone = new List<UIWidget>();
            foreach (var k in Hidden.Keys) if (k == null) gone.Add(k);
            foreach (var k in gone) Hidden.Remove(k);
        }
    }
}
