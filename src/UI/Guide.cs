using System;
using System.Collections.Generic;
using Pathfinding;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>
    /// Board D: a faint dotted trail on the ground from you to the tracked target,
    /// a marker over it, a soft glow ring around it, and an edge arrow when it is off-screen.
    /// Drawn in the game window itself (screen space, following the world camera).
    /// </summary>
    public class Guide
    {
        WorldGameObject _target;
        string _targetFor;
        float _nextResolve, _nextPath;
        List<Vector3> _path;
        Vector3 _pathFrom, _pathTo;
        bool _pathPending;

        public string Status = "";

        public void Reset() { _target = null; _targetFor = null; _path = null; Status = ""; }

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
            if (_targetFor != e.Id || Time.unscaledTime > _nextResolve || _target == null)
            {
                if (_targetFor != e.Id) _path = null;
                _targetFor = e.Id;
                _target = GameData.ResolveTarget(e);
                _nextResolve = Time.unscaledTime + 2f;
                Status = e.NoWalk ? "No walk needed" : _target == null ? "Can't find it nearby" : "";
            }
            if (_target == null) return;

            Vector3 from = MainGame.me.player.transform.position, to = _target.transform.position;
            bool moved = (from - _pathFrom).sqrMagnitude > 0.25f || (to - _pathTo).sqrMagnitude > 0.25f;
            if (!_pathPending && Time.unscaledTime > _nextPath && (moved || _path == null))
            {
                _nextPath = Time.unscaledTime + 0.75f;
                RequestPath(from, to);
            }
        }

        void RequestPath(Vector3 from, Vector3 to)
        {
            try
            {
                if (AstarPath.active == null) { _path = null; return; }
                _pathPending = true;
                var p = ABPath.Construct(from, to, OnPath);
                AstarPath.StartPath(p);
                _pathFrom = from; _pathTo = to;
            }
            catch (Exception ex)
            {
                _pathPending = false;
                _path = null;
                Plugin.Log.LogDebug("path request failed: " + ex.Message);
            }
        }

        void OnPath(Path p)
        {
            _pathPending = false;
            try
            {
                if (p == null || p.error || p.vectorPath == null || p.vectorPath.Count < 2) { _path = null; return; }
                _path = new List<Vector3>(p.vectorPath);
            }
            catch { _path = null; }
        }

        Vector2 ToGui(Camera cam, Vector3 world)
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

            Vector3 playerW = MainGame.me.player.transform.position;
            Vector3 targetW = _target.transform.position;
            Vector2 me = ToGui(cam, playerW);
            Vector2 tg = ToGui(cam, targetW);
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            bool onScreen = screen.Contains(tg);
            float alpha = Mathf.Clamp01(p.CfgTrailOpacity.Value);

            // --- breadcrumbs ---
            var pts = new List<Vector2>();
            if (_path != null) { pts.Add(me); foreach (var w in _path) pts.Add(ToGui(cam, w)); pts.Add(tg); }
            else { pts.Add(me); pts.Add(tg); }

            float spacing = 26f * ui, dot = 9f * ui, carry = spacing * 0.8f;
            var crumb = new Color(Ledger.Parchment2.r, Ledger.Parchment2.g, Ledger.Parchment2.b, alpha);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                float len = Vector2.Distance(a, b);
                float t = carry;
                while (t < len)
                {
                    var q = Vector2.Lerp(a, b, t / len);
                    if (Vector2.Distance(q, me) > 28 * ui && Vector2.Distance(q, tg) > 34 * ui && screen.Contains(q))
                        Ledger.Tint(new Rect(q.x - dot / 2, q.y - dot / 2, dot, dot), Ledger.Circle, crumb);
                    t += spacing;
                }
                carry = t - len;
            }

            string label = Text.Short(e.Title, 38);
            if (onScreen)
            {
                // glow ring around the thing to use / talk to
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f);
                float rad = 46f * ui * pulse;
                var center = tg + new Vector2(0, -14 * ui);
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
            else
            {
                // arrow on the screen edge pointing at the target
                Vector2 dir = (tg - me).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
                float m = 36f * ui;
                var inner = new Rect(m, m, Screen.width - 2 * m, Screen.height - 2 * m);
                Vector2 edge = EdgePoint(me, dir, inner);
                var old = GUI.matrix;
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                GUIUtility.RotateAroundPivot(ang + 45f, edge);
                float s = 18f * ui;
                Ledger.Fill(new Rect(edge.x - s / 2 - 2, edge.y - s / 2 - 2, s + 4, s + 4), Ledger.Edge);
                Ledger.Fill(new Rect(edge.x - s / 2, edge.y - s / 2, s, s), Ledger.Rust);
                GUI.matrix = old;
                var anchor = dir.x > 0.3f ? TextAnchor.MiddleRight : dir.x < -0.3f ? TextAnchor.MiddleLeft : dir.y > 0 ? TextAnchor.LowerCenter : TextAnchor.UpperCenter;
                Vector2 off = -dir * 26f * ui;
                Tag(edge + off, label + "  (" + Compass(dir) + ")", ui, anchor);
            }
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
