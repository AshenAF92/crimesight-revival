// CRIMESIGHT Revival - the characters don't call the traitor an animal.
//
// When a threat appears, the characters react with their "danger has invaded" line (ctg_talk_pwPawn0N_dangerHasInvaded_...).
// The game uses the same line for wild dogs and for the traitor, and three of the six talk about an animal (01: "What
// manner of beast are you?!", 03: "An animal, inside the house?!", 04: "How'd this animal get in here?!"). Right after the
// traitor appears (Traitor.RunAppeare, not Wolf.RunAppeare), those three lines come out as a version about a person.
// Only the languages whose line names an animal: the Japanese, Korean and Chinese ones already fit both. A new character
// with its own line for this keeps it (Roster.OwnLine).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HarmonyLib;

namespace CrimeSightRevival.Mods
{
    static class TraitorLines
    {
        public static void Init(Harmony h)
        {
            Patch(h, AccessTools.DeclaredMethod(typeof(Traitor), nameof(Traitor.RunAppeare)), prefix: nameof(BeforeTraitorAppears));
            Patch(h, AccessTools.DeclaredMethod(typeof(Wolf), nameof(Wolf.RunAppeare)), prefix: nameof(BeforeDogsAppear));
            Patch(h, AccessTools.Method(typeof(TextManager), nameof(TextManager.GetLangText), new[] { typeof(string).MakeByRefType() }),
                postfix: nameof(AfterLangText));
        }

        static void Patch(Harmony h, System.Reflection.MethodBase m, string prefix = null, string postfix = null)
        {
            try
            {
                if (m == null) { Plugin.L.LogWarning("[TraitorLines] method not found (" + (prefix ?? postfix) + ")"); return; }
                HarmonyMethod Hm(string n) => n == null ? null : new HarmonyMethod(typeof(TraitorLines).GetMethod(n,
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
                h.Patch(m, prefix: Hm(prefix), postfix: Hm(postfix));
            }
            catch (Exception e) { Plugin.L.LogWarning("[TraitorLines] " + e.Message); }
        }

        static bool _traitor;           // the last threat to appear was the traitor (not wild dogs)

        static void BeforeTraitorAppears() { _traitor = true; }
        static void BeforeDogsAppear() { _traitor = false; }

        static readonly Regex Key = new(@"^ctg_talk_pwPawn0([134])_dangerHasInvaded_p\d+_v\d+$");

        // game languages (TextManager.GetLangType): ja, en, fr, it, de, es, pt, ru, ko, zh-cn, zh-tw; null = the game's own
        static readonly Dictionary<char, string[]> Lines = new()
        {
            ['1'] = new[] { null, "Who on earth are you?! P-Please, don't hurt me!", "Qui êtes-vous ?! P-Pitié, ne me faites pas de mal !",
                "Chi diavolo sei?! P-Per favore, non farmi del male!", "Wer bist du denn?! B-Bitte, tu mir nichts!",
                "¡¿Quién eres tú?! P-Por favor, ¡no me hagas daño!", "Quem é você?! P-por favor, não me machuque!",
                "Кто ты такой?! П-пожалуйста, не трогай меня!", null, null, null },
            ['3'] = new[] { null, "A stranger, inside the house?!", "Un inconnu ? Dans la maison ?!", "Uno sconosciuto? Dentro casa?!",
                "Ein Fremder? Hier im Haus?!", "¡¿Un desconocido dentro de la casa?!", "Um estranho? Dentro da casa?!",
                "В доме чужак?!", null, null, null },
            ['4'] = new[] { null, "How'd this guy get in here?!", "Comment ce type est entré ici ?!", "Come ha fatto a entrare questo tizio?",
                "Wie ist dieser Kerl bloß hier reingekommen?!", "¡¿Cómo ha entrado aquí este tipo?!", "Como esse cara entrou aqui?!",
                "Откуда тут этот тип?!", null, null, null },
        };

        static void AfterLangText(ref string __0, ref string __result)
        {
            try
            {
                if (!_traitor || __0 == null || !__0.StartsWith("ctg_talk_pwPawn0", StringComparison.Ordinal)) return;
                var m = Key.Match(__0);
                if (!m.Success) return;
                char pawn = m.Groups[1].Value[0];
                if (Roster.OwnLine(pawn - '1', "dangerHasInvaded")) return;       // a new character's own line
                int lang = (int)TextManager.Instance.GetLangType();
                var lines = Lines[pawn];
                if (lang < 0 || lang >= lines.Length || lines[lang] == null) return;
                __result = lines[lang];
            }
            catch (Exception e) { Plugin.L.LogWarning("[TraitorLines] " + e.Message); }
        }
    }
}
