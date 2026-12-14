// CRIMESIGHT Revival - the waiting room's Room Info and Match Settings panels.
//
// The Room Info and Match Settings panels only show the original game's settings. Revival adds:
// - "· Async match" after Public/Private in an async room (the server's "csr_async" room variable).
// - Max. Turns and Reveal Partner in Match Settings: the Stage tile gets narrower and two copies of the game's icon
//   tiles (Time Limit's) go next to it, with the setting's name in the green block instead of an icon.
using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

using Dict = Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object>;

namespace CrimeSightRevival.Mods
{
    static class RoomInfo
    {
        static bool _async;                             // the room you're in is async
        static OutGameRoomWaitingMenuVer2 _menu;
        static OutGameRoomWaitingMenuVer2 _built;       // the waiting room our tiles are in
        static TextMeshProUGUI _turnsTitle, _turnsValue, _partnerTitle, _partnerValue;

        public static void Init(Harmony h)
        {
            try
            {
                h.Patch(AccessTools.Method(typeof(NetworkManager), nameof(NetworkManager.UpdateCurrentRoomVariables)),
                    postfix: new HarmonyMethod(typeof(RoomInfo), nameof(AfterRoomVars)));
                h.Patch(AccessTools.Method(typeof(OutGameRoomWaitingMenuVer2), "RefreshRoomInfoUI"),
                    postfix: new HarmonyMethod(typeof(RoomInfo), nameof(AfterRoomInfo)));
            }
            catch (Exception e) { Plugin.L.LogWarning("[RoomInfo] " + e.Message); }
        }

        static void AfterRoomVars(Dict __0)
        {
            try
            {
                // a boxed bool's ToString() says "True" even for false here: unbox it
                _async = __0 != null && __0.ContainsKey("csr_async") && __0["csr_async"] != null && __0["csr_async"].Unbox<bool>();
            }
            catch (Exception e) { Plugin.L.LogWarning("[RoomInfo] room variables: " + e.Message); }
            Refresh();
        }

        static void AfterRoomInfo(OutGameRoomWaitingMenuVer2 __instance)
        {
            _menu = __instance;
            Refresh();
        }

        /// <summary>Shows the room's current values (also when the server sends Reveal Partner).</summary>
        internal static void Refresh()
        {
            if (_menu == null) return;
            try
            {
                ShowAsync();
                ShowRow();
            }
            catch (Exception e) { Plugin.L.LogWarning("[RoomInfo] " + e.Message); }
        }

        /// <summary>"Public" -> "Public · Async match" (and back if the room isn't async).</summary>
        static void ShowAsync()
        {
            var t = _menu.RoomPublicityStatusTMP;
            if (t == null) return;
            string suffix = " · " + AsyncMatch.Text(AsyncMatch.Toggle_), text = t.text ?? "";
            if (text.EndsWith(suffix)) text = text.Substring(0, text.Length - suffix.Length);
            t.text = _async ? text + suffix : text;
        }

        static void ShowRow()
        {
            if (_built != _menu) MakeTiles();
            if (_turnsTitle == null || _partnerTitle == null) return;     // not built (already said why)
            int turns = 0;
            try { turns = NetworkManager.Instance?.GetCurrentRoom()?.MaxTurn ?? 0; } catch { }
            _turnsTitle.text = AsyncMatch.GameText("ctg_outgame_gameSettings_maxTurn");
            _turnsValue.text = turns > 0 ? turns.ToString() : "";
            _partnerTitle.text = Short(AsyncMatch.Text(PartnerSetting.Title));
            _partnerValue.text = AsyncMatch.GameText(PartnerIcon.RoomValue ? "ctg_system_radioButton_On" : "ctg_system_radioButton_Off");
        }

        /// <summary>"Reveal Partner (Detective Team)" -> "Reveal Partner": the tile has room for the name only.</summary>
        static string Short(string t)
        {
            int i = t.IndexOfAny(new[] { '(', '（' });
            return i > 0 ? t.Substring(0, i).Trim() : t;
        }

        /// <summary>Narrows the Stage tile and puts two copies of the Time Limit tile next to it.</summary>
        static bool MakeTiles()
        {
            _built = _menu;
            _turnsTitle = _partnerTitle = null;
            var time = _menu.TimeLimitTMP?.transform?.parent?.GetComponent<RectTransform>();      // List1/TimeLimt
            var stage = _menu.StageNameTitleTMP?.transform?.parent?.GetComponent<RectTransform>(); // GameObject/StageSelect
            var stageRow = stage?.parent?.GetComponent<RectTransform>();
            var icons = time?.parent?.GetComponent<RectTransform>();                             // List1: the 5 icon tiles
            if (time == null || stageRow == null || icons == null || icons.childCount < 5)
            {
                Plugin.L.LogWarning("[RoomInfo] the Match Settings tiles weren't found: no turns or Reveal Partner shown");
                return false;
            }
            // line up with the icon tiles exactly: Stage ends where the 3rd ends, ours sit over the 4th and 5th
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(icons);
            var below = new RectTransform[3];
            for (int i = 0; i < 3; i++) below[i] = icons.GetChild(2 + i).GetComponent<RectTransform>();
            float h = stage.rect.height;
            stage.sizeDelta += new Vector2(Edge(below[0], stageRow, 2) - Edge(stage, stageRow, 2), 0f);
            (_turnsTitle, _turnsValue) = Tile(time, stageRow, below[1], h);
            (_partnerTitle, _partnerValue) = Tile(time, stageRow, below[2], h);
            if (_turnsTitle != null && _partnerTitle != null) return true;
            Plugin.L.LogWarning("[RoomInfo] the Time Limit tile has changed: no turns or Reveal Partner shown");
            return false;
        }

        /// <summary>x of a tile's left (corner 0) or right (corner 2) edge, in the stage row's space.</summary>
        static float Edge(RectTransform r, RectTransform space, int corner)
        {
            var c = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
            r.GetWorldCorners(c);
            return space.InverseTransformPoint(c[corner]).x;
        }

        static (TextMeshProUGUI, TextMeshProUGUI) Tile(RectTransform model, RectTransform parent, RectTransform over, float h)
        {
            float left = Edge(over, parent, 0), w = Edge(over, parent, 2) - left;
            float x = left - parent.rect.xMin;
            var go = UnityEngine.Object.Instantiate(model.gameObject, parent);
            go.name = "CsrRoomInfoTile";
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, 0);
            rt.sizeDelta = new Vector2(w, h);
            var icon = go.transform.Find("Image");
            var title = go.transform.Find("RoomListFrameTitle")?.GetComponent<TextMeshProUGUI>();
            var value = go.transform.Find("RoomListFrameDetailText")?.GetComponent<TextMeshProUGUI>();
            if (icon == null || title == null || value == null) return (null, null);
            // the name goes where the icon was, in white like the Stage tile's
            icon.gameObject.SetActive(false);
            var irt = icon.GetComponent<RectTransform>();
            var trt = title.rectTransform;
            trt.anchorMin = trt.anchorMax = irt.anchorMin;
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = irt.anchoredPosition;
            trt.sizeDelta = new Vector2(irt.anchoredPosition.x * 2 - 8, h - 8);
            title.enableAutoSizing = true;
            title.fontSizeMin = 12;
            title.fontSizeMax = _menu.StageNameTitleTMP.fontSize;
            title.alignment = TextAlignmentOptions.Center;
            title.enableWordWrapping = true;
            title.color = _menu.StageNameTitleTMP.color;
            title.gameObject.SetActive(true);
            return (title, value);
        }
    }
}
