// CRIMESIGHT Revival - the server's announcement scrolls along the top of the screen.
//
// Sent from the server's admin page (server/admin.py). The launcher gets it with the match info it asks for every few
// seconds and writes csr_live/announce.json ({"id", "text", "until": unix time}); this shows it, on every screen and
// in matches, until it expires or the file goes (taken down, or the session is over). It never takes clicks. A text
// that fits on the screen stays still in the middle; a longer one scrolls.
// Times are written as Discord does, <t:unix time:t|d|f>: each player sees them in their own time zone, in their
// game language's usual way (t: time, d: date, f or none: date and time).
using System;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static class Announce
    {
        const float Height = 40f;          // in the 1920x1080 layout (UiParts.Layer)
        const float Speed = 110f;          // how fast it scrolls, in the same units per second

        class Data
        {
            public string id { get; set; }
            public string text { get; set; }
            public long until { get; set; }
        }

        static string Path_ => Path.Combine(LiveMods.LiveDir, "announce.json");

        static float _nextCheck;
        static DateTime _stamp;            // the file's time when read last (it changes when the announcement does)
        static Data _now;
        static GameObject _root;
        static RectTransform _strip, _text;
        static float _textWidth;
        static bool _scrolling;

        const float Margin = 40f;          // room left at each side when the text fits

        /// <summary>Every frame: reads the file once a second; the text stays still in the middle if it fits on the
        /// screen, else it scrolls.</summary>
        public static void Frame()
        {
            if (Time.unscaledTime >= _nextCheck)
            {
                _nextCheck = Time.unscaledTime + 1f;
                Check();
            }
            if (_root == null || _text == null) return;
            float width = _strip.rect.width;
            var p = _text.anchoredPosition;
            if (_textWidth + 2 * Margin <= width)
            {
                p.x = (width - _textWidth) / 2f;          // fits: still, in the middle
                _scrolling = false;
            }
            else
            {
                if (!_scrolling) p.x = width;             // starts scrolling: comes in from the right
                _scrolling = true;
                p.x -= Speed * Time.unscaledDeltaTime;
                if (p.x < -_textWidth) p.x = width;       // gone off the left: comes in again from the right
            }
            _text.anchoredPosition = p;
        }

        static void Check()
        {
            try
            {
                if (!File.Exists(Path_))
                {
                    Hide();
                    _now = null;
                    _stamp = default;
                    return;
                }
                var stamp = File.GetLastWriteTimeUtc(Path_);
                if (stamp != _stamp)
                {
                    _stamp = stamp;
                    var d = JsonSerializer.Deserialize<Data>(File.ReadAllText(Path_));
                    if (_now == null || d == null || d.id != _now.id || d.text != _now.text) Hide();
                    _now = d;
                }
                bool live = _now != null && !string.IsNullOrWhiteSpace(_now.text)
                            && DateTimeOffset.UtcNow.ToUnixTimeSeconds() < _now.until;
                if (!live) Hide();
                else if (_root == null) Show(LocalTimes(_now.text));
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("[Announce] " + e.Message);
                _stamp = default;          // read it again next time (the launcher may have been writing it)
            }
        }

        // ---------------------------------------------------------------- times in each player's own time zone
        static readonly Regex TimeTag = new(@"<t:(\d{1,12})(?::([tTdDfFR]))?>", RegexOptions.Compiled);
        static readonly string[] EnMonths =
            { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

        /// <summary>Discord's time tags as this PC's local time. Formatted by hand, the game language's usual way (the
        /// game's .NET may have no culture data).</summary>
        internal static string LocalTimes(string text) => TimeTag.Replace(text ?? "", m =>
        {
            DateTime at;
            try { at = DateTimeOffset.FromUnixTimeSeconds(long.Parse(m.Groups[1].Value)).ToLocalTime().DateTime; }
            catch { return m.Value; }
            string kind = m.Groups[2].Success ? m.Groups[2].Value : "f";
            if (kind == "t" || kind == "T") return Clock(at);
            if (kind == "d" || kind == "D") return Day(at);
            return Day(at) + " " + Clock(at);
        });

        static string Clock(DateTime at)
        {
            if (GameLang.Index() != 1) return at.ToString("HH:mm");
            int h = at.Hour % 12 == 0 ? 12 : at.Hour % 12;                // English: 9:00 PM
            return h + ":" + at.Minute.ToString("00") + (at.Hour < 12 ? " AM" : " PM");
        }

        static string Day(DateTime at)
        {
            int d = at.Day, mo = at.Month;
            switch (GameLang.Index())
            {
                case 0: case 9: case 10: return mo + "月" + d + "日";     // Japanese, Chinese
                case 8: return mo + "월 " + d + "일";                      // Korean
                case 1: return EnMonths[mo - 1] + " " + d;                 // English
                case 4: return d + "." + mo + ".";                         // German
                case 7: return d.ToString("00") + "." + mo.ToString("00"); // Russian
                default: return d + "/" + mo;                              // French, Italian, Spanish, Portuguese
            }
        }

        static void Show(string text)
        {
            try
            {
                _root = new GameObject("CSR_Announce");
                UnityEngine.Object.DontDestroyOnLoad(_root);
                UiParts.Layer(_root, 30500, false);              // under the plugin's notices, over the game's screens
                var group = _root.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;                    // never gets in the way of clicks
                group.interactable = false;

                var go = new GameObject("Strip");
                _strip = go.AddComponent<RectTransform>();
                _strip.SetParent(_root.transform, false);
                _strip.anchorMin = new Vector2(0f, 1f);
                _strip.anchorMax = new Vector2(1f, 1f);
                _strip.pivot = new Vector2(0.5f, 1f);
                _strip.anchoredPosition = Vector2.zero;
                _strip.sizeDelta = new Vector2(0f, Height);
                var bg = go.AddComponent<Image>();
                bg.color = new Color(0.04f, 0.05f, 0.09f, 0.82f);
                bg.raycastTarget = false;
                go.AddComponent<RectMask2D>();                   // the text shows only inside the strip

                var tgo = new GameObject("Text");
                _text = tgo.AddComponent<RectTransform>();
                _text.SetParent(_strip, false);
                _text.anchorMin = _text.anchorMax = new Vector2(0f, 0.5f);
                _text.pivot = new Vector2(0f, 0.5f);
                var t = tgo.AddComponent<TextMeshProUGUI>();
                var font = Skin.WindowFont();
                if (font != null) t.font = font;
                t.richText = false;                              // shown as typed
                t.enableWordWrapping = false;
                t.enableAutoSizing = false;
                t.fontSize = 24f;
                t.alignment = TextAlignmentOptions.MidlineLeft;
                t.color = new Color(0.97f, 0.87f, 0.58f, 1f);
                t.raycastTarget = false;
                t.text = text;
                _textWidth = t.GetPreferredValues(text).x + 4f;
                _text.sizeDelta = new Vector2(_textWidth, Height);
                Canvas.ForceUpdateCanvases();
                _text.anchoredPosition = new Vector2(_strip.rect.width, 0f);     // comes in from the right
                Plugin.L.LogInfo("[Announce] showing: " + text);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Announce] show: " + e.Message); Hide(); }
        }

        static void Hide()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
                Plugin.L.LogInfo("[Announce] hidden");
            }
            _root = null;
            _strip = _text = null;
            _scrolling = false;
        }
    }
}
