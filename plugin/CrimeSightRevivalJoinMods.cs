// CRIMESIGHT Revival - asking before joining a room with mods you don't have.
//
// Outside a room the game only has your own stamps, avatars and 3D models: each room's come with it. When you join a
// room (the room list, an invite, the room ID search, Quick Match: all go through NetworkManager.EnterRoom), the join
// waits here and the launcher (sessions._join_check) checks that room with the server. Nothing new: the game joins at
// once. Otherwise the launcher's question shows over the game: Yes downloads them (a window without buttons while it
// does) and then the game joins; No doesn't join. Before joining, the room's players also get yours (a window without
// buttons while the launcher waits for them).
// csr_live/join_on: the launcher checks (written for its session); join_check.json: the room the game wants to
// join (watch: to watch its match or go back to it, bringing nothing); join_reply.json: the
// launcher's word ("go", "ask", "wait" or "fail"); join_answer.json: Yes or No.
using System;
using System.IO;
using System.Text.Json;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static class JoinMods
    {
        class Reply
        {
            public string id { get; set; }
            public string state { get; set; }
            public string title { get; set; }
            public string body { get; set; }
            public string yes { get; set; }
            public string no { get; set; }
        }

        static string On => Path.Combine(LiveMods.LiveDir, "join_on");
        static string CheckFile => Path.Combine(LiveMods.LiveDir, "join_check.json");
        static string ReplyFile => Path.Combine(LiveMods.LiveDir, "join_reply.json");
        static string AnswerFile => Path.Combine(LiveMods.LiveDir, "join_answer.json");

        const float NoWord = 10f;           // seconds without the launcher's word: joined as without the check
        const float NoDownload = 600f;      // seconds after Download without the launcher's "go": the check gives up

        static string _room, _id, _cleared, _state, _body;
        static Action _join;                     // joins it again, once checked
        static Action _cancel;                   // tells the game the join failed (it was already "joining")
        static float _quietUntil;                // the game's error window for that failure isn't shown
        static float _since, _next;
        static GameObject _win;
        static GameWindow _gw;
        static RectTransform _yes, _no;

        internal static bool IsOpen => _win != null;

        /// <summary>From the game's NetworkManager.EnterRoom (Hooks.BeforeEnterRoom): true to join it now, false while
        /// the launcher checks its mods (join: joins it once they're here; cancel: the game's failure answer, so it
        /// stops waiting when you don't join).</summary>
        internal static bool Allow(string room, Action join, Action cancel, bool watch = false)
        {
            room = room?.Trim();
            if (string.IsNullOrEmpty(room)) return true;
            if (_cleared != null && _cleared == room) { _cleared = null; return true; }   // checked: joining it
            if (_id != null)                                     // already checking a room: this one doesn't go ahead
            {
                Plugin.L.LogInfo("[JoinMods] already checking room " + _room + ": not joining " + room);
                _quietUntil = Time.unscaledTime + 3f;
                try { cancel?.Invoke(); }
                catch (Exception e) { Plugin.L.LogWarning("[JoinMods] cancelling the join: " + e.Message); }
                return false;
            }
            if (!File.Exists(On)) return true;                   // no launcher session checking (e.g. hosting)
            _id = room + "-" + DateTime.UtcNow.Ticks;
            try
            {
                File.Delete(ReplyFile);
                File.Delete(AnswerFile);
                File.WriteAllText(CheckFile, JsonSerializer.Serialize(new { id = _id, room, watch }));
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("[JoinMods] could not ask the launcher: " + e.Message);
                _id = null;
                return true;
            }
            _room = room; _join = join; _cancel = cancel; _state = null; _since = Time.unscaledTime;
            Plugin.L.LogInfo("[JoinMods] checking the mods of room " + room);
            return false;
        }

        /// <summary>Watching a match, or going back to an async one of yours (the room list, Async.BeforeEnterFromList):
        /// its mods and custom stage are checked like a room you join (yours: without asking, you already
        /// said yes). True to go in now; false while the launcher checks (watch: goes in once it's done; declined: you
        /// stay on the list).</summary>
        internal static bool AllowWatch(string room, Action watch)
        {
            return Allow(room, () => { _cleared = null; watch(); }, null, true);
        }

        public static void Frame()
        {
            if (_win != null) Clicks();
            if (_id == null || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.2f;
            Reply r = null;
            try
            {
                if (File.Exists(ReplyFile)) r = JsonSerializer.Deserialize<Reply>(File.ReadAllText(ReplyFile));
            }
            catch { r = null; }
            if (r == null || r.id != _id)
            {
                if (_state == null && Time.unscaledTime - _since > NoWord)
                {
                    Plugin.L.LogWarning("[JoinMods] no word from the launcher: joining");
                    Go();
                }
                return;
            }
            if ((_state == "answered" || _state == "wait") && Time.unscaledTime - _since > NoDownload)
            {
                Plugin.L.LogWarning("[JoinMods] the download didn't finish: not joining");
                Finish();
                return;
            }
            if (r.state == _state)
            {
                // still waiting, for something else now (the download, then the room's players): the same window
                if (r.state == "wait" && r.body != _body && _gw != null)
                {
                    _body = r.body;
                    _gw.SetText(_gw.Title, r.title);
                    _gw.SetText(_gw.Body, r.body);
                    UiParts.FitText(_gw, r.body);
                }
                return;
            }
            if (_state == "answered" && r.state == "ask") return;    // the launcher hasn't read the answer yet
            _state = r.state;
            _body = r.body;
            if (r.state == "go") Go();
            else if (r.state == "ask") Show(r, true, true);
            else if (r.state == "wait") Show(r, false, false);
            else Show(r, false, true);                            // "fail": only the button that closes it
        }

        static void Go()
        {
            var join = _join;
            _cleared = _room;
            _cancel = null;
            Finish();
            try { join?.Invoke(); }
            catch (Exception e) { _cleared = null; Plugin.L.LogWarning("[JoinMods] joining: " + e.Message); }
        }

        /// <summary>The check is over (joined or not: then the game is told the join failed, without its error
        /// window, so it can join again).</summary>
        static void Finish(bool animate = false)
        {
            Hide(animate);
            try { File.Delete(CheckFile); } catch { }
            var cancel = _cancel;
            _id = null; _room = null; _join = null; _cancel = null; _state = null; _body = null;
            if (cancel == null) return;
            _quietUntil = Time.unscaledTime + 3f;
            try { cancel(); }
            catch (Exception e) { Plugin.L.LogWarning("[JoinMods] cancelling the join: " + e.Message); }
        }

        /// <summary>The game's error window right after a join you didn't go ahead with (AsyncMatch.BeforeErrorWindow):
        /// skipped.</summary>
        internal static bool SkipErrorWindow()
        {
            if (Time.unscaledTime >= _quietUntil) return false;
            _quietUntil = 0f;
            Plugin.L.LogInfo("[JoinMods] the game's error window skipped (not joining)");
            return true;
        }

        static void Answer(bool yes)
        {
            try { File.WriteAllText(AnswerFile, JsonSerializer.Serialize(new { id = _id, accept = yes })); }
            catch (Exception e) { Plugin.L.LogWarning("[JoinMods] could not save the answer: " + e.Message); }
            Plugin.L.LogInfo("[JoinMods] room's mods " + (yes ? "accepted" : "declined"));
            try { if (yes) AudioManager.PlayOutGameDecideClick(); else AudioManager.PlayOutGameCancel(); } catch { }
            if (!yes || _state != "ask") { Finish(true); return; }
            _state = "answered";                                 // the launcher's "wait", then "go"
            _since = Time.unscaledTime;                          // NoDownload counts from here
            Hide(true);
        }

        /// <summary>The gamepad (CrimeSightRevivalPadUi.cs) and Back (BackInput.cs): Start yes, B no.</summary>
        internal static void PadAnswer(bool yes)
        {
            if (_win == null || (yes ? _yes : _no) == null) return;
            Answer(yes);
        }

        static void Clicks()
        {
            if (Pad.Active && _yes != null) Pad.Beside(_yes, "start");
            Vector2 mouse = Input.mousePosition;
            bool overYes = _yes != null && RectTransformUtility.RectangleContainsScreenPoint(_yes, mouse, null);
            bool overNo = _no != null && RectTransformUtility.RectangleContainsScreenPoint(_no, mouse, null);
            _gw.KeepTexts();
            if (!Input.GetMouseButtonDown(0)) return;
            if (overYes) Answer(true);
            else if (overNo) Answer(false);
        }

        static void Show(Reply r, bool yes, bool no)
        {
            Hide();
            try { AudioManager.PlayOutGameWindowOpen(); } catch { }
            try
            {
                _win = new GameObject("CSR_JoinMods");
                UnityEngine.Object.DontDestroyOnLoad(_win);
                UiParts.Layer(_win, 32000, true);      // blocks clicks to the list while it is open
                UiParts.Dim(_win.transform);
                _gw = GameWindow.Create(_win.transform);
                if (_gw == null) throw new Exception("no game window to copy");
                _gw.SetText(_gw.Title, r.title);
                _gw.SetText(_gw.Body, r.body);
                UiParts.FitText(_gw, r.body);
                int n = (yes ? 1 : 0) + (no ? 1 : 0);
                if (yes) _gw.AddBottomButton(r.yes, false, 0, n, GameWindow.Amber, out _yes, out _);
                if (no) _gw.AddBottomButton(r.no, false, n - 1, n, null, out _no, out _);
                if (_yes != null) AsyncMatch.HoverSound(_yes.gameObject, () => true);
                if (_no != null) AsyncMatch.HoverSound(_no.gameObject, () => true);
                PopupAnim.Open(_win, _gw, PopupAnim.Kind.Small);     // comes in as Leave Room
                Plugin.L.LogInfo("[JoinMods] " + r.state + ": " + r.title);
            }
            catch (Exception e)
            {
                // without the window the room is joined as before this check: its mods then come by themselves
                Plugin.L.LogWarning("[JoinMods] could not show the question (" + e.Message + "): joining");
                Hide();
                if (r.state == "ask") Go();
                else if (r.state != "wait") Finish();
            }
        }

        /// <summary>animate: it goes as Leave Room (when answered).</summary>
        static void Hide(bool animate = false)
        {
            if (_win != null)
            {
                if (animate) PopupAnim.Close(_win, _gw, PopupAnim.Kind.Small);
                else UnityEngine.Object.Destroy(_win);
            }
            _win = null; _gw = null; _yes = _no = null;
        }
    }
}
