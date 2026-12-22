using System;
using System.Collections.Generic;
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
        }

        static List<Cmd> _rec = new List<Cmd>(1024), _show = new List<Cmd>(1024);
        static bool _recording;
        static Material _mat;
        static bool _matTried;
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
            // everything recorded is drawn outside groups and scroll views, so the matrix alone gives the screen position.
            // (Unity's own GUIToScreenPoint ignores the scale inside a group: text drifted off its boxes at anything but 1080p.)
            var m = GUI.matrix;
            var c = new Cmd
            {
                Tex = tex,
                Uv = uv,
                C = GUI.color,
                P0 = m.MultiplyPoint3x4(new Vector3(r.xMin, r.yMin, 0)),
                P1 = m.MultiplyPoint3x4(new Vector3(r.xMax, r.yMin, 0)),
                P2 = m.MultiplyPoint3x4(new Vector3(r.xMax, r.yMax, 0)),
                P3 = m.MultiplyPoint3x4(new Vector3(r.xMin, r.yMax, 0)),
            };
            _rec.Add(c);
            return true;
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
