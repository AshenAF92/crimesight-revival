"""The launcher's texts (launcher/i18n.py): every language has every text, with the same {placeholders}."""
import re
import unittest

import _paths  # noqa: F401
import i18n

PLACEHOLDER = re.compile(r"\{(\w+)")


class Translations(unittest.TestCase):
    def test_every_language_exists(self):
        for lang in i18n.LANGS:
            self.assertIn(lang, i18n.S, lang)

    def test_every_language_has_every_text(self):
        english = set(i18n.S["en"])
        for lang in i18n.LANGS:
            texts = set(i18n.S[lang])
            self.assertEqual(sorted(english - texts), [], f"{lang} is missing these texts")
            self.assertEqual(sorted(texts - english), [], f"{lang} has texts English doesn't")

    def test_placeholders_match_english(self):
        for lang in i18n.LANGS:
            for key, text in i18n.S["en"].items():
                other = i18n.S[lang].get(key)
                if not isinstance(text, str) or not isinstance(other, str):
                    continue
                self.assertEqual(set(PLACEHOLDER.findall(other)), set(PLACEHOLDER.findall(text)), f"{lang}: {key}")

    def test_word_by_number(self):
        self.addCleanup(i18n.set_lang, i18n.get_lang())
        i18n.set_lang("en")
        self.assertEqual(i18n.t("mods_count", stamps=4, avatars=1), "4 stamps · 1 avatar")
        self.assertEqual(i18n.t("mods_count", stamps=1, avatars=0), "1 stamp · 0 avatars")
        for lang in i18n.LANGS:
            i18n.set_lang(lang)
            for key, text in i18n.S[lang].items():
                if isinstance(text, str) and "|" in text and re.search(r"\{\w+:", text):
                    names = {k: 1 for k in PLACEHOLDER.findall(text)}
                    self.assertNotRegex(i18n.t(key, **names), r"[{}|]", f"{lang}: {key}")


if __name__ == "__main__":
    unittest.main()
