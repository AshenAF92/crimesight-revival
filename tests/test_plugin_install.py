"""The launcher puts the plugin and SDL (how it reads the controllers) in the game, and keeps both up to date."""
import os
import tempfile
import unittest
from unittest import mock

import _paths  # noqa: F401
import core


class PluginFiles(unittest.TestCase):
    def setUp(self):
        d = tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.plugins = os.path.join(d.name, "BepInEx", "plugins")
        os.makedirs(self.plugins)
        self.game = d.name
        live = mock.patch.object(core, "live_mode", return_value=True)
        live.start()
        self.addCleanup(live.stop)

    def same(self, name):
        with open(core._plugin_source(name), "rb") as a, open(os.path.join(self.plugins, name), "rb") as b:
            return a.read() == b.read()

    def test_update_from_a_release_without_sdl(self):
        with open(os.path.join(self.plugins, core.PLUGIN_NAME), "wb") as f:
            f.write(b"older plugin")
        self.assertTrue(core.update_plugin(self.game))
        for name in core.PLUGIN_FILES:
            self.assertTrue(self.same(name), name)
        self.assertFalse(core.update_plugin(self.game))          # nothing left to copy

    def test_only_what_changed_is_copied(self):
        core.update_plugin(self.game)
        with open(os.path.join(self.plugins, "SDL3.dll"), "wb") as f:
            f.write(b"damaged")
        self.assertTrue(core.update_plugin(self.game))
        self.assertTrue(self.same("SDL3.dll"))


if __name__ == "__main__":
    unittest.main()
