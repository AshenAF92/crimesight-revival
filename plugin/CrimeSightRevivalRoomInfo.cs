// CRIMESIGHT Revival - the waiting room's Room Info and Match Settings panels.
//
// The Room Info and Match Settings panels only show the original game's settings. Revival adds:
// - "· Async match" after Public/Private in an async room (the server's "csr_async" room variable).
// - Max. Turns and Reveal Partner in Match Settings, as copies of the Time Limit tile ("10 turns", "Off"), with Max.
//   Turns' icon from the Game Settings window and Reveal Partner's own (partner_icon.png: 64x64 shown at 60, like the
//   wild dog's icon). The tiles become two rows: Stage (narrower), Time Limit and Max. Turns; then fuse boxes, gas
//   leaks, wild dogs, action speed and Reveal Partner.
using System;
using HarmonyLib;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Dict = Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object>;

namespace CrimeSightRevival.Mods
{
    static class RoomInfo
    {
        static bool _async;                             // the room you're in is async
        static OutGameRoomWaitingMenuVer2 _menu;
        static OutGameRoomWaitingMenuVer2 _built;       // the waiting room our tiles are in
        static TextMeshProUGUI _turnsValue, _partnerValue;
        static Image _turnsIcon, _partnerIcon;
        static bool _iconsSet;

