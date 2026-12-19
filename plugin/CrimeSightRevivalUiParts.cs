// CRIMESIGHT Revival - small pieces for building Revival's windows over the game: the game's font, boxes, labels,
// and fitting a long text in a cloned game window.
using System;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static class UiParts
    {
        /// <summary>Makes go a full-screen layer over the game, scaled like the game's screens (1920x1080). order: its
        /// place among the layers (32000 for windows); clicks: it takes the clicks, so the game behind gets none.</summary>
        internal static void Layer(GameObject go, int order, bool clicks)
        {
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            if (clicks) go.AddComponent<GraphicRaycaster>();
        }

        /// <summary>
        /// The veil over the whole screen behind a window: a copy of the game's own (OutGamePopupBg: half black with a
        /// green glow from the bottom), as behind its Search by ID or Edit Game Settings. (The game's warnings in a room,
        /// like Leave Room and Kick, add a second one of their own; Revival's windows don't warn.) Where the game's
        /// isn't loaded (in a match) it is a plain black one, as dark. It takes the clicks meant for the game behind.
        /// PopupAnim fades it in and out.
        /// </summary>
        internal static void Dim(Transform parent)
        {
            var dim = Box("Dim", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var game = GameBackdrop();
            if (game == null)
            {
                var black = Box("Black", dim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
                black.color = new Color(0f, 0f, 0f, 0.5f);
                return;
            }
            var copy = UnityEngine.Object.Instantiate(game, dim, false);
            copy.SetActive(true);
            foreach (var c in copy.GetComponentsInChildren(Il2CppType.Of<Behaviour>(), true))
            {
                var bh = c.TryCast<Behaviour>();
                string tn = bh != null ? bh.GetIl2CppType().Name : "";
                if (tn == "SimpleAnimation" || tn == "Animator") bh.enabled = false;     // as it shows once opened
            }
            // its opening animation sets the colours: these are the ones it shows open (Dot stays off, as there)
            foreach (var c in copy.GetComponentsInChildren(Il2CppType.Of<Image>(), true))
            {
                var img = c.TryCast<Image>();
                if (img.name == "Base") img.color = new Color(0f, 0f, 0f, 0.5f);
                else if (img.name == "DotBlurAdd") img.color = new Color(0.162f, 0.425f, 0.359f, 0.5f);
                else { img.gameObject.SetActive(false); continue; }
                img.gameObject.SetActive(true);
                img.canvasRenderer.SetAlpha(1f);
                img.raycastTarget = true;
            }
        }

        /// <summary>The game's popup backdrop (OutGamePopupBg/Canvas_BgSolid_Dot/PosNull/set_bg), or null.</summary>
        static GameObject GameBackdrop()
        {
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<RectTransform>()))
            {
                var t = o.TryCast<RectTransform>();
                if (t == null || t.name != "set_bg" || !t.gameObject.scene.IsValid()) continue;
                var canvas = t.parent?.parent;
                if (canvas != null && canvas.name == "Canvas_BgSolid_Dot" && canvas.parent?.name == "OutGamePopupBg") return t.gameObject;
            }
            return null;
        }

        internal static TMP_FontAsset GameFont()
        {
            try
            {
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_Text>()))
                {
                    var t = o.TryCast<TMP_Text>();
                    if (t != null && t.font != null && t.gameObject.activeInHierarchy) return t.font;
                }
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>()))
                {
                    var f = o.TryCast<TMP_FontAsset>();
                    if (f != null) return f;
                }
            }
            catch { }
            return null;
        }

        internal static RectTransform Box(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        internal static TextMeshProUGUI Label(Transform parent, string text, TMP_FontAsset font, float size, Vector2 pos, Vector2 box)
        {
            var rt = Box("Text", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text ?? "";
            t.fontSize = size;
            t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = size;
            t.enableWordWrapping = true;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(0.93f, 0.94f, 1f, 1f);
            t.raycastTarget = false;
            return t;
        }

        /// <summary>
        /// The game's window is made for one short line: it is widened and made as tall as the text needs (up to
        /// 90% of the screen; past that the text shrinks), and the text fills its framed box.
        /// </summary>
        internal static void FitText(GameWindow gw, string text)
        {
            const float pad = 24f;
            var box = gw.BodyBox;
            var body = gw.Body;
            float fs = body.fontSize;
            Rect scr = gw.ScreenRect(), win = gw.Bounds(), boxNow = GameWindow.RectIn(gw.Root, box);
            float k = box.rect.width > 0f ? boxNow.width / box.rect.width : 1f;            // box units -> window units
            float chrome = win.height - boxNow.height;
            float wantW = Math.Max(boxNow.width, scr.width * 0.42f);
            body.enableWordWrapping = true;
            body.enableAutoSizing = false;
            body.fontSize = fs;
            float textH = body.GetPreferredValues(text ?? "", wantW / k - 2f * pad, 0f).y;
            float wantH = Math.Min((textH + 2f * pad) * k, scr.height * 0.9f - chrome);
            gw.Resize(new Vector2(wantW, Math.Max(wantH, boxNow.height)));
            var d = body.rectTransform;
            d.anchorMin = d.anchorMax = d.pivot = new Vector2(0.5f, 0.5f);
            d.anchoredPosition = Vector2.zero;
            d.sizeDelta = new Vector2(box.rect.width - 2f * pad, box.rect.height - 2f * pad);
            body.alignment = TextAlignmentOptions.Center;
            body.enableAutoSizing = true;
            body.fontSizeMax = fs;
            body.fontSizeMin = Math.Min(14f, fs);
        }
    }
}
