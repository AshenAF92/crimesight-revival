// CRIMESIGHT Revival - small pieces for building Revival's windows over the game: the game's font, boxes, labels,
// and fitting a long text in a cloned game window.
using System;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class UiParts
    {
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
