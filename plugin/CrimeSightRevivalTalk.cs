// CRIMESIGHT Revival - "Skip" in the characters' dialogues (Sherlock, Moriarty...).
//
// The game only shows its "Close" button at some moments of the dialogue, so to skip it you had to wait
// or click the text box. Here the button shows whenever there is a dialogue on screen, it is called "Skip"
// and it closes the whole dialogue (the same "Close" did). With a gamepad, B does the same.
// The menu tips (and the Revival Guide, which uses them) aren't touched.
using System;
using HarmonyLib;
using TMPro;

namespace CrimeSightRevival.Mods
{
    static class TalkSkip
    {
        static readonly string[] Skip = { "スキップ", "Skip", "Passer", "Salta", "Überspringen", "Omitir", "Pular",
            "Пропустить", "건너뛰기", "跳过", "跳過" };
        static bool _warned;

        public static void Init(Harmony h)
        {
            var on = new Hook(h, "Skip", typeof(TalkSkip));
            on.On(typeof(CharaTalkDialogue), "LateUpdate", postfix: nameof(AfterLateUpdate));
        }

        /// <summary>The character dialogue that can be skipped right now (not the menu tips).</summary>
        internal static CharaTalkDialogue Current()
        {
            var d = CharaTalkDialogue.Instance;
            if (d == null || !d.gameObject.activeInHierarchy || d.isTips || d.isPreview) return null;
            int ph = (int)d.dialoguePhase;
            if (ph < 2 || ph > 5) return null;                         // opening ... waiting: yes; closing: no
            if (d.dialogueCanvas != null && !d.dialogueCanvas.enabled) return null;
            return d;
        }

        /// <summary>Skip: closes the dialogue like its "Close" button.</summary>
        internal static bool Close()
        {
            try
            {
                var d = Current();
                if (d == null) return false;
                d.OnDialogueClose();
                return true;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Skip] " + e.Message); return false; }
        }

        static void AfterLateUpdate(CharaTalkDialogue __instance)
        {
            try
            {
                var d = __instance;
                if (d == null || d != Current()) return;
                var cb = d.closeButton;
                if (cb == null) return;
                if (!cb.activeSelf) cb.SetActive(true);
                TextMeshProUGUI label = null;
                foreach (var t in cb.GetComponentsInChildren<TextMeshProUGUI>(true))
                    if (t != null && (label == null || t.fontSize > label.fontSize)) label = t;
                if (label == null) return;
                int lang = GameLang.Index();
                string want = Skip[lang];
                if (label.text != want) label.text = want;
            }
            catch (Exception e)
            {
                if (!_warned) { _warned = true; Plugin.L.LogWarning("[Skip] " + e.Message); }
            }
        }
    }
}
