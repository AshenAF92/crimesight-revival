// CRIMESIGHT Revival - the game's pop-up window animation for the windows Revival copies from the game (GameWindow).
//
// Every pop-up of the game comes in the same way (its "setin" clip, recorded frame by frame from Leave Room, Search by
// ID and Game Settings): it fades in while its frame unfolds from shorter to its full height, centred; what sits near
// the top or the bottom moves with that edge and the middle squeezes. It goes away the other way ("setout"): it fades
// out while the frame folds in a little. The dark dotted background behind it fades in and out with it.
// Here the same movement is played on our copies, whatever their size: each frame, every part of the window is put
// where that fold puts it (the same rule Resize lays windows out with), and at the end every part is put back exactly
// as it was built. The curves below are the game's, as recorded (time in seconds, how folded 1..0, alpha).
// Small: Leave Room, Search by ID (folds 45% in, 23% out). Large: Game Settings (39% both ways).

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static class PopupAnim
    {
        internal enum Kind { Small, Large, Options }

        // time, folded (1 = all the fold, 0 = none), alpha
        static readonly float[] In = { 0.0000f, 1.0000f, 0.0000f, 0.0050f, 0.9113f, 0.0020f, 0.0090f, 0.8168f, 0.0080f, 0.0130f, 0.7281f, 0.0170f, 0.0180f, 0.6374f, 0.0310f, 0.0220f, 0.5995f, 0.0460f, 0.0260f, 0.5615f, 0.0650f, 0.0300f, 0.5235f, 0.0850f, 0.0340f, 0.4874f, 0.1090f, 0.0390f, 0.4587f, 0.1340f, 0.0430f, 0.4299f, 0.1620f, 0.0470f, 0.4012f, 0.1910f, 0.0510f, 0.3736f, 0.2220f, 0.0550f, 0.3502f, 0.2550f, 0.0590f, 0.3268f, 0.2890f, 0.0630f, 0.3034f, 0.3230f, 0.0680f, 0.2808f, 0.3590f, 0.0720f, 0.2611f, 0.3960f, 0.0760f, 0.2414f, 0.4330f, 0.0800f, 0.2217f, 0.4700f, 0.0840f, 0.2027f, 0.5070f, 0.0880f, 0.1861f, 0.5450f, 0.0930f, 0.1695f, 0.5820f, 0.0970f, 0.1530f, 0.6190f, 0.1010f, 0.1370f, 0.6550f, 0.1050f, 0.1233f, 0.6910f, 0.1090f, 0.1096f, 0.7250f, 0.1140f, 0.0958f, 0.7580f, 0.1180f, 0.0827f, 0.7900f, 0.1220f, 0.0719f, 0.8210f, 0.1260f, 0.0612f, 0.8490f, 0.1300f, 0.0504f, 0.8760f, 0.1340f, 0.0403f, 0.9010f, 0.1380f, 0.0328f, 0.9230f, 0.1430f, 0.0253f, 0.9430f, 0.1470f, 0.0179f, 0.9600f, 0.1510f, 0.0113f, 0.9750f, 0.1550f, 0.0083f, 0.9860f, 0.1590f, 0.0054f, 0.9940f, 0.1630f, 0.0024f, 0.9990f, 0.1680f, 0.0000f, 1.0000f };
        static readonly float[] Out = { 0.0000f, 0.0000f, 1.0000f, 0.0060f, 0.0742f, 0.9960f, 0.0100f, 0.1736f, 0.9800f, 0.0140f, 0.2477f, 0.9610f, 0.0190f, 0.3170f, 0.9330f, 0.0230f, 0.3634f, 0.9020f, 0.0270f, 0.4099f, 0.8660f, 0.0310f, 0.4562f, 0.8260f, 0.0350f, 0.4995f, 0.7830f, 0.0390f, 0.5386f, 0.7360f, 0.0440f, 0.5779f, 0.6870f, 0.0480f, 0.6170f, 0.6360f, 0.0520f, 0.6536f, 0.5840f, 0.0560f, 0.6871f, 0.5300f, 0.0600f, 0.7206f, 0.4770f, 0.0640f, 0.7540f, 0.4240f, 0.0690f, 0.7849f, 0.3710f, 0.0730f, 0.8126f, 0.3200f, 0.0770f, 0.8402f, 0.2710f, 0.0810f, 0.8678f, 0.2240f, 0.0850f, 0.8922f, 0.1800f, 0.0890f, 0.9126f, 0.1390f, 0.0940f, 0.9329f, 0.1030f, 0.0980f, 0.9533f, 0.0710f, 0.1020f, 0.9686f, 0.0450f, 0.1060f, 0.9774f, 0.0240f, 0.1100f, 0.9862f, 0.0090f, 0.1140f, 0.9950f, 0.0010f, 0.1190f, 1.0000f, 0.0000f };
        // the dark background: time, share of its darkness
        static readonly float[] BgIn = { 0.0000f, 0.0000f, 0.0050f, 0.0060f, 0.0090f, 0.0200f, 0.0130f, 0.0440f, 0.0180f, 0.0820f, 0.0220f, 0.1200f, 0.0260f, 0.1660f, 0.0300f, 0.2160f, 0.0340f, 0.2700f, 0.0390f, 0.3280f, 0.0430f, 0.3880f, 0.0470f, 0.4500f, 0.0510f, 0.5120f, 0.0550f, 0.5740f, 0.0590f, 0.6360f, 0.0630f, 0.6960f, 0.0680f, 0.7520f, 0.0720f, 0.8040f, 0.0760f, 0.8520f, 0.0800f, 0.8960f, 0.0840f, 0.9320f, 0.0880f, 0.9620f, 0.0930f, 0.9840f, 0.0970f, 0.9960f, 0.1010f, 1.0000f };
        static readonly float[] BgOut = { 0.0000f, 1.0000f, 0.0060f, 0.9920f, 0.0100f, 0.9620f, 0.0140f, 0.9260f, 0.0190f, 0.8740f, 0.0230f, 0.8180f, 0.0270f, 0.7560f, 0.0310f, 0.6880f, 0.0350f, 0.6160f, 0.0390f, 0.5420f, 0.0440f, 0.4680f, 0.0480f, 0.3940f, 0.0520f, 0.3220f, 0.0560f, 0.2520f, 0.0600f, 0.1900f, 0.0640f, 0.1320f, 0.0690f, 0.0840f, 0.0730f, 0.0460f, 0.0770f, 0.0180f, 0.0810f, 0.0020f, 0.0850f, 0.0000f };

        static float Fold(Kind k, bool closing) =>
            k == Kind.Large ? 0.3947f : k == Kind.Options ? (closing ? 0.3847f : 0.4263f) : closing ? 0.2299f : 0.4547f;

        sealed class Part { public RectTransform rt; public Vector2 pos, size; public float yMin, yMax; }

        sealed class Play
        {
            public GameObject root;
            public RectTransform win;      // what folds: the window's own root
            public bool closing;
            public Kind kind;
            public float t;
            public Action done;
            public CanvasGroup group;
            public Rect frame;
            public float paper;        // the height the fold is a share of: the paper (the frame without its blurred edge)
            public readonly List<Part> parts = new();
            public readonly List<(Image img, float a)> dims = new();
            public readonly List<Behaviour> layouts = new();
        }

        static readonly List<Play> _plays = new();

        /// <summary>The window (root: its canvas; gw: its copy of the game's) has just been built: it comes in.</summary>
        internal static void Open(GameObject root, GameWindow gw, Kind kind)
        {
            if (root == null || gw?.Root == null) return;
            try { Start(root, gw.Root, gw.Bounds(), kind, false, null); }
            catch (Exception e) { Plugin.L.LogWarning("[Windows] opening: " + e.Message); }
        }

        /// <summary>The window goes away; at the end root is destroyed (or done runs instead). Without a copy of the
        /// game's window (gw null) that happens at once.</summary>
        internal static void Close(GameObject root, GameWindow gw, Kind kind, Action done = null)
        {
            done ??= () => { if (root != null) UnityEngine.Object.Destroy(root); };
            if (root == null || gw?.Root == null) { done(); return; }
            try
            {
                // what is under it gets the clicks back at once
                foreach (var c in root.GetComponentsInChildren<GraphicRaycaster>(true)) c.enabled = false;
                Start(root, gw.Root, gw.Bounds(), kind, true, done);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Windows] closing: " + e.Message); Finish(root); done(); }
        }

        /// <summary>A copy of one of the game's windows that isn't a GameWindow (root: what is shown and hidden; win:
        /// the window inside it that folds, framed by its paper): it comes in.</summary>
        internal static void Open(GameObject root, RectTransform win, Kind kind)
        {
            if (root == null || win == null) return;
            try
            {
                Canvas.ForceUpdateCanvases();
                Rect frame = win.rect;
                foreach (var rt in win.GetComponentsInChildren<RectTransform>(true))
                    if (rt != null && rt.name == "PaperBg") { frame = GameWindow.RectIn(win, rt); break; }
                Start(root, win, frame, kind, false, null);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Windows] opening: " + e.Message); }
        }

        /// <summary>Ends at once whatever plays on root, its parts back as built.</summary>
        internal static void Stop(GameObject root) => Finish(root);

        static void Start(GameObject root, RectTransform win, Rect frame, Kind kind, bool closing, Action done)
        {
            Finish(root);           // one still coming in ends first (its parts back as built)
            var p = new Play { root = root, win = win, kind = kind, closing = closing, done = done };
            p.group = win.GetComponent<CanvasGroup>();
            if (p.group == null) p.group = win.gameObject.AddComponent<CanvasGroup>();
            // layouts would put the parts back each frame: off while it plays
            foreach (var c in win.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<Behaviour>(), true))
            {
                var bh = c.TryCast<Behaviour>();
                if (bh == null || !bh.enabled) continue;
                string tn = bh.GetIl2CppType().Name;
                if (tn.EndsWith("LayoutGroup") || tn == "ContentSizeFitter" || tn == "AspectRatioFitter") { bh.enabled = false; p.layouts.Add(bh); }
            }
            Canvas.ForceUpdateCanvases();
            p.frame = frame;
            p.paper = p.frame.height;
            foreach (var rt in win.GetComponentsInChildren<RectTransform>(true))
                if (rt != null && rt.name == "PaperBg") { p.paper = GameWindow.RectIn(win, rt).height; break; }
            foreach (var rt in win.GetComponentsInChildren<RectTransform>(true))     // parents before their children
            {
                if (rt == null || rt.Pointer == win.Pointer) continue;
                var r = GameWindow.RectIn(win, rt);
                p.parts.Add(new Part { rt = rt, pos = rt.anchoredPosition, size = rt.sizeDelta, yMin = r.yMin, yMax = r.yMax });
            }
            for (int i = 0; i < root.transform.childCount; i++)
            {
                var c = root.transform.GetChild(i);
                if (c.name != "Dim") continue;
                foreach (var g in c.GetComponentsInChildren<Image>(true))
                    if (g != null) p.dims.Add((g, g.color.a));
            }
            _plays.Add(p);
            Step(p);
        }

        /// <summary>Every frame.</summary>
        public static void Frame()
        {
            for (int i = _plays.Count - 1; i >= 0; i--)
            {
                var p = _plays[i];
                p.t += Math.Min(Time.unscaledDeltaTime, 1f / 30f);     // a frame that stalls (a first load) doesn't skip it
                bool end = p.root == null || p.t >= Last(p.closing ? Out : In, 3);
                if (!end)
                {
                    try { Step(p); }
                    catch (Exception e) { Plugin.L.LogWarning("[Windows] animation: " + e.Message); end = true; }
                }
                if (!end) continue;
                _plays.RemoveAt(i);
                End(p);
            }
        }

        /// <summary>A window being animated: it ends now, its parts as built (a way out: it goes).</summary>
        static void Finish(GameObject root)
        {
            for (int i = _plays.Count - 1; i >= 0; i--)
            {
                if (_plays[i].root != root) continue;
                var p = _plays[i];
                _plays.RemoveAt(i);
                End(p);
            }
        }

        static void End(Play p)
        {
            try
            {
                foreach (var q in p.parts) if (q.rt != null) { q.rt.sizeDelta = q.size; q.rt.anchoredPosition = q.pos; }
                foreach (var bh in p.layouts) if (bh != null) bh.enabled = true;
                if (!p.closing)
                {
                    if (p.group != null) p.group.alpha = 1f;
                    foreach (var (img, a) in p.dims) if (img != null) { var c = img.color; c.a = a; img.color = c; }
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Windows] animation end: " + e.Message); }
            if (p.closing)
                try { p.done?.Invoke(); } catch (Exception e) { Plugin.L.LogWarning("[Windows] close: " + e.Message); }
        }

        static float Last(float[] tab, int stride) => tab[tab.Length - stride];

        /// <summary>The value in column col of a table of rows (stride values each, time first) at time t.</summary>
        static float At(float[] tab, int stride, int col, float t)
        {
            int n = tab.Length / stride;
            if (t <= tab[0]) return tab[col];
            for (int i = 1; i < n; i++)
            {
                float t1 = tab[i * stride];
                if (t > t1) continue;
                float t0 = tab[(i - 1) * stride], v0 = tab[(i - 1) * stride + col], v1 = tab[i * stride + col];
                return t1 > t0 ? v0 + (v1 - v0) * (t - t0) / (t1 - t0) : v1;
            }
            return tab[(n - 1) * stride + col];
        }

        static void Step(Play p)
        {
            var tab = p.closing ? Out : In;
            float folded = At(tab, 3, 1, p.t), alpha = At(tab, 3, 2, p.t);
            float bg = p.closing ? At(BgOut, 2, 1, p.t) : At(BgIn, 2, 1, p.t);
            if (p.group != null) p.group.alpha = alpha;
            foreach (var (img, a) in p.dims) if (img != null) { var c = img.color; c.a = a * bg; img.color = c; }

            // the frame d shorter: edges in by d/2, the middle squeezed (as GameWindow.Resize, the other way)
            float d = -p.paper * Fold(p.kind, p.closing) * folded;
            float lo = p.frame.yMin, hi = p.frame.yMax, m = p.frame.height * 0.25f;
            float Map(float v)
            {
                if (v <= lo + m) return v - d / 2f;
                if (v >= hi - m) return v + d / 2f;
                float k = (v - (lo + m)) / (hi - lo - 2f * m);
                return (lo + m - d / 2f) + k * (hi - lo - 2f * m + d);
            }
            var root = p.win;
            foreach (var q in p.parts)
            {
                var rt = q.rt;
                if (rt == null) continue;
                // from where it was built: then only what this frame's fold asks (its parent has moved already)
                rt.sizeDelta = q.size; rt.anchoredPosition = q.pos;
                float y0 = Map(q.yMin), y1 = Map(q.yMax);
                var r = GameWindow.RectIn(root, rt);
                float dh = (y1 - y0) - r.height;
                if (Math.Abs(dh) > 0.01f)
                {
                    float s = Scale(root, rt);
                    rt.sizeDelta = new Vector2(rt.sizeDelta.x, rt.sizeDelta.y + dh * s);
                    r = GameWindow.RectIn(root, rt);
                }
                float dy = (y0 + y1) / 2f - r.center.y;
                if (Math.Abs(dy) > 0.01f && rt.parent != null)
                {
                    var w = root.TransformVector(new Vector3(0f, dy, 0f));
                    var local = rt.parent.InverseTransformVector(w);
                    rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, rt.anchoredPosition.y + local.y);
                }
            }
        }

        /// <summary>How many of rt's own units one unit of root's space is (vertically).</summary>
        static float Scale(RectTransform root, RectTransform rt)
        {
            float a = Math.Abs(root.lossyScale.y), b = Math.Abs(rt.lossyScale.y);
            return b > 1e-6f ? a / b : 1f;
        }
    }
}
