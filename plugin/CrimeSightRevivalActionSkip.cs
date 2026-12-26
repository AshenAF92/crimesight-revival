// CRIMESIGHT Revival - "Skip Action" from the start of every action phase.
//
// The button skips what is left of the action phase, for every character. The game only shows it once the phase has
// lasted 70 seconds, or when everyone else in the room has finished watching. Here the game's own timer starts already
// run out, so the game shows the button at once, and hides it after a click or at the end of the phase, as always.
// The tutorial, which explains things while the characters act, keeps the original wait, and so does watching a match,
// where the button is hidden.
using System;
using HarmonyLib;

namespace CrimeSightRevival.Mods
{
    static class ActionSkip
    {
        const float Wait = 71f;         // just over the game's wait (GameManager.ACTION_PHASE_SKIP_TIME, 70 s)

        public static void Init(Harmony h)
        {
            try
            {
                var m = AccessTools.DeclaredMethod(typeof(GameManager), "RunActionPhase");
                if (m == null) { Plugin.L.LogWarning("[ActionSkip] GameManager.RunActionPhase does not exist"); return; }
                h.Patch(m, postfix: new HarmonyMethod(typeof(ActionSkip).GetMethod(nameof(AfterRun),
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
            }
            catch (Exception e) { Plugin.L.LogWarning("[ActionSkip] " + e.Message); }
        }

        static void AfterRun(GameManager __instance)
        {
            try
            {
                if (TutorialManager.IsTutorial() || Watch.Watching) return;
                __instance.actionPhaseStartTime -= Wait;
            }
            catch (Exception e) { Plugin.L.LogWarning("[ActionSkip] " + e.Message); }
        }
    }
}
