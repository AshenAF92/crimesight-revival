// CRIMESIGHT Revival - "back" (Esc, right click, the gamepad's B) for every window Revival adds.
//
// The game's menus take Esc and right click as their own "back" (KeySettingManager "Cancel", "CancelClick",
// "RightClick"). Our windows sit on top of those menus, so without this the same press would also take the menu
// behind them back (close the Play menu, leave the room screen...). Here, in one place:
//   - Windows lists our windows from the topmost to the bottom one, each with "is it open" and "go back".
//   - Esc or right click (and the gamepad's B, from CrimeSightRevivalPadUi.cs) goes back in the topmost open one.
//   - While any of them is open, and until the press that closed one is let go, the game's input manager answers
//     "not pressed" for those keys (and the stamp wheel's, also on right click), so nothing behind them moves.
// Also here: letting go of right click after turning the camera with it in a match doesn't open the stamp wheel (the
// game only notices quick turns: a slow or short one opened it).
// A new window only needs its line in Windows. Questions (yes / no) take "back" as no, as B already did.

using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class BackInput
    {
        struct Window
        {
            public string name;
            public Func<bool> open;
            public Action back;
            public Window(string n, Func<bool> o, Action b) { name = n; open = o; back = b; }
        }

        // from the topmost to the bottom one (the same order as the gamepad's, PadUi.Contexts)
        static readonly Window[] Windows =
        {
            new Window("surrender vote", () => Team.VoteOpen, () => Team.PadAnswer(false)),
            new Window("rejoin", () => Rejoin.Asking, () => Rejoin.PadAnswer(false)),
            new Window("forfeit async match", () => AsyncMatch.Asking, () => AsyncMatch.PadAnswer(false)),
            new Window("room's mods", () => JoinMods.IsOpen, () => JoinMods.PadAnswer(false)),
            new Window("AI difficulty", () => AiPicker.IsOpen, AiPicker.PadCancel),
            new Window("replays", () => Replays.IsOpen, Replays.CancelList),
            new Window("character selector", () => RosterUi.IsOpen, RosterUi.PadClose),
            new Window("revival credits", () => RevivalCredits.IsOpen, RevivalCredits.Close),
        };

        static bool _held;          // the press that went back is still down
        static float _until;        // and a moment after it (a gamepad button, a press read late)

        public static void Init(Harmony h)
        {
            foreach (var key in new[] { "IsDown", "IsUp", "IsStatus" })
            {
                try
                {
                    h.Patch(AccessTools.DeclaredMethod(typeof(KeySettingManager), key), postfix: new HarmonyMethod(typeof(BackInput).GetMethod(
                        nameof(AfterKey), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
                }
                catch (Exception e) { Plugin.L.LogWarning("[Back] KeySettingManager." + key + ": " + e.Message); }
            }
        }

        static int Top()
        {
            for (int i = 0; i < Windows.Length; i++)
            {
                try { if (Windows[i].open()) return i; } catch { }
            }
            return -1;
        }

        /// <summary>Every frame, before the windows' own: Esc or right click goes back in the topmost one.</summary>
        public static void Frame()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) Press();
            TrackTurn();
        }

        /// <summary>"Back" in the topmost open window (also the gamepad's B).</summary>
        internal static void Press()
        {
            int i = Top();
            if (i < 0) return;
            _held = true;
            _until = Time.unscaledTime + 0.3f;
            try { Windows[i].back(); }
            catch (Exception e) { Plugin.L.LogWarning("[Back] " + Windows[i].name + ": " + e.Message); }
        }

        /// <summary>The menus behind don't get "back" now.</summary>
        internal static bool Hushed()
        {
            if (Time.unscaledTime < _until || Top() >= 0) return true;
            if (_held && (Input.GetMouseButton(1) || Input.GetMouseButtonUp(1) || Input.GetKey(KeyCode.Escape) || Input.GetKeyUp(KeyCode.Escape)))
                return true;
            _held = false;
            return false;
        }

        static Vector3 _pressedAt;

        /// <summary>Right click held and the mouse moved: the camera is being turned. The game's own mark for it is set, with
        /// which it skips the wheel on letting go (and clears it); a new press starts without it.</summary>
        static void TrackTurn()
        {
            bool down = Input.GetMouseButtonDown(1);
            if (down) _pressedAt = Input.mousePosition;
            else if (!Input.GetMouseButton(1) || (Input.mousePosition - _pressedAt).magnitude <= Screen.height * 0.01f) return;
            if (!LiveMods.InGame()) return;
            var pings = PingManager.Instance;
            if (pings != null) pings.isDragStage = !down;
        }

        // the game's keys that Esc or right click are: "back", and in the room right click also opens the stamp wheel
        static readonly HashSet<string> Back = new() { "Cancel", "CancelClick", "RightClick", "PingStampMenu" };

        static void AfterKey(ref bool __result, ref string id)
        {
            if (__result && Back.Contains(id) && Hushed()) __result = false;
        }
    }
}
