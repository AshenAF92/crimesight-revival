// CRIMESIGHT Revival - "Max turns" in the room settings.
//
// The game comes with the setting already made (slider from 6 to 15 turns, with its text in every language), but it
// hides it when opening the room settings window, and when pressing "Apply" it doesn't send it. Here it is
// shown again, it starts at the room's value and the choice is added to the settings sent (max_turn).
// The Revival server already stores it and hands it out to everyone. The range is 1 to 99 turns (the original was 6 to
// 15).
//
// A new room starts with the game's 10 turns: the turns chosen in another room's window aren't sent with its creation.
//
// Time per turn: the game allowed 10 to 999 seconds in private rooms and 60 to 180 in public ones.
// Now it is always 10 to 999, the private rooms' range, in every room.
using System;
using HarmonyLib;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class Turns
    {
        public static void Init(Harmony h)
        {
            try
            {
                var m = AccessTools.Method(typeof(OutGameRoomPopupRoomSetting), "Start");
                if (m == null) { Plugin.L.LogWarning("[Turns] cannot find the settings window"); return; }
                h.Patch(m, postfix: Hm(nameof(AfterStart)));
                h.Patch(AccessTools.Method(typeof(OutGameRoomPopupRoomSetting), "OnTurnSliderValueChanged"), postfix: Hm(nameof(AfterSlider)));
                h.Patch(AccessTools.Method(typeof(OutGameRoomPopupRoomSetting), "SetText"), postfix: Hm(nameof(AfterText)));
                h.Patch(AccessTools.Method(typeof(RoomSettings), nameof(RoomSettings.GetParam)), postfix: Hm(nameof(AfterGetParam)));
                h.Patch(AccessTools.Method(typeof(NetworkManager), nameof(NetworkManager.CreateRoom),
                    new[] { typeof(Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object>), typeof(Il2CppSystem.Action),
                            typeof(Il2CppSystem.Action<string, NetworkManager.ErrorCode>) }), prefix: Hm(nameof(BeforeCreateRoom)));
                var init = AccessTools.Method(typeof(OutGameRoomPopupRoomSetting), "InitializeSettingValue");
                if (init != null) h.Patch(init, prefix: Hm(nameof(BeforeInit)), postfix: Hm(nameof(AfterInit)));
                else Plugin.L.LogWarning("[Turns] cannot find the time setting");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Turns] " + e.Message); }
        }

        static HarmonyMethod Hm(string n) => new HarmonyMethod(typeof(Turns).GetMethod(n,
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));

        const int MIN = 1, MAX = 99;
        const int MIN_SEC = 10, MAX_SEC = 999;

        // the game picks the seconds range depending on whether the room is private or public: both become 10-999
        static void BeforeInit(OutGameRoomPopupRoomSetting __instance)
        {
            try
            {
                __instance.MIN_SECONDS = MIN_SEC; __instance.MAX_SECONDS = MAX_SEC;
                __instance.MIN_SECOND_PUBLIC = MIN_SEC; __instance.MAX_SECOND_PUBLIC = MAX_SEC;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Turns] time: " + e.Message); }
        }

        static void AfterInit(OutGameRoomPopupRoomSetting __instance)
        {
            try
            {
                __instance.roomMinSeconds = MIN_SEC; __instance.roomMaxSeconds = MAX_SEC;
                var sl = __instance.SecondsSlider;
                if (sl != null)
                {
                    sl.minValue = MIN_SEC; sl.maxValue = MAX_SEC;
                    int v = Mathf.Clamp(Mathf.RoundToInt(sl.value), MIN_SEC, MAX_SEC);
                    sl.value = v;
                    if (__instance.SecondsInputField != null)
                    {
                        __instance.SecondsInputField.characterLimit = 3;
                        __instance.SecondsInputField.text = v.ToString();
                    }
                }
                __instance.SetText();   // "10 - 999 second(s)"
                if (!_timeLogged) { _timeLogged = true; Plugin.L.LogInfo("[Turns] time per turn: 10-999 s"); }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Turns] time: " + e.Message); }
        }
        static bool _timeLogged;
        static int _chosen;          // turns chosen in the window (0 = not touched)
        static OutGameRoomPopupRoomSetting _win;   // the settings window open

        // Typing the turns in the box: the game never wired that box (the setting was hidden),
        // so the number is passed to the slider, as if it had been moved (and "Apply" is enabled).
        static void TypedTurns(OutGameRoomPopupRoomSetting win, string text)
        {
            try
            {
                if (win == null || win.TurnSlider == null || win.TurnInputField == null) return;
                int now = Mathf.RoundToInt(win.TurnSlider.value);
                if (!int.TryParse((text ?? "").Trim(), out int v))
                {
                    win.TurnInputField.text = now.ToString();     // not a number: the slider's is left
                    return;
                }
                v = Mathf.Clamp(v, MIN, MAX);
                win.TurnInputField.text = v.ToString();
                if (v != now) win.TurnSlider.value = v;           // notifies the slider -> AfterSlider
                else AfterSlider(win, v);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Turns] field: " + e.Message); }
        }

        // What the box says when pressing "Apply" (in case it is pressed without leaving it)
        static void ReadTypedTurns()
        {
            try
            {
                var win = _win;
                if (win == null || win.TurnInputField == null || !win.gameObject.activeInHierarchy) return;
                if (int.TryParse((win.TurnInputField.text ?? "").Trim(), out int v)) _chosen = Mathf.Clamp(v, MIN, MAX);
            }
            catch { }
        }

        // the game never got to enable "Apply" when moving this slider (the setting was hidden):
        // it is enabled here when the chosen turns aren't the ones the room already has
        static void AfterSlider(OutGameRoomPopupRoomSetting __instance, float value)
        {
            _chosen = Mathf.RoundToInt(value);
            try
            {
                int now = NetworkManager.Instance?.currentRoom?.MaxTurn ?? 0;
                if (__instance != null && _chosen != now) __instance.SetApplyButtonEnable(true);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Turns] apply: " + e.Message); }
        }

        static void AfterGetParam(RoomSettings __instance, Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object> __result)
        {
            try
            {
                ReadTypedTurns();
                if (_chosen <= 0 || __result == null) return;
                var boxed = new Il2CppSystem.Int32 { m_value = _chosen }.BoxIl2CppObject();
                if (__result.ContainsKey("max_turn")) __result["max_turn"] = boxed;
                else __result.Add("max_turn", boxed);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Turns] " + e.Message); }
        }

        /// <summary>A new room: the turns chosen in an earlier room's window stay with that room.</summary>
        static void BeforeCreateRoom(Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object> __0)
        {
            _chosen = 0;
            try { __0?.Remove("max_turn"); } catch (Exception e) { Plugin.L.LogWarning("[Turns] new room: " + e.Message); }
        }

        /// <summary>The Max. Turns row goes right under Time Limit (the game has it after action speed) and looks like
        /// it: the list stacks its rows itself (VerticalLayoutGroup), so only the order changes; the slider, number box
        /// and range text get Time Limit's sizes (the game's slider is shorter).</summary>
        static void LikeTimeLimit(OutGameRoomPopupRoomSetting w)
        {
            try
            {
                Transform turns = w.TurnTitleTMP?.transform, time = w.TimeLimitTitleTMP?.transform;
                while (turns != null && time != null && turns.parent != null && !time.IsChildOf(turns.parent)) turns = turns.parent;
                while (time != null && turns != null && time.parent != turns.parent) time = time.parent;
                if (turns == null || time == null || turns.parent == null || turns.parent.GetComponent<UnityEngine.UI.VerticalLayoutGroup>() == null)
                {
                    Plugin.L.LogWarning("[Turns] the Max. Turns row wasn't moved: the list isn't as expected");
                    return;
                }
                int to = time.GetSiblingIndex() + 1;
                if (turns.GetSiblingIndex() > to) turns.SetSiblingIndex(to);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Turns] moving the row: " + e.Message); }
            // the slider, the number box and the range text as long and as placed as Time Limit's
            try
            {
                Component[] from = { w.SecondsSlider, w.SecondsInputField, w.SecondsAdditionalTMP };
                Component[] to = { w.TurnSlider, w.TurnInputField, w.TurnAdditionalTMP };
                if (Array.Exists(from, c => c == null) || Array.Exists(to, c => c == null)) return;
                var setFrom = from[0].transform.parent;
                var setTo = to[0].transform.parent;
                Copy(setFrom, setTo);
                for (int i = 0; i < from.Length; i++) Copy(from[i].transform, to[i].transform);
                CopyInside(from[0].transform, to[0].transform);     // the slider's bar, fill and handle area
                if (setTo.GetComponent<UnityEngine.UI.HorizontalOrVerticalLayoutGroup>() is var lt && lt != null &&
                    setFrom.GetComponent<UnityEngine.UI.HorizontalOrVerticalLayoutGroup>() is var lf && lf != null)
                {
                    lt.spacing = lf.spacing;
                    lt.padding = lf.padding;
                    lt.childAlignment = lf.childAlignment;          // the slider in the middle, not at the top
                }
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(setTo.GetComponent<RectTransform>());
                var slider = w.TurnSlider;
                float v = slider.value;                             // the fill and the handle back where the value is
                slider.SetValueWithoutNotify(slider.minValue == v ? slider.maxValue : slider.minValue);
                slider.SetValueWithoutNotify(v);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Turns] row length: " + e.Message); }
        }

        /// <summary>The window set its texts and their fonts: the game gives the Max. Turns title the thin one, so it gets
        /// Time Limit's (bold, like every other title).</summary>
        static void AfterText(OutGameRoomPopupRoomSetting __instance)
        {
            try
            {
                var title = __instance.TurnTitleTMP;
                var like = __instance.TimeLimitTitleTMP;
                if (title == null || like == null) return;
                title.font = like.font;
                title.fontSharedMaterial = like.fontSharedMaterial;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Turns] title: " + e.Message); }
        }

        /// <summary>The pieces inside, matched by their order (the two sliders are built alike). The slider moves the
        /// fill and the handle itself when its size changes.</summary>
        static void CopyInside(Transform from, Transform to)
        {
            if (from.childCount != to.childCount) return;
            for (int i = 0; i < from.childCount; i++)
            {
                var a = from.GetChild(i).GetComponent<RectTransform>();
                var b = to.GetChild(i).GetComponent<RectTransform>();
                if (a == null || b == null) continue;
                b.anchorMin = a.anchorMin; b.anchorMax = a.anchorMax; b.pivot = a.pivot;
                b.sizeDelta = a.sizeDelta; b.anchoredPosition = a.anchoredPosition;
                CopyInside(a, b);
            }
        }

        /// <summary>One piece of the Max. Turns row gets the size and place of its Time Limit twin.</summary>
        static void Copy(Transform from, Transform to)
        {
            var a = from.GetComponent<RectTransform>();
            var b = to.GetComponent<RectTransform>();
            if (a == null || b == null) return;
            b.anchorMin = a.anchorMin; b.anchorMax = a.anchorMax; b.pivot = a.pivot;
            b.sizeDelta = a.sizeDelta; b.anchoredPosition = a.anchoredPosition;
            var ea = from.GetComponent<UnityEngine.UI.LayoutElement>();
            var eb = to.GetComponent<UnityEngine.UI.LayoutElement>();
            if (ea != null && eb != null)
            {
                eb.minWidth = ea.minWidth; eb.preferredWidth = ea.preferredWidth; eb.flexibleWidth = ea.flexibleWidth;
            }
        }

        static void AfterStart(OutGameRoomPopupRoomSetting __instance)
        {
            try
            {
                // range from 1 to 99 (the "1 - 99 turn(s)" text comes from these values)
                try
                {
                    __instance.MIN_TURN = MIN; __instance.MAX_TURN = MAX;
                    if (__instance.TurnSlider != null) { __instance.TurnSlider.minValue = MIN; __instance.TurnSlider.maxValue = MAX; }
                    if (__instance.TurnInputField != null)
                    {
                        __instance.TurnInputField.characterLimit = 2;
                        // numbers only, like the time box: the game sets its own filter (Val) on it
                        // when opening the window; the turns box uses the same
                        if (__instance.SecondsInputField != null)
                            __instance.TurnInputField.onValidateInput = __instance.SecondsInputField.onValidateInput;
                    }
                    __instance.SetText();
                }
                catch (Exception e) { Plugin.L.LogWarning("[Turns] range: " + e.Message); }
                LikeTimeLimit(__instance);
                // the turns box also works for typing them
                try
                {
                    _win = __instance;
                    var win = __instance;
                    if (__instance.TurnInputField != null)
                        __instance.TurnInputField.onEndEdit.AddListener(
                            Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction<string>>(
                                new Action<string>(t => TypedTurns(win, t))));
                }
                catch (Exception e) { Plugin.L.LogWarning("[Turns] field: " + e.Message); }
                // the slider starts at the turns the room has now
                try
                {
                    int now = NetworkManager.Instance?.currentRoom?.MaxTurn ?? 0;
                    if (now > 0 && __instance.TurnSlider != null)
                    {
                        __instance.TurnSlider.value = now;
                        _chosen = now;
                    }
                }
                catch { }
                var hidden = __instance.DontUseSettingList;
                if (hidden == null) return;
                int shown = 0;
                foreach (var c in new Component[] { __instance.TurnSlider, __instance.TurnInputField, __instance.TurnTitleTMP })
                {
                    for (var t = c != null ? c.transform : null; t != null; t = t.parent)
                    {
                        if (t == __instance.transform) break;
                        bool found = false;
                        for (int i = 0; i < hidden.Count; i++)
                            if (hidden[i] != null && hidden[i].Pointer == t.gameObject.Pointer) { found = true; break; }
                        if (found)
                        {
                            if (!t.gameObject.activeSelf) { t.gameObject.SetActive(true); shown++; }
                            break;
                        }
                    }
                }
                Plugin.L.LogInfo(shown > 0 ? "[Turns] turns setting visible" : "[Turns] the turns setting was not hidden");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Turns] " + e.Message); }
        }
    }
}
