using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GKQuestHelper
{
    /// <summary>
    /// Puts the panel, arrow and labels underneath the game's own UI (speech bubbles, windows, hints, HUD).
    /// Unity draws OnGUI on top of every camera, so while recording, our texture draws are stored instead of drawn,
    /// then replayed by a camera that renders just before the game's UI camera: above the world, below its UI.
    /// Falls back to drawing on top when anything it needs is missing.
    /// </summary>
    public static class Defer
    {
        struct Cmd
        {
            public Texture Tex;
            public Vector2 P0, P1, P2, P3; // screen corners: top-left, top-right, bottom-right, bottom-left
            public Rect Uv;
            public Color C;
            public bool Axis;               // not rotated: can be clipped
            public Rect Clip;
        }

        static List<Cmd> _rec = new List<Cmd>(1024), _show = new List<Cmd>(1024);
        static bool _recording;
        static Material _mat;
        static bool _matTried;
        static Func<Rect> _visibleRect;
        static bool _clipTried;
        static Camera _cam;
        static Camera _forGui;

        /// <summary>True while our draws go to the layer under the game UI.</summary>
        public static bool Recording => _recording;

        static Material Mat
        {
            get
            {
                if (_mat != null || _matTried) return _mat;
                _matTried = true;
                var sh = Shader.Find("UI/Default") ?? Shader.Find("Sprites/Default");
                if (sh == null) { Plugin.Log.LogInfo("No UI shader: overlay draws on top of the game UI."); return null; }
                _mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                return _mat;
            }
        }

        /// <summary>Starts recording if the layer can be used this frame. Call in OnGUI on Repaint only.</summary>
        public static bool Begin()
        {
            _rec.Clear();
            _recording = Event.current.type == EventType.Repaint && EnsureCamera() && Mat != null;
            return _recording;
        }

        public static void End()
        {
            if (!_recording) return;
            _recording = false;
            var t = _show; _show = _rec; _rec = t;
        }

        /// <summary>Nothing of ours to show (journal open, not in game, overlay off).</summary>
        public static void Clear() { _show.Clear(); _rec.Clear(); _recording = false; }

        /// <summary>Called by every texture draw of the overlay. Returns true when recorded (caller skips drawing).</summary>
        public static bool Draw(Rect r, Texture tex, Rect uv)
        {
            if (!_recording || tex == null) return false;
            if (Event.current.type != EventType.Repaint) return true;
            var lin = GUI.matrix;
            lin.m03 = 0; lin.m13 = 0;
            var origin = GUIUtility.GUIToScreenPoint(Vector2.zero);
            var m = Matrix4x4.Translate(new Vector3(origin.x, origin.y, 0)) * lin;
            var c = new Cmd
            {
                Tex = tex,
                Uv = uv,
                C = GUI.color,
                P0 = m.MultiplyPoint3x4(new Vector3(r.xMin, r.yMin, 0)),
                P1 = m.MultiplyPoint3x4(new Vector3(r.xMax, r.yMin, 0)),
                P2 = m.MultiplyPoint3x4(new Vector3(r.xMax, r.yMax, 0)),
                P3 = m.MultiplyPoint3x4(new Vector3(r.xMin, r.yMax, 0)),
                Axis = Mathf.Abs(lin.m01) < 1e-4f && Mathf.Abs(lin.m10) < 1e-4f,
                Clip = new Rect(-99999, -99999, 199999, 199999),
            };
            // inside a group or scroll view: keep its clipping
            var vis = VisibleRect();
            if (vis.HasValue)
            {
                var a = m.MultiplyPoint3x4(new Vector3(vis.Value.xMin, vis.Value.yMin, 0));
                var b = m.MultiplyPoint3x4(new Vector3(vis.Value.xMax, vis.Value.yMax, 0));
                c.Clip = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            }
            _rec.Add(c);
            return true;
        }

        static Rect? VisibleRect()
        {
            if (!_clipTried)
            {
                _clipTried = true;
                try
                {
                    var t = typeof(GUI).Assembly.GetType("UnityEngine.GUIClip");
                    var getter = t?.GetProperty("visibleRect", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetGetMethod(true);
                    if (getter != null) _visibleRect = (Func<Rect>)Delegate.CreateDelegate(typeof(Func<Rect>), getter);
                }
                catch { }
            }
            if (_visibleRect == null) return null;
            try { return _visibleRect(); } catch { return null; }
        }

        /// <summary>Is the mouse over one of the game's own UI elements (so our panel underneath shouldn't take the click)?</summary>
        public static bool MouseOverGameUi
        {
            get
            {
                try { return UICamera.isOverUI; } catch { return false; }
            }
        }

        // ---------------- the camera that replays the layer ----------------

        static bool EnsureCamera()
        {
            Camera gui = null;
            try { gui = MainGame.me?.gui_cam; } catch { }
            if (gui == null || !gui.isActiveAndEnabled) return false;
            if (_cam == null)
            {
                var go = new GameObject("GKQuestHelper_UnderGameUi");
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.hideFlags = HideFlags.HideAndDontSave;
                _cam = go.AddComponent<Camera>();
                _cam.clearFlags = CameraClearFlags.Nothing;
                _cam.cullingMask = 0;
                _cam.orthographic = true;
                _cam.allowHDR = false;
                _cam.allowMSAA = false;
                _cam.useOcclusionCulling = false;
                go.AddComponent<LayerCam>();
                _forGui = null;
            }
            if (_forGui != gui || _cam.depth != gui.depth - 0.01f || _cam.targetTexture != gui.targetTexture || _cam.rect != gui.rect)
            {
                _forGui = gui;
                _cam.depth = gui.depth - 0.01f;
                _cam.targetTexture = gui.targetTexture;
                _cam.rect = gui.rect;
                _cam.targetDisplay = gui.targetDisplay;
            }
            return true;
        }

        class LayerCam : MonoBehaviour
        {
            void OnPostRender()
            {
                try { Replay(); } catch (Exception e) { Plugin.Log.LogDebug("layer: " + e.Message); }
            }
        }

        static void Replay()
        {
            if (_show.Count == 0 || _mat == null) return;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, Screen.width, Screen.height, 0);
            Texture cur = null;
            bool open = false;
            foreach (var c in _show)
            {
                Vector2 p0 = c.P0, p1 = c.P1, p2 = c.P2, p3 = c.P3;
                float u0 = c.Uv.xMin, u1 = c.Uv.xMax, vTop = c.Uv.yMax, vBot = c.Uv.yMin;
                if (c.Axis)
                {
                    float x0 = Mathf.Min(p0.x, p2.x), x1 = Mathf.Max(p0.x, p2.x), y0 = Mathf.Min(p0.y, p2.y), y1 = Mathf.Max(p0.y, p2.y);
                    float w = x1 - x0, h = y1 - y0;
                    if (w <= 0 || h <= 0) continue;
                    float cx0 = Mathf.Max(x0, c.Clip.xMin), cx1 = Mathf.Min(x1, c.Clip.xMax);
                    float cy0 = Mathf.Max(y0, c.Clip.yMin), cy1 = Mathf.Min(y1, c.Clip.yMax);
                    if (cx1 <= cx0 || cy1 <= cy0) continue;
                    float du = u1 - u0, dv = vTop - vBot;
                    float nu0 = u0 + du * (cx0 - x0) / w, nu1 = u0 + du * (cx1 - x0) / w;
                    float nvTop = vTop - dv * (cy0 - y0) / h, nvBot = vTop - dv * (cy1 - y0) / h;
                    p0 = new Vector2(cx0, cy0); p1 = new Vector2(cx1, cy0); p2 = new Vector2(cx1, cy1); p3 = new Vector2(cx0, cy1);
                    u0 = nu0; u1 = nu1; vTop = nvTop; vBot = nvBot;
                }
                if (c.Tex != cur)
                {
                    if (open) GL.End();
                    _mat.mainTexture = c.Tex;
                    _mat.SetPass(0);
                    GL.Begin(GL.QUADS);
                    open = true;
                    cur = c.Tex;
                }
                GL.Color(c.C);
                GL.TexCoord2(u0, vTop); GL.Vertex3(p0.x, p0.y, 0);
                GL.TexCoord2(u1, vTop); GL.Vertex3(p1.x, p1.y, 0);
                GL.TexCoord2(u1, vBot); GL.Vertex3(p2.x, p2.y, 0);
                GL.TexCoord2(u0, vBot); GL.Vertex3(p3.x, p3.y, 0);
            }
            if (open) GL.End();
            GL.PopMatrix();
        }
    }
}
