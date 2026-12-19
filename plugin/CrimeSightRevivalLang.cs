// The game's language and its own texts, for the plugin's windows and notices.
using System;

namespace CrimeSightRevival.Mods
{
    static class GameLang
    {
        /// <summary>The game's language (TextManager.GetLangType): 0 ja, 1 en, 2 fr, 3 it, 4 de, 5 es, 6 pt, 7 ru, 8 ko,
        /// 9 zh-cn, 10 zh-tw; English until the game has one.</summary>
        internal static int Index()
        {
            try { return Math.Max(0, Math.Min(10, (int)TextManager.Instance.GetLangType())); } catch { return 1; }
        }

        /// <summary>The text for the game's language: t has one per language, in Index's order.</summary>
        internal static string Pick(string[] t) => t[Math.Min(Index(), t.Length - 1)];

        /// <summary>The game's own text with this id (its text table); fallback when the game has none.</summary>
        internal static string Game(string id, string fallback = null)
        {
            string s;
            try { s = TextManager.Instance.GetLangText(ref id); } catch { return fallback ?? id; }
            return fallback != null && (string.IsNullOrEmpty(s) || s == id) ? fallback : s;
        }
    }
}
