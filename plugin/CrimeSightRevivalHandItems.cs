// CRIMESIGHT Revival - one item in the hand when a character finds something.
//
// Which item models a character holds is decided by an animation event, PairingConstraint("_Item_R,attach,<model>,..."):
// each name after "attach" is a model shown in the right hand. When a character finds an item, the game adds that item's
// name to the event of the search animation it is about to play (Character.AttachEvent). It writes into the shared
// animation itself and normally takes the name out again once the search is over; when the animation is cut short (seen
// when a match ended mid-animation) the name stays, and the next search with that animation adds another after it, so
// the hand showed several items at once (weapon, food, notes...), even in later matches. Here each event's original
// text is remembered the first time it is seen and put back right before the game adds a name, so only the item just
// found is shown.
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class HandItems
    {
        public static void Init(Harmony h)
        {
            try
            {
                var m = AccessTools.Method(typeof(Character), "AttachEvent");
                if (m == null) { Plugin.L.LogWarning("[HandItems] Character.AttachEvent not found"); return; }
                h.Patch(m, prefix: new HarmonyMethod(typeof(HandItems).GetMethod(nameof(BeforeAttachEvent),
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)) { priority = Priority.First });
            }
            catch (Exception e) { Plugin.L.LogWarning("[HandItems] " + e.Message); }
        }

        // animation clip -> the original text of each of its events, in order (several can share a time: storing a
        // weapon empties the hand and puts it on the hip at the same moment)
        static readonly Dictionary<int, string[]> _original = new();

        static void BeforeAttachEvent(ref AnimationClip __0)
        {
            try
            {
                var clip = __0;
                if (clip == null) return;
                var events = clip.events;
                if (!_original.TryGetValue(clip.GetInstanceID(), out var known) || known.Length != events.Length)
                {
                    // first time (or the clip changed): its own texts
                    known = new string[events.Length];
                    for (int i = 0; i < events.Length; i++) known[i] = events[i]?.stringParameter;
                    _original[clip.GetInstanceID()] = known;
                    return;
                }
                bool changed = false;
                for (int i = 0; i < events.Length; i++)
                {
                    var e = events[i];
                    if (e == null || e.functionName != "PairingConstraint" || e.stringParameter == known[i]) continue;
                    e.stringParameter = known[i];
                    changed = true;
                }
                if (!changed) return;
                clip.events = events;                               // the getter gives a copy: write it back
                Plugin.L.LogInfo("[HandItems] " + clip.name + ": earlier items taken out of the hand");
            }
            catch (Exception e) { Plugin.L.LogWarning("[HandItems] " + e.Message); }
        }
    }
}
