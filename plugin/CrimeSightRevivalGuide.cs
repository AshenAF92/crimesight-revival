// CRIMESIGHT Revival - "Revival Guide": how what Revival adds works, inside the game.
//
// The "Play" menu has a third small button, "Tips", which the game leaves switched off next to "Tutorial".
// Here it is switched on with the name "Revival Guide" and opens the game's tips screen (the same one as
// Tutorial and Training: list on the left, title, pages with arrows). While it is opened from
// that button, the list only has the guide's entries (registered as game tips). Each page is a picture in the
// game's image box (GuideText.Picture, plugin/guide) with a short text below, with the icons of the gamepad in use.
// The guide's texts are in GuideText.cs (one version per game language, all 11).
using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static class Guide
    {
        const int TipsPhase = 12;                 // OutGameManager.RootPhase.Tips
        const string TitleId = "ctg_outgame_tutorialTips_title";
        const string HeaderId = "ctg_outgame_tutorialTips_subtitle_tips";
        const string HelpId = "csr_guide_help";                 // help text when hovering the button
        static readonly string[] ButtonLabel = { "Revivalガイド", "Revival Guide", "Guide Revival", "Guida Revival",
            "Revival-Leitfaden", "Guía Revival", "Guia Revival", "Гид Revival", "Revival 가이드", "Revival 指南", "Revival 指南" };

        public static bool Active;
        static Il2CppSystem.Collections.Generic.List<TipsData> _list;
        static readonly Dictionary<IntPtr, int> _topicOf = new();        // TipsData -> topic
        static readonly Dictionary<string, string> _saved = new();         // game texts changed while the guide is shown
        static TextMeshProUGUI _page;                                      // the page's text, under its picture
        static RawImage _pic;                                              // the page's picture (in the game's image box)
        static readonly Dictionary<string, Texture2D> _picTex = new();     // name -> texture (null if it couldn't be loaded)
        static string _laidOut;                                            // page size + text everything was placed with
        static string _picName;                                            // the page's picture (GuideText.Picture)
        const float PicTextGap = 30;                                       // between that picture and its text
        const float BodySize = 24f;                                        // font size of every page
        const float ExtraBelow = 194;                                      // the text goes on below the game's image box (there is room down to "Back")
        static OutGameTips _tips;                                          // the screen where it is shown
        static int _topic = -1;
        static int _pageNo;                                                // topic page (long topics have several)
        static string _shown;                                              // the page's text, with its icons
        static int _lang = 1;

        static string SeenFile => Path.Combine(LiveMods.LiveDir, "guide_seen.txt");

        public static void Init(Harmony h)
        {
            try
            {
                Patch(h, typeof(OutGameSelectGameMenu), "Start", post: nameof(AfterMenuStart));
                Patch(h, typeof(OutGameSelectGameMenu), "SetText", post: nameof(AfterMenuText));
                Patch(h, typeof(OutGameSelectGameMenu), "ClickTipsButton", pre: nameof(BeforeOpenGuide));
                Patch(h, typeof(OutGameSelectGameMenu), "ClickTutorialButton", pre: nameof(NotGuide));
                Patch(h, typeof(OutGameSelectGameMenu), "ClickAIMatchButton", pre: nameof(NotGuide));
                Patch(h, typeof(OutGameManager), "SetRootPhase", post: nameof(AfterRootPhase));
                Patch(h, typeof(TipsDataManager), "GetRegistTipsData", post: nameof(AfterGetTips));
                Patch(h, typeof(OutGameTips), "SetTipsDisplay", post: nameof(AfterTipsDisplay));
                foreach (var m in new[] { "PrevTipsPageButton", "PrevTipsPage" }) Patch(h, typeof(OutGameTips), m, pre: nameof(BeforePrevPage));
                foreach (var m in new[] { "NextTipsPageButton", "NextTipsPage" }) Patch(h, typeof(OutGameTips), m, pre: nameof(BeforeNextPage));
                Patch(h, typeof(OutGameTips), "CallTipsTalk", pre: nameof(BeforeTipsTalk));
                Patch(h, typeof(OutGameTips), "RefreshTutorialList", pre: nameof(OnlyGuide));   // with the guide, only the guide
                Patch(h, typeof(OutGameTips), "RefreshSoloRoomList", pre: nameof(OnlyGuide));
                Patch(h, typeof(OutGameTips), "GetTipsDoneFromSaveData", pre: nameof(BeforeTipsDone));
                Patch(h, typeof(OutGameTips), "SetTutorialDisplay", pre: nameof(BeforeTutorialDisplay));    // without "Start the tutorial"
                Patch(h, typeof(OutGameTips), "RefreshTipsList", post: nameof(AfterRefreshTips));
                Patch(h, typeof(OutGameTips), "Open", pre: nameof(BeforeTipsOpen), fin: nameof(TipsOpenError));   // the guide's lists or the game's
                Patch(h, typeof(OutGameTips), "PlayAnim", pre: nameof(BeforeTipsAnim));       // the way in as in the tutorial
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] " + e.Message); }
            // which button was pressed last (mouse, gamepad and keyboard all go through these)
            try
            {
                Patch(h, typeof(Button), nameof(Button.OnPointerClick), pre: nameof(BeforeButtonPress));
                Patch(h, typeof(Button), nameof(Button.OnSubmit), pre: nameof(BeforeButtonPress));
                _pressSeen = AccessTools.Method(typeof(Button), nameof(Button.OnPointerClick)) != null;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] buttons: " + e.Message); }
        }

        static void Patch(Harmony h, Type t, string method, string pre = null, string post = null, string fin = null)
        {
            var m = AccessTools.Method(t, method);
            if (m == null) { Plugin.L.LogWarning("[Guide] cannot find " + t.Name + "." + method); return; }
            HarmonyMethod Hm(string n) => n == null ? null : new HarmonyMethod(typeof(Guide).GetMethod(n,
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
            h.Patch(m, prefix: Hm(pre), postfix: Hm(post), finalizer: Hm(fin));
        }

        // ------------------------------------------------------------ the "Play" menu button
        // The game has a "Tips" button in the same spot as "Tutorial" (one or the other), and turning it on
        // makes the tutorial's disappear. That is why the guide is a copy of the tutorial's diamond, one diamond
        // further along the same diagonal (Training -> Tutorial -> Guide), which opens the tips screen.
        static OutGameSelectGameMenu _menu;
        static GameObject _src, _btn;
        static TextMeshProUGUI _label;
        static GameObject _badge;
        static Transform _srcButton, _aiButton;
        static SimpleAnimation _badgeAnim, _srcBadgeAnim;     // the pulse of the "!"
        static bool _fromTips;
        // pieces of the original and of the copy, in the same order: every frame the copy imitates the original
        // (so it has the same entry, exit and notice animations, without animating anything on its own)
        static Transform[] _ts, _td;
        static Transform _setposSrc, _setposCopy;           // where the game's highlight frame shows
        static Graphic[] _gs, _gd;
        static CanvasGroup[] _cs, _cd;
        static UnityEngine.Events.UnityAction _onClick;
        static bool _frameFailed;

        static float _createAt;

        // The copy is made as soon as the original diamond is seen and, every frame, imitates what it does (animations).
        static void AfterMenuStart(OutGameSelectGameMenu __instance)
        {
            try
            {
                _menu = __instance;
                _createAt = 0;
                if (_btn != null) { try { UnityEngine.Object.Destroy(_btn); } catch { } _btn = null; }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] button: " + e); }
        }

        static float _waitSince = -1;

        static void CreateButton()
        {
            var m = _menu;
            // The "Tutorial" diamond is copied (set_TutorialButton). Careful: in the game, the "tips group"
            // is the "Solo training" one; it is only used if the tutorial's never shows.
            bool tips = false;
            if (m.TutorialButtonGroupObject == null || !m.TutorialButtonGroupObject.activeInHierarchy)
            {
                if (_waitSince < 0) _waitSince = Time.unscaledTime;
                if (Time.unscaledTime - _waitSince < 3f) return;     // not seen yet: wait a bit
                tips = m.TipsButtonGroupObject != null && m.TipsButtonGroupObject.activeInHierarchy;
                if (!tips) return;
            }
            _waitSince = -1;
            var button = tips ? m.TipsButton : m.TutorialButton;
            var group = tips ? m.TipsButtonGroupObject : m.TutorialButtonGroupObject;
            var tmp = tips ? m.TipsTMP : m.TutorialTMP;
            var badge = tips ? m.TipsBadge : m.TutorialBadge;
            if (button == null) { _menu = null; return; }
            _src = group != null ? group : button.gameObject;
            _createAt = float.MaxValue;
            var src = _src.transform;
            var copy = UnityEngine.Object.Instantiate(_src, src.parent, false);
            copy.name = "CSR_GuideButton";
            copy.transform.SetSiblingIndex(src.GetSiblingIndex() + 1);
            _btn = copy;

            var b = Find(copy.transform, src, button.transform)?.GetComponent<Button>() ?? copy.GetComponentInChildren<Button>(true);
            if (b != null)
            {
                try
                {
                    var sp = tips ? m.setposTipsButton : m.setposTutorialButton;
                    _setposSrc = sp != null ? sp.transform : null;
                    _setposCopy = null;
                    if (sp != null)
                    {
                        var spc = UnityEngine.Object.Instantiate(sp, sp.transform.parent, false);
                        spc.name = "CSR_GuideSetpos";
                        _setposCopy = spc.transform;
                    }
                    SetGameText(HelpId, GuideText.Help(GameLang.Index()), keep: true);
                    if (_setposCopy != null) m.SetButtonEnterEvent(b, _setposCopy.gameObject, HelpId);
                }
                catch (Exception e) { Plugin.L.LogWarning("[Guide] highlight: " + e.Message); }
                b.onClick = new Button.ButtonClickedEvent();
                _onClick ??= DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction>(new Action(OpenFromMenu));
                b.onClick.AddListener(_onClick);
                b.interactable = true;
                try { UIScriptingHelper.SetMouseOverSoundEvent(b); } catch { }     // the copy loses the game's hover sound
            }
            _copyButton = b != null ? b.transform : null;
            _copyBtn = b;
            var lt = tmp != null ? Find(copy.transform, src, tmp.transform) : null;
            _label = lt != null ? lt.GetComponent<TextMeshProUGUI>() : copy.GetComponentInChildren<TextMeshProUGUI>(true);
            var bt = badge != null ? Find(copy.transform, src, badge.transform) : null;
            _badge = bt != null ? bt.gameObject : null;
            if (_badge != null) _badge.SetActive(!File.Exists(SeenFile));

            _srcButton = button.transform;
            _aiButton = m.AIMatchButton != null ? m.AIMatchButton.transform : null;
            _badgeAnim = _badge != null ? _badge.GetComponentInChildren<SimpleAnimation>(true) : null;
            _srcBadgeAnim = badge != null ? badge.GetComponentInChildren<SimpleAnimation>(true) : null;
            _fromTips = tips;
            // What is inside the button animates on its own (hover, press) with its own animations; for the
            // menu's entry and exit it imitates the original, as long as nobody is over either of the two.
            var ts = new List<Transform>(); var td = new List<Transform>();
            var all = ToArr(_src.GetComponentsInChildren<Transform>(true)); var allc = ToArr(copy.GetComponentsInChildren<Transform>(true));
            if (all.Length == allc.Length)
                for (int i = 0; i < all.Length; i++)
                    if (all[i] != _srcButton && all[i].IsChildOf(_srcButton)) { ts.Add(all[i]); td.Add(allc[i]); }
            _ts = ts.ToArray(); _td = td.ToArray();
            var gs = new List<Graphic>(); var gd = new List<Graphic>();
            var ag = ToArr(_src.GetComponentsInChildren<Graphic>(true)); var agc = ToArr(copy.GetComponentsInChildren<Graphic>(true));
            if (ag.Length == agc.Length)
                for (int i = 0; i < ag.Length; i++)
                    if (ag[i].transform.IsChildOf(_srcButton)) { gs.Add(ag[i]); gd.Add(agc[i]); }
            _gs = gs.ToArray(); _gd = gd.ToArray();
            _cs = ToArr(_src.GetComponentsInChildren<CanvasGroup>(true)); _cd = ToArr(copy.GetComponentsInChildren<CanvasGroup>(true));
            if (_cs.Length != _cd.Length) _cs = _cd = new CanvasGroup[0];
            Place();
            Plugin.L.LogInfo($"[Guide] button at {copy.transform.position} (copy of {(tips ? "tips" : "tutorial")} at {src.position}), " +
                             $"click {(b != null)}, text {(_label != null ? _label.name : "-")}, badge {(_badge != null)}");
        }

        static Transform _copyButton;
        static Button _copyBtn;
        static float _hotUntil;

        /// <summary>The mouse (or the gamepad) is over the given diamond.</summary>
        static bool Hot(Transform t)
        {
            if (t == null) return false;
            try
            {
                var es = UnityEngine.EventSystems.EventSystem.current;
                if (es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject.transform.IsChildOf(t)) return true;
                var rt = t.TryCast<RectTransform>();
                if (rt == null) return false;
                var canvas = rt.GetComponentInParent<Canvas>();
                Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
                Vector2 mp = Input.mousePosition;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, mp, cam, out var lp)) return false;
                var r = rt.rect;
                // diamond: |x|/(w/2) + |y|/(h/2) <= 1
                return Math.Abs(lp.x - r.center.x) / (r.width / 2f) + Math.Abs(lp.y - r.center.y) / (r.height / 2f) <= 1f;
            }
            catch { return false; }
        }

        static T[] ToArr<T>(IEnumerable<T> a) => new List<T>(a).ToArray();

        /// <summary>The same object inside the copy (by its path from the original).</summary>
        static Transform Find(Transform copy, Transform root, Transform child)
        {
            if (child == root) return copy;
            if (!child.IsChildOf(root)) return null;
            var path = new List<string>();
            for (var t = child; t != null && t != root; t = t.parent) path.Insert(0, t.name);
            return copy.Find(string.Join("/", path));
        }

        // The game also uses ClickTipsButton (its own tips button, shown as "Tutorial", opens the same screen): the
        // guide only turns on if the last button pressed is ours. Before, it went by time and by whether ours was
        // still selected, and a quick "Tutorial" right after the guide opened the guide again.
        static IntPtr _lastPressed;
        static bool _pressSeen;                 // the button press hook works (otherwise, the old way: by time)
        static float _ourClickAt = -100f;
        const float OurClickWindow = 1f;

        static void BeforeButtonPress(Button __instance)
        {
            try { _lastPressed = __instance != null ? __instance.Pointer : IntPtr.Zero; } catch { }
        }

        static bool OurPress()
        {
            if (_pressSeen && _lastPressed != IntPtr.Zero)
                return _copyBtn != null && _lastPressed == _copyBtn.Pointer;
            return Time.unscaledTime - _ourClickAt <= OurClickWindow || Hot(_copyButton);
        }

        static void OpenFromMenu()
        {
            _ourClickAt = Time.unscaledTime;
            try { if (_menu != null) _menu.ClickTipsButton(); }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] open: " + e.Message); }
        }

        /// <summary>Every frame (Update and LateUpdate): the diamond follows the tutorial's; and the guide, if it is open.</summary>
        public static void Frame()
        {
            try { GuideFrame(); } catch (Exception e) { if (!_frameFailed) { _frameFailed = true; Plugin.L.LogWarning("[Guide] frame: " + e); } }
            Place();
        }

        static void Place()
        {
            if ((object)_menu == null) return;
            try
            {
                if (_menu == null) { _menu = null; return; }
                if (_btn == null)
                {
                    if (Time.unscaledTime >= _createAt) CreateButton();
                    return;
                }
                if (_src == null) { _menu = null; return; }
                // if the game swaps "Tutorial" for "Tips" (or the other way round), the visible one is copied again
                var other = _fromTips ? _menu.TutorialButtonGroupObject : _menu.TipsButtonGroupObject;
                if (!_src.activeSelf && other != null && other.activeSelf)
                {
                    UnityEngine.Object.Destroy(_btn); _btn = null; _createAt = 0;
                    return;
                }
                bool show = _src.activeSelf;
                if (_btn.activeSelf != show) _btn.SetActive(show);
                if (!show) return;

                // inside the button: it imitates the original (menu entry and exit) except when either of the two
                // has the mouse over it; then each one plays its own animation
                if (Hot(_copyButton) || Hot(_srcButton)) _hotUntil = Time.unscaledTime + 0.6f;
                if (Time.unscaledTime >= _hotUntil)
                {
                    for (int i = 0; i < _ts.Length; i++)
                    {
                        var a = _ts[i]; var d = _td[i];
                        if (a == null || d == null) continue;
                        if (d.localPosition != a.localPosition) d.localPosition = a.localPosition;
                        if (d.localScale != a.localScale) d.localScale = a.localScale;
                        if (d.localRotation != a.localRotation) d.localRotation = a.localRotation;
                        if (d.gameObject.activeSelf != a.gameObject.activeSelf) d.gameObject.SetActive(a.gameObject.activeSelf);
                    }
                    for (int i = 0; i < _gs.Length; i++)
                        if (_gs[i] != null && _gd[i] != null && _gd[i].color != _gs[i].color) _gd[i].color = _gs[i].color;
                }
                for (int i = 0; i < _cs.Length; i++)
                {
                    if (_cs[i] == null || _cd[i] == null) continue;
                    if (_badge != null && _cd[i].transform.IsChildOf(_badge.transform)) continue;      // it has its own pulse
                    bool inner = _cs[i].transform != _src.transform && _cs[i].transform.IsChildOf(_srcButton);
                    if (inner && Time.unscaledTime < _hotUntil) continue;
                    if (_cd[i].alpha != _cs[i].alpha) _cd[i].alpha = _cs[i].alpha;
                }
                var root = _btn.transform; var sr = _src.transform;
                var scale = sr.localScale * Smaller;                              // 20 % smaller (with a gap, like the rest)
                if (root.localScale != scale) root.localScale = scale;
                if (root.localRotation != sr.localRotation) root.localRotation = sr.localRotation;

                // place
                Vector3 want;
                if (_aiButton != null && _srcButton != null)
                {
                    var ai = _aiButton.position; var tut = _srcButton.position;
                    // under "Solo training" and to the left of "Tutorial"
                    var target = new Vector3(ai.x, tut.y + 0.6f * (tut.y - ai.y), tut.z);
                    want = sr.position + (target - tut);
                }
                else want = sr.position + new Vector3(0, -((RectTransform)sr).rect.height * sr.lossyScale.y * 1.1f, 0);
                if ((root.position - want).sqrMagnitude > 1e-4f) root.position = want;
                PlaceHelp();
                PulseBadge();
                if (_label != null) { var txt = ButtonLabel[GameLang.Index()]; if (_label.text != txt) _label.text = txt; }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] button (position): " + e.Message); _menu = null; }
        }

        // The menu starts the pulse of its own "!" (UpdateBadgeAnim); the copy's is started here, in time with the original's.
        static void PulseBadge()
        {
            try
            {
                if (_badgeAnim == null || !_badgeAnim.isActiveAndEnabled || _badgeAnim.IsPlaying("loop")) return;
                _badgeAnim.Play("loop");
                if (_srcBadgeAnim != null && _srcBadgeAnim.isActiveAndEnabled && _srcBadgeAnim.IsPlaying("loop"))
                    _badgeAnim.GetState("loop").time = _srcBadgeAnim.GetState("loop").time;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] pulse: " + e.Message); _badgeAnim = null; }
        }

        // Where the help text shows. The game copies the marker's localPosition onto the help box (which has another
        // parent): the marker is moved by what the box should move, in the box's own space. The box hangs from the
        // button's right corner (as with the game's buttons): as far as the button moved, less what that corner came
        // in by the copy being smaller.
        static void PlaceHelp()
        {
            var help = _menu.HelpButtonObject;
            if (_setposCopy == null || _setposSrc == null || help == null || help.transform.parent == null
                || _copyButton == null || _srcButton == null) return;
            var srt = _srcButton.GetComponent<RectTransform>();
            float corner = srt.rect.width * DiamondShare * _srcButton.lossyScale.x;      // centre to right corner
            var move = _copyButton.position - _srcButton.position - new Vector3(corner * (1f - Smaller), 0f, 0f);
            var lp = _setposSrc.localPosition + help.transform.parent.InverseTransformVector(move);
            if (_setposCopy.localPosition != lp) _setposCopy.localPosition = lp;
        }

        const float Smaller = 0.8f;
        const float DiamondShare = 0.29f;     // the drawn diamond's half width, as a share of the button's width

        static void AfterMenuText(OutGameSelectGameMenu __instance)
        {
            try { if (_label != null) _label.text = ButtonLabel[GameLang.Index()]; } catch { }
        }

        static void BeforeOpenGuide()
        {
            bool ours = OurPress();
            if (!ours)                                                   // the game's tips screen, not the guide
            {
                Plugin.L.LogInfo("[Guide] the game's tips (not the guide)");
                Close();
                return;
            }
            Active = true;
            _lang = GameLang.Index();
            SetGameText(TitleId, GuideText.Title(_lang));
            SetGameText(HeaderId, GuideText.Title(_lang));
            try { File.WriteAllText(SeenFile, DateTime.UtcNow.ToString("o")); } catch { }
            try { if (_badge != null) _badge.SetActive(false); } catch { }
            Pad.EnsureIcons();
            Plugin.L.LogInfo("[Guide] open");
        }

        static void NotGuide() => Close();

        static bool OnlyGuide() => !Active;

        // ------------------------------------------------------------ lists of the tips screen
        // The game builds the lists on the left (tutorials, training rooms, tips) only once, the
        // first time the screen opens, and then reuses them. The guide and the game's tips button use
        // the same screen: if the other one opens, the entries are deleted and built again (with the guide, the
        // patches above make only its topics show).
        const int BuiltNone = 0, BuiltGame = 1, BuiltGuide = 2;
        static int _builtFor = BuiltNone;
        static bool _rebuilding;

        static void AfterRefreshTips(bool isNew)
        {
            if (isNew && !_rebuilding) _builtFor = Active ? BuiltGuide : BuiltGame;
        }

        // When it opens, the screen selects the first tutorial of the list; with the guide there are no tutorials and
        // the game fails (ArgumentOutOfRange) right there, at the end of Open: what gets skipped (opening that
        // tutorial) the guide doesn't want, so with the guide that error is silenced. Without the guide, the error
        // goes through as usual.
        static Exception TipsOpenError(OutGameTips __instance, Exception __exception)
        {
            if (Active) { _tips = __instance; _topic = -1; _pageNo = 0; _openedAt = Time.unscaledTime; }   // see SelectFirst
            if (__exception == null || !Active) return __exception;
            if (!__exception.ToString().Contains("ArgumentOutOfRange")) return __exception;
            return null;
        }

        // Like the tutorial list, the guide opens with its first topic already selected (otherwise only the
        // empty background shows). It is done as a click on the first entry would; while the screen's entry
        // animation plays the game may ignore it, so it is tried every frame until the page shows (for a while).
        static float _openedAt = -100f;
        const float SelectFirstFor = 3f;

        // The guide opens its first topic itself (the tutorial has it chosen before the screen comes in). Opening a topic
        // plays the screen's "change", which would cut its way in ("setin": the list slides in from the left and the
        // page fades in) short. While the way in plays, that "change" isn't played.
        const float WayIn = 0.5f;

        static bool BeforeTipsAnim(string __0) =>
            !(Active && __0 == "change" && Time.unscaledTime - _openedAt < WayIn);

        static void SelectFirst()
        {
            if (_topic >= 0 || Time.unscaledTime - _openedAt > SelectFirstFor) return;
            var list = _tips.instanceTipsListButton;
            if (list == null) return;
            foreach (var b in list)
            {
                if (b == null || b.dataName == null || !b.dataName.StartsWith("CSR_Guide_")) continue;
                var name = b.dataName;
                _tips.OpenTipsButton(ref name);
                return;
            }
        }

        static void BeforeTipsOpen(OutGameTips __instance)
        {
            try
            {
                int want = Active ? BuiltGuide : BuiltGame;
                if (_builtFor == BuiltNone || _builtFor == want || _rebuilding) return;
                RebuildLists(__instance, want);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] lists: " + e); }
        }

        // The section headers (Tutorial, Tips...) are created by the game the first time it builds each section
        // and are never deleted. With the guide, the ones that aren't its own are hidden (empty ones would still
        // show); without the guide, they are shown again and "Tutorial" goes before "Tips", as in the game without
        // mods.
        static readonly List<GameObject> _hiddenHeaders = new();

        static void FixHeaders(OutGameTips t, int want)
        {
            try
            {
                if (want == BuiltGuide)
                {
                    foreach (var h in new[] { t.headerTutorial, t.headerSoloRoom, t.headerImitation, t.headerPJW })
                        if (h != null && h.activeSelf) { h.SetActive(false); _hiddenHeaders.Add(h); }
                }
                else
                {
                    foreach (var h in _hiddenHeaders) if (h != null) h.SetActive(true);
                    _hiddenHeaders.Clear();
                    var tut = t.headerTutorial; var tips = t.headerTips;
                    var items = t.headerTutorialTransform;          // only if its entries go inside (otherwise they would separate)
                    if (tut != null && tips != null && tut.transform.parent == tips.transform.parent
                        && (items == null || items.IsChildOf(tut.transform))
                        && tut.transform.GetSiblingIndex() > tips.transform.GetSiblingIndex())
                        tut.transform.SetSiblingIndex(tips.transform.GetSiblingIndex());
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] headers: " + e.Message); }
        }

        static void RebuildLists(OutGameTips t, int want)
        {
            _rebuilding = true;
            try
            {
                int old = 0;
                var list = t.instanceTipsListButton;
                if (list != null)
                {
                    foreach (var b in list)
                        if (b != null && b.parentObj != null) { UnityEngine.Object.Destroy(b.parentObj); old++; }   // it isn't a component: its button is parentObj
                    list.Clear();
                }
                // in the order of the game without mods (checked): "Tutorial" on top and "Tips" below
                t.RefreshTutorialList(true);       // with the guide they do nothing (OnlyGuide)
                t.RefreshSoloRoomList(true);
                t.RefreshTipsList(true);
                // the section names are set when the screen is built; the guide changes the "Tips" one
                // while it is open (and gives it back on closing), so they are set again
                try { t.SetTipsHeaderText(); t.SetTutorialHeaderText(); t.SetSoloRoomHeaderText(); }
                catch (Exception e) { Plugin.L.LogWarning("[Guide] section names: " + e.Message); }
                // the selection belonged to the earlier list (without this, back in the tutorial the game fails
                // building its list)
                try { t.selectTipsIndex = 0; t.selectTipsIndexPre = 0; }
                catch (Exception e) { Plugin.L.LogWarning("[Guide] selection: " + e.Message); }
                FixHeaders(t, want);
                _builtFor = want;
                Plugin.L.LogInfo($"[Guide] lists rebuilt for {(want == BuiltGuide ? "the guide" : "the game")}: " +
                    $"{old} entries removed, {(list != null ? list.Count : -1)} new");
            }
            finally { _rebuilding = false; }
        }

        static void AfterRootPhase(object[] __args)
        {
            try
            {
                if (!Active || __args == null || __args.Length == 0) return;
                if (Convert.ToInt32(__args[0]) != TipsPhase) Close();
            }
            catch { }
        }

        static void Close()
        {
            if (!Active) return;
            Active = false;
            var tm = TextManager.Instance;
            if (tm != null && tm.LangText != null)
                foreach (var kv in _saved) tm.LangText[kv.Key] = kv.Value;
            _saved.Clear();
            if (_page != null) _page.gameObject.SetActive(false);
            if (_pic != null) _pic.gameObject.SetActive(false);
        }

        static void SetGameText(string id, string text, bool keep = false)
        {
            var tm = TextManager.Instance;
            if (tm == null || tm.LangText == null) return;
            if (!keep && !_saved.ContainsKey(id) && tm.LangText.ContainsKey(id)) _saved[id] = tm.LangText[id];
            tm.LangText[id] = text;
        }

        // ------------------------------------------------------------ the entries, as game tips
        static Il2CppSystem.Collections.Generic.List<TipsData> Entries()
        {
            if (_list != null) return _list;
            _list = new Il2CppSystem.Collections.Generic.List<TipsData>();
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontUnloadUnusedAsset };
            var clear = new Color32[16];
            tex.SetPixels32(clear);
            tex.Apply();
            for (int t = 0; t < GuideText.Count; t++)
            {
                var d = ScriptableObject.CreateInstance(Il2CppType.Of<TipsData>()).Cast<TipsData>();
                d.hideFlags = HideFlags.DontUnloadUnusedAsset;
                d.name = "CSR_Guide_" + (t + 1).ToString("00");
                d.serialNo = 90000 + t;
                d.tipsTitleMsgId = "csr_guide_" + (t + 1).ToString("00");
                d.isPJWTips = false;
                d.tipsDataList = new Il2CppSystem.Collections.Generic.List<TipsDataParam>();
                var sp = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                sp.hideFlags = HideFlags.DontUnloadUnusedAsset;
                d.tipsDataList.Add(new TipsDataParam { TriggerName = d.name, SpriteName = sp });   // GetName() = its name
                d.SetDone(true);
                _topicOf[d.Pointer] = t;
                _list.Add(d);
            }
            return _list;
        }

        static void AfterGetTips(string searchDataNameRegex, ref Il2CppSystem.Collections.Generic.List<TipsData> __result)
        {
            if (!Active) return;
            try
            {
                var tm = TextManager.Instance;
                if (tm != null && tm.LangText != null)
                    for (int t = 0; t < GuideText.Count; t++) tm.LangText["csr_guide_" + (t + 1).ToString("00")] = GuideText.TopicTitle(t, _lang);
                var all = Entries();
                // The game asks for the whole list with a pattern and for each topic by its name: if the pattern
                // names specific topics, only those; otherwise, all of them.
                var only = new Il2CppSystem.Collections.Generic.List<TipsData>();
                foreach (var d in all)
                {
                    bool ok;
                    try { ok = System.Text.RegularExpressions.Regex.IsMatch(d.name, searchDataNameRegex ?? ""); } catch { ok = false; }
                    if (ok) only.Add(d);
                }
                __result = only.Count > 0 && only.Count < all.Count ? only : all;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] list: " + e.Message); }
        }

        static bool Ours(TipsData d, out int topic)
        {
            topic = -1;
            return d != null && _topicOf.TryGetValue(d.Pointer, out topic);
        }

        static TipsData Arg(object[] a) => a != null && a.Length > 0 ? a[0] as TipsData : null;

        static bool BeforeTipsTalk(object[] __args) => !Ours(Arg(__args), out _);   // no character dialogue

        static bool BeforeTipsDone(object[] __args, ref bool __result)
        {
            if (!Ours(Arg(__args), out _)) return true;
            __result = true;
            return false;
        }

        // ------------------------------------------------------------ each page's text
        static void AfterTipsDisplay(OutGameTips __instance, object[] __args)
        {
            try
            {
                var img = __instance.tipsImage;
                if (img == null) return;
                if (!Ours(Arg(__args), out int topic) || !Active)
                {
                    if (_page != null) _page.gameObject.SetActive(false);
                    if (_pic != null) _pic.gameObject.SetActive(false);
                    return;
                }
                if (_page == null || _page.transform.parent != img.transform)
                {
                    var go = new GameObject("CSR_GuidePage");
                    var rt = go.AddComponent<RectTransform>();
                    rt.SetParent(img.transform, false);
                    rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                    _page = go.AddComponent<TextMeshProUGUI>();
                    var src = __instance.tutorialDocText ?? __instance.tipsTitleText;
                    if (src != null) { _page.font = src.font; _page.fontSharedMaterial = src.fontSharedMaterial; }
                    _page.color = new Color(0.10f, 0.12f, 0.11f, 1f);
                    _page.alignment = TextAlignmentOptions.Top;
                    _page.enableWordWrapping = true;
                    _page.richText = true;
                    _page.enableAutoSizing = false;
                    _page.fontSize = BodySize;
                    _page.lineSpacing = 12;
                    _page.raycastTarget = false;
                }
                HideTutorialStart(__instance, true);
                _page.gameObject.SetActive(true);
                _tips = __instance;
                if (topic != _topic) _pageNo = 0;
                _topic = topic;
                _shown = null;
                SetPicture(img.transform, topic);
                RefreshPage();
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] page: " + e.Message); }
        }

        /// <summary>The page's picture; its text goes below (Layout).</summary>
        static void SetPicture(Transform parent, int topic)
        {
            _picName = GuideText.Picture(topic, _pageNo);
            _laidOut = null;
            if (_pic == null || _pic.transform.parent != parent)
            {
                var go = new GameObject("CSR_GuidePic");
                var rt = go.AddComponent<RectTransform>();
                rt.SetParent(parent, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
                _pic = go.AddComponent<RawImage>();
                _pic.raycastTarget = false;
            }
            _pic.texture = PictureTexture(_picName);
            _pic.gameObject.SetActive(true);
            PictureIcons();
        }

        /// <summary>Places the page like the game's tips: the picture fills the game's image box, and its text goes centred
        /// below. Repeated if the page size changes (when opening it may not have it yet) or its icons do.</summary>
        static void Layout()
        {
            var size = _page.transform.parent.GetComponent<RectTransform>().rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            string key = size.x + "x" + size.y;
            if (key == _laidOut) return;
            _laidOut = key;
            float picH = size.x * PicHeight / PicWidth;
            _pic.rectTransform.anchoredPosition = Vector2.zero;
            _pic.rectTransform.sizeDelta = new Vector2(size.x, picH);
            foreach (var (t, px) in _picIcons) if (t != null) t.fontSize = px * picH / PicHeight * 0.6f;   // (an icon is drawn 1.6 times its font size)
            _page.rectTransform.offsetMin = new Vector2(0, -ExtraBelow);
            _page.rectTransform.offsetMax = new Vector2(0, -(picH + PicTextGap));
        }

        /// <summary>The picture (embedded in the DLL from plugin/guide) as a texture; loaded once.</summary>
        static Texture2D PictureTexture(string name)
        {
            if (_picTex.TryGetValue(name, out var t)) return t;
            Texture2D tex = null;
            try
            {
                byte[] data = null;
                using (var st = typeof(Guide).Assembly.GetManifestResourceStream("CrimeSightRevival.Guide." + name + ".jpg"))
                    if (st != null) { var ms = new MemoryStream(); st.CopyTo(ms); data = ms.ToArray(); }
                if (data != null)
                {
                    tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "csr_guide_" + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                    if (!ImageConversion.LoadImage(tex, data, false)) tex = null;
                }
                if (tex == null) Plugin.L.LogWarning("[Guide] could not load screenshot " + name);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] screenshot " + name + ": " + e.Message); tex = null; }
            _picTex[name] = tex;
            return tex;
        }

        /// <summary>Sets the topic's text (again if there are icons now that weren't there before).</summary>
        static void RefreshPage()
        {
            if (_page == null || _pic == null || _topic < 0) return;
            if (Pad.KeyIcons != null && _page.spriteAsset != Pad.KeyIcons) { _page.spriteAsset = Pad.KeyIcons; _shown = null; }
            var text = Icons(PageText());
            PictureIcons();                                              // again if the controller in use changes
            if (text == _shown) { Layout(); return; }
            _page.text = text;
            _shown = text;
            Layout();
        }

        // ------------------------------------------------------------ controller icons on the pictures
        // The controller topic's pictures leave their buttons out: here they get the icons of the controller in use
        // (GuideText.PictureIcons), over the picture and scaled with it.
        const float PicWidth = 860f, PicHeight = 480f;                     // the pictures' size in pixels
        static string _iconsKey;
        static readonly List<(TextMeshProUGUI t, float size)> _picIcons = new();

        static void PictureIcons()
        {
            try
            {
                string style = Pad.PadStyle ?? "xbox";
                var icons = GuideText.PictureIcons(_picName);
                string key = icons != null && Pad.KeyIcons != null ? _picName + "|" + style + "|" + _pic.GetInstanceID() : null;
                if (key == _iconsKey) return;
                _iconsKey = key;
                foreach (var (t, _) in _picIcons) if (t != null) UnityEngine.Object.Destroy(t.gameObject);
                _picIcons.Clear();
                if (key == null) return;
                foreach (var (btn, x, y, size) in icons)
                {
                    var go = new GameObject("CSR_GuideIcon_" + btn);
                    var rt = go.AddComponent<RectTransform>();
                    rt.SetParent(_pic.transform, false);
                    rt.anchorMin = new Vector2((x - size) / PicWidth, 1 - (y + size) / PicHeight);
                    rt.anchorMax = new Vector2((x + size) / PicWidth, 1 - (y - size) / PicHeight);
                    rt.offsetMin = rt.offsetMax = Vector2.zero;
                    var t = go.AddComponent<TextMeshProUGUI>();
                    t.font = _page.font;
                    t.spriteAsset = Pad.KeyIcons;
                    t.enableWordWrapping = false;
                    t.raycastTarget = false;
                    t.alignment = TextAlignmentOptions.Center;
                    t.text = btn.StartsWith("dpad") || btn.EndsWith("stick") ? $"<sprite name=\"csr_{btn}\">" : $"<sprite name=\"csr_{style}_{btn}\">";
                    _picIcons.Add((t, size));
                }
                _laidOut = null;                                         // their size goes with the picture's (Layout)
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] controller icons: " + e.Message); }
        }

        // ------------------------------------------------------------ pages
        // A long topic is split into pages with {PAGE} (GuideText). The game's arrows (which in its tips go
        // with what the character says) here turn the guide's pages; the title has "page/total".
        static string[] Pages() => (GuideText.Page(_topic, _lang) ?? "").Split(new[] { "{PAGE}" }, StringSplitOptions.None);

        static string PageText()
        {
            var p = Pages();
            _pageNo = Math.Max(0, Math.Min(_pageNo, p.Length - 1));
            return p[_pageNo].TrimStart('\r', '\n');
        }

        static readonly HashSet<int> _arrowSound = new();                 // arrows that already have the hover sound

        static bool BeforePrevPage() => !Active || !TurnPage(-1);
        static bool BeforeNextPage() => !Active || !TurnPage(1);

        static bool TurnPage(int dir)
        {
            try
            {
                if (_tips == null || _topic < 0) return false;
                int n = Pages().Length, to = Math.Max(0, Math.Min(n - 1, _pageNo + dir));
                if (to == _pageNo) return true;
                _pageNo = to;
                try { AudioManager.PlayOutGameNormalClick(); } catch { }     // the game's click, like its other buttons
                _shown = null;
                var img = _tips.tipsImage;
                if (img != null) SetPicture(img.transform, _topic);
                RefreshPage();
                return true;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Guide] page: " + e.Message); return true; }
        }

        /// <summary>Every frame with the guide open: icons, text, page arrows and their number.</summary>
        static void GuideFrame()
        {
            if (!Active || _tips == null) return;
            if (Pad.KeyIcons == null) Pad.EnsureIcons();
            try { SelectFirst(); } catch (Exception e) { _openedAt = -100f; Plugin.L.LogWarning("[Guide] first topic: " + e.Message); }
            RefreshPage();
            int n = _topic >= 0 ? Pages().Length : 1;
            void Show(Button b, bool on)
            {
                if (b == null) return;
                if (b.gameObject.activeSelf != on) b.gameObject.SetActive(on);
                // the game's page arrows have no hover sound (in its tips they go with the character's talk); given once
                if (on && _arrowSound.Add(b.GetInstanceID())) try { UIScriptingHelper.SetMouseOverSoundEvent(b); } catch { }
            }
            Show(_tips.prevButton, n > 1 && _pageNo > 0);
            Show(_tips.nextButton, n > 1 && _pageNo < n - 1);
            var title = _tips.tipsTitleText;
            if (title != null && _topic >= 0)
            {
                string want = GuideText.TopicTitle(_topic, _lang) + (n > 1 ? $" {_pageNo + 1}/{n}" : "");
                if (title.text != want) title.text = want;
            }
        }

        static readonly List<GameObject> _hidden = new();

        /// <summary>The "Start the tutorial" button has no place in the guide; it is given back before seeing a tutorial.</summary>
        static void HideTutorialStart(OutGameTips t, bool hide)
        {
            if (hide)
            {
                foreach (var go in new[] { t.tutorialNull, t.tutorialButton != null ? t.tutorialButton.gameObject : null })
                    if (go != null && go.activeSelf) { go.SetActive(false); _hidden.Add(go); }
                return;
            }
            foreach (var go in _hidden) try { if (go != null) go.SetActive(true); } catch { }
            _hidden.Clear();
        }

        static bool BeforeTutorialDisplay(OutGameTips __instance)
        {
            if (Active) return false;
            if (_hidden.Count > 0) HideTutorialStart(__instance, false);
            return true;
        }

        /// <summary>{B}, {LS}... -> icons of the gamepad in use (or the Xbox one if there is none).</summary>
        static string Icons(string text)
        {
            string st = Pad.PadStyle ?? "xbox";
            string S(string n) => $"<sprite name=\"csr_{n}\">";
            return text
                .Replace("{B}", S(st + "_b")).Replace("{Y}", S(st + "_y")).Replace("{LS}", S("lstick")).Replace("{RS}", S("rstick"))
                .Replace("{H}", "<color=#1f6e57>").Replace("{/H}", "</color>");
        }
    }
}
