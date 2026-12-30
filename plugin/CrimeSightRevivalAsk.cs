// CRIMESIGHT Revival - a question with Yes and No over the game: going back to a match, a room's mods, forfeiting from
// the room list. A copy of the game's window (GameWindow), or where it isn't loaded a plain one with its look (Skin).
using System;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    sealed class AskWindow
    {
        GameObject _root;
        GameWindow _gw;
        RectTransform _yes, _no;
        Image _yesImg, _noImg;
        Color _yesBase, _noBase;

        /// <summary>It is on screen (w can be null).</summary>
        internal static bool IsOpen(AskWindow w) => w != null && w._root != null;

        /// <summary>yes, no: the buttons' texts (null: without that button). forfeit: Yes is red, as in the game's own Forfeit
        /// question, not amber. keep: it stays when the game changes scene. fit: made as big as a long text needs. Null
        /// if it can't be shown.</summary>
        internal static AskWindow Open(string name, string title, string body, string yes, string no,
                                       bool forfeit = false, bool keep = true, bool fit = false)
        {
            var w = new AskWindow();
            UiParts.Sfx(AudioManager.PlayOutGameWindowOpen);
            try
            {
                w._root = new GameObject(name);
                if (keep) UnityEngine.Object.DontDestroyOnLoad(w._root);
                UiParts.Layer(w._root, 32000, true);     // blocks clicks to the game while it is open
                UiParts.Dim(w._root.transform);
                w._gw = GameWindow.Create(w._root.transform);
                if (w._gw != null) w.Copied(title, body, yes, no, forfeit, fit);
                else w.Plain(Skin.Get(), title, body, yes, no);
                if (w._yes != null) UiParts.HoverSound(w._yes.gameObject, () => true);
                if (w._no != null) UiParts.HoverSound(w._no.gameObject, () => true);
                return w;
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("[Windows] " + name + ": " + e.Message);
                w.Close(false);
                return null;
            }
        }

        void Copied(string title, string body, string yes, string no, bool forfeit, bool fit)
        {
            _gw.SetText(_gw.Title, title);
            _gw.SetText(_gw.Body, body);
            if (fit) UiParts.FitText(_gw, body);
            int n = (yes != null ? 1 : 0) + (no != null ? 1 : 0);
            if (yes != null) _gw.AddBottomButton(yes, forfeit, 0, n, forfeit ? null : GameWindow.Amber, out _yes, out _);
            if (no != null) _gw.AddBottomButton(no, false, n - 1, n, null, out _no, out _);
            PopupAnim.Open(_root, _gw, PopupAnim.Kind.Small);     // comes in as Leave Room
        }

        void Plain(Skin sk, string title, string body, string yes, string no)
        {
            var panel = sk.MakePanel(_root.transform, new Vector2(860, 440)).transform;
            sk.MakeText(panel, title, 38, new Vector2(0, 160), new Vector2(780, 60), true);
            sk.MakeText(panel, body, 26, new Vector2(0, 30), new Vector2(780, 180), false);
            var size = new Vector2(236, 64);
            float x = yes != null && no != null ? 140 : 0;
            if (yes != null) { _yesImg = sk.MakeButton(panel, yes, true, new Vector2(-x, -155), size, 26, out _yes, out _); _yesBase = _yesImg.color; }
            if (no != null) { _noImg = sk.MakeButton(panel, no, false, new Vector2(x, -155), size, 26, out _no, out _); _noBase = _noImg.color; }
        }

        /// <summary>The plain one, for the vote in a match (Team): the room's look isn't loaded there.</summary>
        internal static AskWindow OpenPlain(string name, string title, string body, string yes, string no)
        {
            var w = new AskWindow { _root = new GameObject(name) };
            try
            {
                UiParts.Layer(w._root, 32000, true);
                UiParts.Dim(w._root.transform);
                w.Plain(new Skin { Font = Skin.WindowFont() }, title, body, yes, no);
                return w;
            }
            catch { w.Close(false); throw; }
        }

        /// <summary>Another text in the same window.</summary>
        internal void SetText(string title, string body)
        {
            if (_gw == null) return;
            _gw.SetText(_gw.Title, title);
            _gw.SetText(_gw.Body, body);
            UiParts.FitText(_gw, body);
        }

        internal bool HasYes => _yes != null;
        internal bool HasNo => _no != null;

        /// <summary>Every frame: the button just clicked (true: Yes), or null.</summary>
        internal bool? Clicked()
        {
            _gw?.KeepTexts();
            if (Pad.Active && _yes != null) Pad.Beside(_yes, "start");      // the gamepad's button (B, back, has no icon)
            Vector2 mouse = Input.mousePosition;
            bool overYes = UiParts.Over(_yes, mouse), overNo = UiParts.Over(_no, mouse);
            if (_yesImg != null) _yesImg.color = overYes ? Skin.Hover(_yesBase) : _yesBase;
            if (_noImg != null) _noImg.color = overNo ? Skin.Hover(_noBase) : _noBase;
            if (!Input.GetMouseButtonDown(0)) return null;
            return overYes ? true : overNo ? false : null;
        }

        /// <summary>animate: it goes as Leave Room (when answered).</summary>
        internal void Close(bool animate)
        {
            if (_root != null)
            {
                if (animate) PopupAnim.Close(_root, _gw, PopupAnim.Kind.Small);
                else UnityEngine.Object.Destroy(_root);
            }
            _root = null; _gw = null; _yes = _no = null; _yesImg = _noImg = null;
        }
    }
}
