using System;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>
    /// Board D: an arrow beside your character pointing at the tracked target, plus a soft glow ring and a marker
    /// over the target when it's on screen. No pathfinding: the old breadcrumb trail asked the game's path finder
    /// for a route every second, which caused hitches while walking.
    /// Drawn in the game window itself (screen space, following the world camera).
    /// </summary>
    public class Guide
    {
        WorldGameObject _target;
        string _targetFor;
        float _nextResolve;

        public string Status = "";

        public void Reset() { _target = null; _targetFor = null; Status = ""; }

        Camera Cam
        {
            get
            {
                try { if (MainGame.me.world_cam != null) return MainGame.me.world_cam; } catch { }
                return Camera.main;
            }
        }

        public void Update(Entry e)
        {
            if (e == null || !GameData.InGame) { Reset(); return; }
            if (_targetFor != e.Id || Time.unscaledTime > _nextResolve || _target == null || _target.is_removed)
            {
                _targetFor = e.Id;
                _target = GameData.ResolveTarget(e);
                _nextResolve = Time.unscaledTime + (_target == null ? 3f : 2f);
                Status = e.NoWalk ? "No walk needed" : _target == null ? "Can't find it nearby" : "";
            }
        }

        static Vector2 ToGui(Camera cam, Vector3 world)
        {
            var sp = cam.WorldToScreenPoint(world);
            return new Vector2(sp.x, Screen.height - sp.y);
        }

        /// <summary>Draws with an identity GUI.matrix (real screen pixels).</summary>
        public void Draw(Entry e, Plugin p, float ui)
        {
            if (e == null || _target == null || !p.TrailOn) return;
            var cam = Cam;
            if (cam == null) return;

            Vector2 me = ToGui(cam, MainGame.me.player.transform.position);
            Vector2 tg = ToGui(cam, _target.transform.position);
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            bool onScreen = screen.Contains(tg);
            float alpha = Mathf.Clamp01(Mathf.Max(0.6f, p.CfgTrailOpacity.Value));
            string label = Text.Short(string.IsNullOrEmpty(e.Where) ? e.Title : e.Where, 38);

            var center = tg + new Vector2(0, -14 * ui);
            if (onScreen)
            {
                // glow ring around the thing to use / talk to
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f);
                float rad = 46f * ui * pulse;
                Ledger.Tint(new Rect(center.x - rad * 1.3f, center.y - rad * 0.75f, rad * 2.6f, rad * 1.5f), Ledger.Ring, new Color(Ledger.Gold.r, Ledger.Gold.g, Ledger.Gold.b, 0.9f));

                // marker pin + label above
                var c = Ledger.KindColor(e.Kind, e.Tag);
                float pin = 26f * ui;
                var pinR = new Rect(center.x - pin / 2, center.y - rad * 0.75f - pin - 34 * ui, pin, pin);
                Ledger.Tint(new Rect(pinR.x - 2, pinR.y - 2, pinR.width + 4, pinR.height + 4), Ledger.Circle, Ledger.Edge);
                Ledger.Tint(pinR, Ledger.Circle, c);
                Ledger.Label(pinR, e.Kind == EntryKind.Heard ? "!" : e.Kind == EntryKind.NpcTask ? "?" : "*", Mathf.RoundToInt(14 * ui), Ledger.Parchment2, FontStyle.Bold, TextAnchor.MiddleCenter);
                Tag(new Vector2(center.x, pinR.yMax + 4 * ui), label, ui, TextAnchor.UpperCenter);
            }

            // the arrow beside you; gone once you're standing next to the target
            var chest = me + new Vector2(0, -30 * ui);
            Vector2 delta = center - chest;
            if (onScreen && delta.magnitude < 150 * ui) return;
            Vector2 dir = delta.sqrMagnitude < 0.01f ? Vector2.right : delta.normalized;
            float orbit = 62f * ui;
            Vector2 at = chest + dir * orbit;
            DrawArrow(at, dir, ui, alpha);
            if (!onScreen)
            {
                var anchor = dir.x > 0.3f ? TextAnchor.MiddleLeft : dir.x < -0.3f ? TextAnchor.MiddleRight : dir.y > 0 ? TextAnchor.UpperCenter : TextAnchor.LowerCenter;
                Tag(at + dir * 22f * ui, label + "  (" + Compass(dir) + ")", ui, anchor);
            }
        }

        /// <summary>A chunky chevron pointing along <paramref name="dir"/>, centred on <paramref name="at"/>.</summary>
        static void DrawArrow(Vector2 at, Vector2 dir, float ui, float alpha)
        {
            var old = GUI.matrix;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float len = 16f * ui, thick = 6f * ui, o = 2f * ui;
            var gold = new Color(Ledger.Gold.r, Ledger.Gold.g, Ledger.Gold.b, alpha);
            var edge = new Color(Ledger.Edge.r, Ledger.Edge.g, Ledger.Edge.b, alpha);
            // two arms of the chevron meeting at the tip (at + dir * len/2)
            var tip = at + dir * (len * 0.5f);
            foreach (float arm in new[] { 135f, -135f })
            {
                GUI.matrix = old;
                GUIUtility.RotateAroundPivot(ang + arm, tip);
                Ledger.Fill(new Rect(tip.x - o, tip.y - thick / 2 - o, len + 2 * o, thick + 2 * o), edge);
            }
            foreach (float arm in new[] { 135f, -135f })
            {
                GUI.matrix = old;
                GUIUtility.RotateAroundPivot(ang + arm, tip);
                Ledger.Fill(new Rect(tip.x, tip.y - thick / 2, len, thick), gold);
            }
            GUI.matrix = old;
        }

        static string Compass(Vector2 d)
        {
            // screen y grows downward
            string ns = d.y < -0.38f ? "north" : d.y > 0.38f ? "south" : "";
            string ew = d.x > 0.38f ? "east" : d.x < -0.38f ? "west" : "";
            return (ns + (ns.Length > 0 && ew.Length > 0 ? "-" : "") + ew).Length > 0 ? ns + (ns.Length > 0 && ew.Length > 0 ? "-" : "") + ew : "ahead";
        }

        static Vector2 EdgePoint(Vector2 from, Vector2 dir, Rect r)
        {
            from = new Vector2(Mathf.Clamp(from.x, r.xMin, r.xMax), Mathf.Clamp(from.y, r.yMin, r.yMax));
            float tx = dir.x > 0 ? (r.xMax - from.x) / dir.x : dir.x < 0 ? (r.xMin - from.x) / dir.x : float.MaxValue;
            float ty = dir.y > 0 ? (r.yMax - from.y) / dir.y : dir.y < 0 ? (r.yMin - from.y) / dir.y : float.MaxValue;
            return from + dir * Mathf.Min(tx, ty);
        }

        /// <summary>Small parchment label anchored at a point.</summary>
        static void Tag(Vector2 at, string text, float ui, TextAnchor anchor)
        {
            int fs = Mathf.RoundToInt(12 * ui);
            float w = Ledger.TextW(text, fs, FontStyle.Bold) + 18 * ui, h = Ledger.Height(text, 9999, fs, FontStyle.Bold) + 12 * ui;
            float x = at.x - w / 2, y = at.y;
            switch (anchor)
            {
                case TextAnchor.MiddleRight: x = at.x - w; y = at.y - h / 2; break;
                case TextAnchor.MiddleLeft: x = at.x; y = at.y - h / 2; break;
                case TextAnchor.LowerCenter: y = at.y - h; break;
            }
            x = Mathf.Clamp(x, 4, Screen.width - w - 4);
            y = Mathf.Clamp(y, 4, Screen.height - h - 4);
            var r = new Rect(x, y, w, h);
            if (!GameArt.Sliced(r, "button_border", 3, 3, 3, 3)) { Ledger.Fill(r, Ledger.Edge); Ledger.Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Ledger.Slate); }
            Ledger.Label(r, text, fs, Ledger.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
        }
    }
}
