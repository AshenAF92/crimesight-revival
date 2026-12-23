"""The committed plugin DLL is built from the committed sources (tools/plugin_fingerprint.py)."""
import os
import sys
import tempfile
import unittest

import _paths

sys.path.insert(0, os.path.join(_paths.ROOT, "tools"))
import plugin_fingerprint as pf  # noqa: E402


class PluginBuild(unittest.TestCase):
    def test_dll_is_built_from_the_sources(self):
        self.assertEqual(pf.built_from(os.path.join(pf.PLUGIN, "CrimeSightRevival.Mods.dll")), pf.fingerprint(),
                         "plugin/ changed after the DLL was built: build the plugin again and commit the DLL")

    def test_what_changes_the_fingerprint(self):
        with tempfile.TemporaryDirectory() as d:
            def write(name, data):
                os.makedirs(os.path.dirname(os.path.join(d, name)), exist_ok=True)
                with open(os.path.join(d, name), "wb") as f:
                    f.write(data)
                return pf.fingerprint(d)
            first = write("A.cs", b"one\ntwo\n")
            self.assertEqual(write("A.cs", b"one\r\ntwo\r\n"), first)        # Windows line endings
            self.assertEqual(write("obj/B.cs", b"generated"), first)         # not a source
            self.assertNotEqual(write("A.cs", b"one\nthree\n"), first)
            write("A.cs", b"one\ntwo\n")
            with_picture = write("guide/a.jpg", b"1\r\n")
            self.assertNotEqual(with_picture, first)
            self.assertNotEqual(write("guide/a.jpg", b"1\n"), with_picture)  # pictures count byte by byte


if __name__ == "__main__":
    unittest.main()
