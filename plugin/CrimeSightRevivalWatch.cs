// CRIMESIGHT Revival - watching a public match (spectators).
//
// The room list offers the public matches in progress, with their spectator slots (server/watch.py): "Watch" over the
// turn and how many people watch, in the Room Status column; pointing at one shows its players (CrimeSightRevivalAsync.cs).
// Clicking one goes in the same way as a rejoin, the game's own way back to a match (Rejoin.GoBack): the match is replayed
// fast up to now and then plays live. The server gives this game the view of a Sherlock seat, and nothing it sends reaches
// the match.
// While watching (the server's "CsrWatch", see CrimeSightRevivalTeam.cs) the game's clicks and keys are blocked and its
// dialogue is skipped, the same as catching up, and so are the stamp window and replies to stamps. Pointing at things
// still works (the portraits...), and so do the log's clicks and scrolling (it holds what the seat's player saw) and the
// settings (the wrench, or Esc), where the Forfeit tab becomes "Leave". Their own cursor avatar doesn't show, as in a
// replay. The match's opening banner says "You are watching Sherlock." in place of "Your AI is Sherlock.". What only a
// player uses is hidden: the order slots, Commit, the skip button, the suspect and mute buttons beside the names, the
// role icons beside them (the seat's view would show the roles of its side: the detectives' with "Reveal Partner"), the
// accusation's Confirm, countdown and instruction, the key hints and the "waiting for everyone" notice. A band at the
// bottom says they are watching. The game's idle count is reset every frame (no "No input detected"). The game only
// plays a turn's actions once it has sent its own orders: when the players' orders are in, the server says so
// ("Orders") and the command phase's timer is run out at once, so it sends empty ones (nothing it sends reaches the
// match). The seat shows its player's name (CrimeSightRevivalTeam.cs). When the match is over the server gives the input
// back for the results; after them the game goes home: the Rematch window says so and has one button, To Home Screen (a
// spectator has no seat in the next match). If the game shows an error window meanwhile (the connection lost), the input
// comes back so it can be closed.
// Players and spectators see how many people watch the match: the eye and the count above the player list (the
// server's "CsrWatchers", only while someone watches; a spectator counts themselves).
using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static class Watch
    {
        /// <summary>This game watches a match: its input is blocked.</summary>
        internal static bool Watching { get; private set; }

        /// <summary>The player list shows the seat's player in place of this game's own name (CrimeSightRevivalTeam.cs):
        /// while watching and on the results after it.</summary>
        internal static bool ShowsSeat => Watching || _ended;

        static bool _ended;             // the watched match is over: its results are on screen
        static float _quietUntil;    // until then, the game's error window is skipped (the server's "Breakup")
        static GameObject _band;
        static Button _leave;                   // the settings' Leave, in place of Forfeit
        static Button _forfeit;                 // the game's Forfeit, hidden meanwhile
        static SystemSettingTabBase _forfeitTab;
        static readonly List<TextMeshProUGUI> _forfeitLabels = new();
        static SystemSettingController _forfeitCtrl;
        static readonly List<string> _forfeitTexts = new();
        static readonly List<PlayersInfoOne> _names = new();
        static bool _endOrders;         // the players' orders are in: this game's command phase ends now
        static Hud _hud;
        static DetectiveSceneHud _accuse;   // the accusation's
        static float _nextLook;

        public static void Init(Harmony h)
        {
            foreach (var key in new[] { "IsDown", "IsUp", "IsStatus" })
                Patch(h, AccessTools.DeclaredMethod(typeof(KeySettingManager), key), postfix: nameof(AfterKey));
            Patch(h, AccessTools.Method(typeof(SystemSettingController), nameof(SystemSettingController.OpenSystemSetting)),
                postfix: nameof(AfterSettingsOpen));
            Patch(h, AccessTools.Method(typeof(SystemSettingSurrenderItem), "OnOpen"), postfix: nameof(AfterForfeitTab));
            foreach (var shut in new[] { "Close", "CloseSystemSetting", "ClosePopups" })
                Patch(h, AccessTools.DeclaredMethod(typeof(InGameOptionPopups), shut), postfix: nameof(AfterSettingsShut));
            Patch(h, AccessTools.DeclaredMethod(typeof(SystemSettingController), "ClickBack"), postfix: nameof(AfterSettingsShut));
            foreach (var lockTab in new[] { "ChangeUsableTab", "ChangeActivateTab" })
                Patch(h, AccessTools.DeclaredMethod(typeof(SystemSettingController), lockTab), prefix: nameof(BeforeTabLock));
            Patch(h, AccessTools.Method(typeof(ErrorMessageManager), nameof(ErrorMessageManager.DisplayErrorMessage),
                new[] { typeof(int) }), prefix: nameof(BeforeErrorWindow));
            Patch(h, AccessTools.Method(typeof(ErrorMessageManager), nameof(ErrorMessageManager.DisplayErrorMessage),
                new[] { typeof(string).MakeByRefType() }), prefix: nameof(BeforeErrorWindow));
            foreach (var add in new[] { "AddPlayer", "AddDummyPlayer" })
                Patch(h, AccessTools.DeclaredMethod(typeof(PlayersInfo), add), postfix: nameof(AfterPlayerAdded));
            Patch(h, AccessTools.DeclaredMethod(typeof(EventSystem), "Update"), prefix: nameof(BeforeEventSystem));
            Patch(h, AccessTools.Method(typeof(TextManager), nameof(TextManager.GetLangText), new[] { typeof(string).MakeByRefType() }),
                postfix: nameof(AfterLangText));
            foreach (var n in new[] { nameof(OutGameRematchPopup.SetText), nameof(OutGameRematchPopup.Open) })
                Patch(h, AccessTools.DeclaredMethod(typeof(OutGameRematchPopup), n), postfix: nameof(AfterRematchWindow));
            Patch(h, AccessTools.Method(typeof(CursorAvatar), nameof(CursorAvatar.IsDisplay), new[] { typeof(bool).MakeByRefType() }),
                postfix: nameof(AfterCursorDisplay));
            Patch(h, AccessTools.DeclaredMethod(typeof(PlayersInfoOne), nameof(PlayersInfoOne.SetRoleIconActive)),
                prefix: nameof(BeforeRoleIcon));
            Patch(h, AccessTools.DeclaredMethod(typeof(PlayersInfo), nameof(PlayersInfo.SetRoleIconActive)),
                prefix: nameof(BeforeRoleIcons));
            Patch(h, AccessTools.DeclaredMethod(typeof(Stamp), nameof(Stamp.EventStampClick)), prefix: nameof(BeforeStampClick));
        }

        static void Patch(Harmony h, System.Reflection.MethodBase m, string prefix = null, string postfix = null)
        {
            try
            {
                if (m == null) { Plugin.L.LogWarning("[Watch] method not found for " + (prefix ?? postfix)); return; }
                HarmonyMethod Hm(string n) => n == null ? null : new HarmonyMethod(typeof(Watch).GetMethod(n,
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
                h.Patch(m, prefix: Hm(prefix), postfix: Hm(postfix));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] " + m?.Name + ": " + e.Message); }
        }

        /// <summary>The server's "CsrWatch": "1" this game starts watching, "0" the match is over (results, then home).</summary>
        internal static void FromServer(string on, string orders)
        {
            if (on == "1" && !string.IsNullOrEmpty(orders))
            {
                _endOrders = orders == "1";
                Plugin.L.LogInfo("[Watch] " + (_endOrders ? "the players' orders are in" : "the actions start"));
                return;
            }
            Plugin.L.LogInfo("[Watch] " + (on == "1" ? "watching a match" : "the match is over"));
            if (on == "1")
            {
                Watching = true;
                _ended = false;
                return;
            }
            Stop();
            _ended = true;
        }

        static void Stop()
        {
            if (!Watching) return;
            Watching = false;
            _endOrders = false;
            _settingsOpen = false;
            _hud = null;
            _accuse = null;
            _names.Clear();
            HideBand();
        }

        // the stamp window stays shut
        static void AfterKey(ref bool __result, ref string id)
        {
            if (!Watching || !__result) return;
            if (id == "RightClick" || id == "PingStampMenu") __result = false;
        }

        // no reply to a stamp: clicking one on a character goes past the blocked clicks
        static bool BeforeStampClick(ref bool __result)
        {
            if (!Watching) return true;
            __result = false;
            return false;
        }

        // ---------------------------------------------------------------- Leave, in the settings
        internal static Button LeaveButton => _leave != null && _leave.gameObject.activeInHierarchy ? _leave : null;   // gamepad Start

        static bool _settingsOpen;      // the settings window (the game's own "is open" checks say no for it)
        static string _forfeitId;       // the Forfeit tab's id (SystemSettingSurrenderItem.GetTabID)

        /// <summary>The game locks the Forfeit tab outside the command phase: while watching, it stays usable (Leave).</summary>
        static void BeforeTabLock(SystemSettingController __instance, string __0, ref bool __1)
        {
            try
            {
                if (!Watching || __1) return;
                if (_forfeitId == null && __instance?.itemTabDict != null)
                    foreach (var kv in __instance.itemTabDict)
                    {
                        var item = kv.Key?.TryCast<SystemSettingSurrenderItem>();
                        if (item != null) { _forfeitId = item.GetTabID(); break; }
                    }
                if (__0 == _forfeitId) __1 = true;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] tab lock: " + e.Message); }
        }

        static void AfterSettingsShut() => _settingsOpen = false;

        /// <summary>The settings open: while watching, the Forfeit tab is called "Leave" (its name back otherwise).</summary>
        static void AfterSettingsOpen(SystemSettingController __instance)
        {
            _settingsOpen = Watching;
            try
            {
                if (_forfeitTab != null && !Watching)
                {
                    for (int i = 0; i < _forfeitLabels.Count; i++)
                        if (_forfeitLabels[i] != null) _forfeitLabels[i].text = _forfeitTexts[i];
                    _forfeitTab = null;
                }
                if (Watching) LeaveTab(__instance);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] settings: " + e.Message); }
        }

        /// <summary>The Forfeit tab says Leave and works in any phase (the game locks it outside the command phase and
        /// sets its name again: done every frame while the settings are open).</summary>
        static void LeaveTab(SystemSettingController ctrl)
        {
            if (ctrl != _forfeitCtrl) { _forfeitCtrl = ctrl; _forfeitTab = null; }    // a new match scene: a new window
            if (_forfeitTab == null && ctrl?.itemTabDict != null)
            {
                _forfeitLabels.Clear();
                _forfeitTexts.Clear();
                foreach (var kv in ctrl.itemTabDict)
                {
                    if (kv.Key?.TryCast<SystemSettingSurrenderItem>() == null || kv.Value == null) continue;
                    _forfeitTab = kv.Value;
                    foreach (var t in kv.Value.GetComponentsInChildren<TextMeshProUGUI>(true))     // its name, whatever the tab's kind
                    {
                        _forfeitLabels.Add(t);
                        _forfeitTexts.Add(t.text);
                    }
                    break;
                }
            }
            if (_forfeitTab == null) return;
            var leave = Text(LeaveText);
            foreach (var t in _forfeitLabels)
                if (t != null && t.text != leave) t.text = leave;
            if (!_forfeitTab.IsInteractable()) _forfeitTab.SetInteractable(true);
            if (_leave != null && !_leave.interactable) _leave.interactable = true;
        }

        /// <summary>The Forfeit tab: while watching, Leave in place of Forfeit, usable in any phase.</summary>
        static void AfterForfeitTab(SystemSettingSurrenderItem __instance)
        {
            try
            {
                var src = __instance?.SurrenderButton;
                if (src == null) return;
                if (!Watching)
                {
                    if (_leave != null) _leave.gameObject.SetActive(false);
                    if (_forfeit != null) { _forfeit.gameObject.SetActive(true); _forfeit = null; __instance.SetText(); }
                    return;
                }
                if (_leave == null)
                {
                    var go = UnityEngine.Object.Instantiate(src.gameObject, src.transform.parent, false);
                    go.name = "CSR_WatchLeave";
                    _leave = go.GetComponent<Button>();
                    _leave.onClick = new Button.ButtonClickedEvent();     // without the game's Forfeit
                    _leave.onClick.AddListener(new Action(() =>
                    {
                        try { AudioManager.PlayOutGameDecideClick(); } catch { }
                        Leave();
                    }));
                    AsyncMatch.HoverSound(go, () => _leave != null && _leave.interactable);
                    var label = go.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (label != null) label.text = Text(LeaveText);
                }
                _leave.gameObject.SetActive(true);
                _leave.interactable = true;
                _forfeit = src;
                src.gameObject.SetActive(false);
                if (__instance.BodyTMP != null) __instance.BodyTMP.text = Text(LeaveBody);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] leave button: " + e.Message); }
        }

        /// <summary>The Rematch window's button after watching a match (To Home Screen, CrimeSightRevivalResults.cs): home.</summary>
        internal static bool QuitInstead(OutGameRematchPopup popup)
        {
            if (!_ended || popup == null) return false;
            _ended = false;
            Team.EndSeat();
            Plugin.L.LogInfo("[Watch] rematch after watching: back home instead");
            popup.ClickBack();
            return true;
        }

        static bool BeforeErrorWindow(ref bool __result)
        {
            if (Time.unscaledTime >= _quietUntil)
            {
                if (Watching)
                {
                    // the match is gone (the connection lost...): input back, so the window can be closed
                    Plugin.L.LogInfo("[Watch] the game's error window while watching: input back");
                    Stop();
                    Team.EndSeat();
                    Rejoin.SetCatchUp("0");
                }
                return true;
            }
            _quietUntil = 0f;
            Plugin.L.LogInfo("[Watch] the game's error window skipped: back to the home screen");
            __result = true;
            return false;
        }

        static void Leave()
        {
            if (!Watching) return;
            Plugin.L.LogInfo("[Watch] leaving the match");
            Stop();
            Team.EndSeat();
            _quietUntil = Time.unscaledTime + 15f;
            try
            {
                // the server sends this game home ("Breakup")
                NetworkManager.Instance?.Abandon("{\"csr_watch\":\"leave\"}",
                    DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(new Action(() => { })),
                    DelegateSupport.ConvertDelegate<Il2CppSystem.Action<string, NetworkManager.ErrorCode>>(
                        new Action<string, NetworkManager.ErrorCode>((m, c) => Plugin.L.LogWarning("[Watch] leaving: " + m))));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] leaving: " + e.Message); }
        }

        public static void Frame()
        {
            WatchersFrame();
            if (_ended && GameManager.instance == null)
            {
                // out of the watched match's results another way: its seat goes, and Rematch is the game's own again
                _ended = false;
                Team.EndSeat();
            }
            if (ShowsSeat) HideRoleIcons();
            if (!Watching) return;
            if (TalkSkip.Current() != null) TalkSkip.Close();
            Rejoin.NotIdle();
            EndOrders();
            HidePlayerHud();
            if (Rejoin.CatchingUp) { HideBand(); return; }          // its own cover meanwhile
            if (SettingsOpen())
            {
                // its clicks work there (Leave...); the band would cover its Close
                HideBand();
                try { LeaveTab(_hud?.optionPopups?.systemSettingControllerVer2); }
                catch (Exception e) { Plugin.L.LogWarning("[Watch] Leave tab: " + e.Message); }
                return;
            }
            if (_band == null) ShowBand();
            var wrench = Wrench();
            if (wrench != null && (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0) && Over(wrench)))
            {
                // the one button that works on the board (also Esc)
                Plugin.L.LogInfo("[Watch] settings");
                try { AudioManager.PlayOutGameNormalClick(); } catch { }
                if (wrench == _hud.OptionButton) _hud.optionPopups?.ClickOptionButton();
                else _hud.optionPopups?.ClickSystemSettingButton();
                return;
            }
        }

        /// <summary>The game's clicks and pointing (menus, the board) go through its EventSystems: while watching live
        /// they only run when nothing is pressed (pointing), or for the mouse over the log; the settings work as usual.
        /// (Catching up has its own cover.)</summary>
        static bool BeforeEventSystem()
        {
            if (!Watching || Rejoin.CatchingUp) return true;
            try
            {
                if (SettingsOpen()) return true;
                bool held = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);
                if (Input.anyKey && !held) return false;                                  // keys (and pad buttons)
                bool mouse = held || Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2)
                             || Input.mouseScrollDelta != Vector2.zero;
                return !mouse || OverLog();
            }
            catch { return false; }
        }

        static bool OverLog()
        {
            var m = InGameLogManager.Instance;
            if (m == null) return false;
            if (m.IsMouseCursorOverWindow()) return true;
            var open = m.logWindow?.rootButton;                    // its open/close tab
            return open != null && open.gameObject.activeInHierarchy && Over(open);
        }

        /// <summary>Their own cursor avatar doesn't show (as in a replay): they have no seat.</summary>
        static void AfterCursorDisplay(ref bool __0, ref bool __result)
        {
            if (__result && __0 && ShowsSeat) __result = false;
        }

        static bool SettingsOpen()
        {
            try
            {
                return _settingsOpen || _hud?.optionPopups != null && _hud.optionPopups.IsOpenOption();
            }
            catch { return false; }
        }

        static bool Over(Button b)
        {
            var rt = b.GetComponent<RectTransform>();
            var canvas = b.GetComponentInParent<Canvas>();
            var cam = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, cam);
        }

        // the match's wrench (the settings)
        static Button Wrench()
        {
            if (_hud == null) return null;
            if (Shown(_hud.OptionButton)) return _hud.OptionButton;
            if (Shown(_hud.SystemSettingButton)) return _hud.SystemSettingButton;
            return null;
        }

        static bool Shown(Button b) => b != null && b.gameObject.activeInHierarchy && b.interactable;

        /// <summary>The players' orders are in: the command phase's timer runs out now (the game then sends its own empty
        /// orders, the way it does when a player's time is up).</summary>
        static void EndOrders()
        {
            if (!_endOrders) return;
            try
            {
                var gm = GameManager.instance;
                if (gm != null && gm.IsInstructPhase() && gm.instructStartTime > -100000f) gm.instructStartTime = -1000000f;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] orders: " + e.Message); _endOrders = false; }
        }

        /// <summary>What only a player uses: hidden every frame (the game shows some of it again at each phase).</summary>
        static void HidePlayerHud()
        {
            if ((_hud == null || _accuse == null) && Time.unscaledTime >= _nextLook)
            {
                // looked for twice a second (one of them is always missing: they are in different scenes)
                _nextLook = Time.unscaledTime + 0.5f;
                try
                {
                    if (_hud == null)
                        foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Hud>()))
                            if ((_hud = o?.TryCast<Hud>()) != null) break;
                    if (_accuse == null)
                        foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<DetectiveSceneHud>()))
                            if ((_accuse = o?.TryCast<DetectiveSceneHud>()) != null) break;
                }
                catch (Exception e) { Plugin.L.LogWarning("[Watch] hud: " + e.Message); }
            }
            try
            {
                if (_hud != null)
                {
                    Off(_hud.instructCompleteButton?.gameObject);       // Commit
                    Off(_hud.skipActionPhaseButton?.gameObject);
                    Off(_hud.instructBGGameObject);                      // the order slots
                    Off(_hud.instructPawnsIconSum);
                    Off(_hud.helpArea);                                  // the key hints along the bottom
                    Off(_hud.dynamicKeyHelp?.gameObject);                // ... and beside the cursor
                    Off(_hud.waitDisplayObject?.gameObject);             // "Waiting for everyone to finish their commands"
                    if (_hud.InstructCompleteCG != null && _hud.InstructCompleteCG.alpha > 0f)
                        _hud.InstructCompleteCG.alpha = 0f;              // the players' ready icons, top right
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] hud: " + e.Message); _hud = null; }
            try
            {
                if (_accuse != null)
                {
                    Off(_accuse.decideButtonObject);                     // the accusation's Confirm
                    Off(_accuse.whiteTimeTextObject);                    // ... and its countdown (not the timer's own
                                                                         // object: it is DetectiveManager's, and switched
                                                                         // off, the results never came after the killer)
                    Off(_accuse.DescriptionObject);                      // "Select the pawn you believe to be the villain."
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] accusation: " + e.Message); _accuse = null; }
            try
            {
                // beside each name: suspect (the vote) and mute
                if (_names.Count == 0 && Time.unscaledTime >= _nextNames)
                {
                    _nextNames = Time.unscaledTime + 0.5f;
                    foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<PlayersInfoOne>()))
                    {
                        var one = o?.TryCast<PlayersInfoOne>();
                        if (one != null) _names.Add(one);
                    }
                }
                foreach (var one in _names)
                {
                    if (one == null) { _names.Clear(); break; }             // a new scene: looked for again
                    Off(one.voteButton?.gameObject);
                    Off(one.muteButton?.gameObject);
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] names: " + e.Message); _names.Clear(); }
        }

        static float _nextNames;

        // ---------------------------------------------------------------- how many people watch
        static int _watchers;
        static PlayersInfo _list;
        static bool _hadList;
        static GameObject _eye;
        static Text _eyeCount;
        static Sprite _eyeSprite;

        /// <summary>The server's "CsrWatchers": how many people watch this match now.</summary>
        internal static void Watchers(string count)
        {
            int.TryParse(count, out _watchers);
            Plugin.L.LogInfo("[Watch] spectators: " + _watchers);
        }

        // the role icons beside the names: never shown to a spectator (until the match's screen is gone)
        static void BeforeRoleIcon(ref bool __0) { if (ShowsSeat) __0 = false; }
        static void BeforeRoleIcons(ref bool __1) { if (ShowsSeat) __1 = false; }

        static void HideRoleIcons()
        {
            try
            {
                if (_list == null) return;                      // (also a destroyed one: Unity's own null check)
                var rows = _list.playersInfoOneList;
                if (rows == null) return;
                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (row == null) continue;
                    var img = row.roleImage;
                    if (img != null) Off(img.gameObject);
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] role icons: " + e.Message); }
        }

        /// <summary>The game fills a match's player list: this one gets the eye.</summary>
        static void AfterPlayerAdded(PlayersInfo __instance)
        {
            if (__instance == null || __instance == _list) return;
            _list = __instance;
            _hadList = true;
            _eye = null;
            if (Watching) Team.SeatNamesNow();
        }

        /// <summary>The eye and the count, above the player list: shown while someone watches.</summary>
        static void WatchersFrame()
        {
            if (_list == null)
            {
                // out of the match: its count goes with it. A count that comes while the next match loads (before
                // its list) is kept
                if (_hadList) { _hadList = false; _watchers = 0; }
                return;
            }
            try
            {
                if (_watchers <= 0)
                {
                    if (_eye != null && _eye.activeSelf) _eye.SetActive(false);
                    return;
                }
                if (_eye == null && !MakeEye()) return;
                // over the top name (the list can change as players are added)
                PlayersInfoOne top = null;
                float topY = float.MinValue;
                foreach (var one in _list.playersInfoOneList)
                {
                    if (one == null || !one.gameObject.activeInHierarchy) continue;
                    float y = one.transform.position.y;
                    if (y > topY) { topY = y; top = one; }
                }
                if (top == null) { if (_eye.activeSelf) _eye.SetActive(false); return; }
                var corners = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
                top.GetComponent<RectTransform>().GetWorldCorners(corners);
                var rt = _eye.GetComponent<RectTransform>();
                float topEdge = rt.parent.InverseTransformPoint(corners[1]).y;
                if (top.nameText != null) top.nameText.rectTransform.GetWorldCorners(corners);
                float x = rt.parent.InverseTransformPoint(corners[1]).x;          // in line with the names
                rt.localPosition = new Vector3(x, topEdge + 4f, 0f);                      // over the top row
                string n = _watchers.ToString();
                if (_eyeCount.text != n) _eyeCount.text = n;
                if (!_eye.activeSelf) _eye.SetActive(true);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] spectators: " + e); _list = null; _eye = null; }
        }

        static bool MakeEye()
        {
            if (Pad.EyeTexture == null) Pad.EnsureIcons();
            var tex = Pad.EyeTexture;
            Text name = null;
            foreach (var one in _list.playersInfoOneList)
                if (one != null && one.nameText != null) { name = one.nameText; break; }
            if (tex == null || name == null) return false;
            if (_eyeSprite == null)
            {
                _eyeSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                _eyeSprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            // the names' size and scale; white like the key hints (the names' colors are the players')
            int size = name.resizeTextForBestFit ? name.resizeTextMaxSize : name.fontSize;
            float h = size * 0.75f, w = h * tex.width / tex.height;
            _eye = new GameObject("CSR_Spectators");
            _eye.transform.SetParent(_list.transform, false);           // hidden with the list
            var rt = _eye.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(w + size * 3f, size * 1.2f);
            _eye.AddComponent<LayoutElement>().ignoreLayout = true;
            var ls = _list.transform.lossyScale;
            if (ls.y > 0f) rt.localScale = new Vector3(name.transform.lossyScale.x / ls.x, name.transform.lossyScale.y / ls.y, 1f);
            var color = Color.white;

            var icon = new GameObject("Eye");
            icon.transform.SetParent(_eye.transform, false);
            var irt = icon.AddComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0f, 0.5f);
            irt.sizeDelta = new Vector2(w, h);
            var img = icon.AddComponent<Image>();
            img.sprite = _eyeSprite;
            img.color = color;
            img.raycastTarget = false;

            var count = new GameObject("Count");
            count.transform.SetParent(_eye.transform, false);
            var crt = count.AddComponent<RectTransform>();
            crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
            crt.offsetMin = new Vector2(w + size * 0.3f, 0f); crt.offsetMax = Vector2.zero;
            _eyeCount = count.AddComponent<Text>();
            _eyeCount.font = name.font;
            _eyeCount.fontSize = size;
            _eyeCount.fontStyle = name.fontStyle;
            _eyeCount.color = color;
            _eyeCount.alignment = TextAnchor.MiddleLeft;
            _eyeCount.horizontalOverflow = HorizontalWrapMode.Overflow;
            _eyeCount.verticalOverflow = VerticalWrapMode.Overflow;
            _eyeCount.raycastTarget = false;
            return true;
        }

        static void Off(GameObject go)
        {
            if (go != null && go.activeSelf) go.SetActive(false);
        }

        static void ShowBand()
        {
            try
            {
                _band = new GameObject("CSR_Watching");
                UnityEngine.Object.DontDestroyOnLoad(_band);
                var canvas = _band.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 31990;
                var scaler = _band.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                var band = ModOffer.Box("Band", _band.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                    new Vector2(0f, 36f), new Vector2(0f, 72f));
                var bg = band.gameObject.AddComponent<Image>();
                bg.color = new Color(0.05f, 0.06f, 0.12f, 0.85f);
                bg.raycastTarget = false;
                ModOffer.Label(band, Text(WatchingText), Skin.WindowFont(), 32, Vector2.zero, new Vector2(1200f, 64f));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] band: " + e.Message); HideBand(); }
        }

        static void HideBand()
        {
            if (_band != null) UnityEngine.Object.Destroy(_band);
            _band = null;
        }

        static string Text(string[] t)
        {
            int lang = 1;
            try { lang = Math.Max(0, Math.Min(t.Length - 1, (int)TextManager.Instance.GetLangType())); } catch { }
            return t[lang];
        }

        // Game language order: Japanese, English, French, Italian, German, Spanish, Portuguese, Russian, Korean,
        // Simplified Chinese, Traditional Chinese.
        static readonly string[] WatchingText =
        {
            "観戦中", "Watching the match", "Vous regardez la partie", "Stai guardando la partita", "Du schaust dem Spiel zu",
            "Estás viendo la partida", "Você está assistindo à partida", "Вы смотрите партию", "관전 중", "正在观战", "正在觀戰",
        };

        // the opening banner's line under the seat's name (the game's "ctg_name_gamestartAssignedAI_sherlock")
        const string AssignedLine = "ctg_name_gamestartAssignedAI_sherlock";
        static readonly string[] WatchingSherlockText =
        {
            "あなたはSherlockを観戦しています。", "You are watching Sherlock.", "Vous regardez Sherlock.",
            "Stai guardando Sherlock.", "Du schaust Sherlock zu.", "Estás viendo a Sherlock.", "Você está assistindo Sherlock.",
            "Вы наблюдаете за Sherlock.", "당신은 Sherlock을 관전 중입니다.", "您正在观战Sherlock。", "您正在觀戰Sherlock。",
        };

        static void AfterLangText(ref string __0, ref string __result)
        {
            if (Watching && __0 == AssignedLine) __result = Text(WatchingSherlockText);
            else if (_ended)
                switch (__0)
                {
                    // the Rematch window after watching
                    case "ctg_system_dialog_rematch_title": __result = Text(EndTitle); break;
                    case "ctg_system_dialog_rematch_textBody": __result = Text(LeaveBody); break;
                    case "ctg_system_button_text_rematch":
                        string home = "ctg_system_goTo_HomeScreen";          // the game's "To Home Screen"
                        try { __result = TextManager.Instance.GetLangText(ref home); } catch { }
                        break;
                }
        }

        static OutGameRematchPopup _noBack;     // the Rematch window whose Quit is hidden

        /// <summary>After watching, the Rematch window's Quit is hidden: its other button goes home too.</summary>
        static void AfterRematchWindow(OutGameRematchPopup __instance)
        {
            try
            {
                if (__instance?.BackButton == null) return;
                if (_ended)
                {
                    __instance.BackButton.gameObject.SetActive(false);
                    _noBack = __instance;
                }
                else if (_noBack == __instance)
                {
                    __instance.BackButton.gameObject.SetActive(true);
                    _noBack = null;
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Watch] rematch window: " + e.Message); }
        }

        static readonly string[] EndTitle =
        {
            "対戦終了", "Match Over", "Partie terminée", "Partita terminata", "Spiel beendet", "Partida terminada",
            "Partida encerrada", "Партия окончена", "대전 종료", "对战结束", "對戰結束",
        };

        static readonly string[] LeaveText =
        {
            "退出する", "Leave", "Quitter", "Esci", "Verlassen", "Salir", "Sair", "Выйти", "나가기", "离开", "離開",
        };

        static readonly string[] LeaveBody =
        {
            "観戦をやめてホーム画面に戻ります。",
            "Stop watching and go back to the home screen.",
            "Arrêter de regarder et revenir à l'écran d'accueil.",
            "Smetti di guardare e torna alla schermata principale.",
            "Nicht mehr zuschauen und zum Startbildschirm zurückkehren.",
            "Dejar de ver la partida y volver a la pantalla de inicio.",
            "Parar de assistir e voltar à tela inicial.",
            "Перестать смотреть и вернуться на главный экран.",
            "관전을 그만두고 홈 화면으로 돌아갑니다.",
            "停止观战并返回主界面。",
            "停止觀戰並返回主畫面。",
        };
    }
}