        public static void Init(Harmony h)
        {
            try
            {
                h.Patch(AccessTools.Method(typeof(NetworkManager), nameof(NetworkManager.UpdateCurrentRoomVariables)),
                    postfix: new HarmonyMethod(typeof(RoomInfo), nameof(AfterRoomVars)));
                h.Patch(AccessTools.Method(typeof(OutGameRoomWaitingMenuVer2), "RefreshRoomInfoUI"),
                    prefix: new HarmonyMethod(typeof(RoomInfo), nameof(BeforeRoomInfo)),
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

        // a custom stage's name is ready before the stage box is drawn
        static void BeforeRoomInfo()
        {
            try { StageLab.EnsureTexts(); } catch (Exception e) { Plugin.L.LogWarning("[RoomInfo] stage name: " + e.Message); }
        }

        static void AfterRoomInfo(OutGameRoomWaitingMenuVer2 __instance)
        {
            _menu = __instance;
            Refresh();
        }

        /// <summary>The room screen draws its info again (a stage name came after it was drawn).</summary>
        internal static void Redraw()
        {
            try
            {
                if (_menu == null || _menu.gameObject == null || !_menu.gameObject.activeInHierarchy) return;
                AccessTools.Method(typeof(OutGameRoomWaitingMenuVer2), "RefreshRoomInfoUI")?.Invoke(_menu, null);
                Plugin.L.LogInfo("[RoomInfo] redrawn: a stage name arrived");
            }
            catch (Exception e) { Plugin.L.LogWarning("[RoomInfo] redraw: " + e.Message); }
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
            if (_turnsValue == null || _partnerValue == null) return;     // not built (already said why)
            if (!_iconsSet) SetIcons();
            int turns = 0;
            try { turns = NetworkManager.Instance?.GetCurrentRoom()?.MaxTurn ?? 0; } catch { }
            _turnsValue.text = turns > 0 ? TurnsText(turns) : "";
            _partnerValue.text = AsyncMatch.GameText(PartnerIcon.RoomValue ? "ctg_system_radioButton_On" : "ctg_system_radioButton_Off");
        }

        // the game's own word for turns where it has one (Max. Turns: "Runden", "rodadas", "ходов")
        static readonly string[] TurnOne = { "ターン", "turn", "tour", "turno", "Runde", "turno", "rodada", "", "턴", "回合", "回合" };
        static readonly string[] TurnMany = { "ターン", "turns", "tours", "turni", "Runden", "turnos", "rodadas", "", "턴", "回合", "回合" };

        /// <summary>"1 turn", "10 turns", "10ターン" (no space in Japanese, Korean and Chinese).</summary>
        static string TurnsText(int n)
        {
            int lang = 1;
            try { lang = Math.Max(0, Math.Min(TurnOne.Length - 1, (int)TextManager.Instance.GetLangType())); } catch { }
            if (lang == 7)                                          // Russian: 1 ход, 2-4 хода, 5+ ходов (11-14: ходов)
                return n + " " + (n % 10 == 1 && n % 100 != 11 ? "ход" : n % 10 >= 2 && n % 10 <= 4 && (n % 100 < 12 || n % 100 > 14) ? "хода" : "ходов");
            string word = n == 1 ? TurnOne[lang] : TurnMany[lang];
            return lang == 0 || lang >= 8 ? n + word : n + " " + word;
        }

        /// <summary>Max. Turns' icon from its row in the Game Settings window (in the same scene, hidden until opened);
        /// Reveal Partner's own, at the size of the gas, wild dog and speed icons.</summary>
        static void SetIcons()
        {
            _iconsSet = true;
            try
            {
                Sprite turns = null;
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<OutGameRoomPopupRoomSetting>()))
                {
                    var row = Descendant(o?.TryCast<OutGameRoomPopupRoomSetting>()?.transform, "ListTitleMaxTurn");
                    turns = row?.Find("IndexBase/Icon")?.GetComponent<Image>()?.sprite;
                    if (turns != null) break;
                }
                if (turns == null) Plugin.L.LogWarning("[RoomInfo] no icon found for Max. Turns");
                else Use(_turnsIcon, turns);
                if (PartnerSetting.Icon is Sprite partner)
                {
                    Use(_partnerIcon, partner);
                    _partnerIcon.rectTransform.sizeDelta = new Vector2(60f, 60f);
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[RoomInfo] icons: " + e.Message); }
        }

        static void Use(Image img, Sprite sp)
        {
            img.sprite = sp;
            img.preserveAspect = true;
        }

        static Transform Descendant(Transform t, string name)
        {
            if (t == null) return null;
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
                if (Descendant(t.GetChild(i), name) is Transform hit) return hit;
            return null;
        }

        /// <summary>An image built into the DLL (plugin/*.png), as a sprite kept for good.</summary>
        internal static Sprite DllSprite(string name)
        {
            try
            {
                using var st = typeof(RoomInfo).Assembly.GetManifestResourceStream("CrimeSightRevival." + name);
                using var ms = new System.IO.MemoryStream();
                st.CopyTo(ms);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "csr_" + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (!ImageConversion.LoadImage(tex, ms.ToArray(), false)) { Plugin.L.LogWarning("[RoomInfo] could not load " + name); return null; }
                var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                sp.name = tex.name;
                sp.hideFlags = HideFlags.DontUnloadUnusedAsset;
                return sp;
            }
            catch (Exception e) { Plugin.L.LogWarning("[RoomInfo] " + name + ": " + e.Message); return null; }
        }

        /// <summary>Lays Match Settings out in two rows: Stage, Time Limit and Max. Turns on top; fuse boxes, gas leaks,
        /// wild dogs, action speed and Reveal Partner below. Max. Turns and Reveal Partner are copies of Time Limit.</summary>
        static bool MakeTiles()
        {
            _built = _menu;
            _turnsValue = _partnerValue = null;
            _iconsSet = false;
            var time = _menu.TimeLimitTMP?.transform?.parent?.GetComponent<RectTransform>();      // List1/TimeLimt
            var stage = _menu.StageNameTitleTMP?.transform?.parent?.GetComponent<RectTransform>(); // GameObject/StageSelect
            var stageRow = stage?.parent?.GetComponent<RectTransform>();
            var icons = time?.parent?.GetComponent<RectTransform>();                             // List1: the 5 icon tiles
            if (time == null || stageRow == null || icons == null || icons.childCount < 5 || time.GetSiblingIndex() != 0)
            {
                Plugin.L.LogWarning("[RoomInfo] the Match Settings tiles weren't found: no turns or Reveal Partner shown");
                return false;
            }
            // the top row lines up with the bottom one: Stage ends where its 3rd tile ends, Time Limit and Max. Turns
            // sit over the 4th and 5th (measured before anything moves)
            LayoutRebuilder.ForceRebuildLayoutImmediate(icons);
            float h = stage.rect.height;
            float stageEnd = Edge(icons.GetChild(2).GetComponent<RectTransform>(), stageRow, 2);
            var slot4 = Slot(icons.GetChild(3).GetComponent<RectTransform>(), stageRow);
            var slot5 = Slot(icons.GetChild(4).GetComponent<RectTransform>(), stageRow);

            var partner = UnityEngine.Object.Instantiate(time.gameObject, icons);                // last in the bottom row
            partner.name = "CsrRoomInfoPartner";
            (_partnerIcon, _partnerValue) = Parts(partner);
            var turns = UnityEngine.Object.Instantiate(time.gameObject, stageRow);
            turns.name = "CsrRoomInfoTurns";
            Place(turns.GetComponent<RectTransform>(), stageRow, slot5, h);
            (_turnsIcon, _turnsValue) = Parts(turns);
            if (_turnsValue == null || _partnerValue == null)
            {
                UnityEngine.Object.Destroy(partner);
                UnityEngine.Object.Destroy(turns);
                _turnsValue = _partnerValue = null;
                Plugin.L.LogWarning("[RoomInfo] the Time Limit tile has changed: no turns or Reveal Partner shown");
                return false;
            }
            stage.sizeDelta += new Vector2(stageEnd - Edge(stage, stageRow, 2), 0f);
            time.SetParent(stageRow, false);                                                    // the bottom row closes up
            Place(time, stageRow, slot4, h);
            LayoutRebuilder.ForceRebuildLayoutImmediate(icons);
            return true;
        }

        /// <summary>A tile's left edge and width, in the stage row's space.</summary>
        static (float left, float w) Slot(RectTransform r, RectTransform space)
        {
            float left = Edge(r, space, 0);
            return (left, Edge(r, space, 2) - left);
        }

        static void Place(RectTransform rt, RectTransform parent, (float left, float w) slot, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(slot.left - parent.rect.xMin, 0);
            rt.sizeDelta = new Vector2(slot.w, h);
        }

        /// <summary>x of a tile's left (corner 0) or right (corner 2) edge, in the stage row's space.</summary>
        static float Edge(RectTransform r, RectTransform space, int corner)
        {
            var c = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
            r.GetWorldCorners(c);
            return space.InverseTransformPoint(c[corner]).x;
        }

        static (Image, TextMeshProUGUI) Parts(GameObject go)
        {
            var icon = go.transform.Find("Image")?.GetComponent<Image>();
            var value = go.transform.Find("RoomListFrameDetailText")?.GetComponent<TextMeshProUGUI>();
            if (icon == null || value == null) return (null, null);
            // on one line: "10 turns" fits at full size; a longer word ("99 Runden") is made smaller instead
            value.enableWordWrapping = false;
            value.fontSizeMax = value.fontSize;
            value.fontSizeMin = 12;
            value.enableAutoSizing = true;
            return (icon, value);
        }
    }
}
