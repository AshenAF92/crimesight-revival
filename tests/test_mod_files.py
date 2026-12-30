"""Stamps and avatars need the plugin (BepInEx), like every mod, and the game's files stay original: the ones an earlier
launcher left with mods inside are put back, with or without the plugin (launcher/modrestore.py)."""
import json
import os
import tempfile
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import core
import modelpack
import modelroom
import modpack
import modrestore
import sessions
from PIL import Image

RS = {"hash": "abc", "mods": [], "stamps": [], "avatars": []}


class GameFiles(unittest.TestCase):
    def setUp(self):
        d = tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.game = d.name
        self.data = os.path.join(d.name, modrestore.DATA)
        os.makedirs(self.data)
        for f in modrestore.FILES:
            self.write(f, b"original " + f.encode())
        self.write_live = self.patch("write_live", return_value=False)

    def patch(self, name, **kw):
        p = mock.patch.object(core, name, **kw)
        self.addCleanup(p.stop)
        return p.start()

    def write(self, name, data):
        with open(os.path.join(self.data, name), "wb") as f:
            f.write(data)

    def add_mods(self):
        """As an earlier launcher left them."""
        for f in modrestore.FILES:
            self.write(f + ".original", b"original " + f.encode())
            self.write(f, b"original " + f.encode() + b" and mods")
        self.write(modrestore.STATE, json.dumps({"hash": "abc", "build": 2}).encode())

    def assertOriginal(self):
        for name in modrestore.FILES:
            with open(os.path.join(self.data, name), "rb") as f:
                self.assertEqual(f.read(), b"original " + name.encode())
        self.assertFalse(os.path.exists(os.path.join(self.data, modrestore.STATE)))

    def test_files_with_mods_are_put_back(self):
        for live in (True, False):
            for rs in (RS, modpack.room_set([])):
                with self.subTest(live=live, mods=bool(rs["hash"])):
                    self.add_mods()
                    with mock.patch.object(core, "live_mode", return_value=live):
                        self.assertTrue(core.install_mods(self.game, rs))
                        self.assertOriginal()
                        self.assertFalse(core.install_mods(self.game, rs))        # nothing left to do

    def test_a_missing_file_is_put_back(self):
        self.add_mods()
        os.remove(os.path.join(self.data, "level3"))
        self.assertTrue(modrestore.restore(self.game))
        self.assertOriginal()

    def test_the_credits_line_stays(self):
        self.write("resources.assets.original", b"original resources.assets")
        self.write("resources.assets", b"credited resources.assets")           # same size
        self.assertFalse(modrestore.restore(self.game))
        with open(os.path.join(self.data, "resources.assets"), "rb") as f:
            self.assertEqual(f.read(), b"credited resources.assets")

    def test_mods_only_go_in_with_the_plugin(self):
        self.patch("live_mode", return_value=False)
        self.assertFalse(core.install_mods(self.game, RS))
        self.write_live.assert_not_called()
        self.assertOriginal()


class PluginFolder(unittest.TestCase):
    def test_nothing_removed_when_there_was_nothing(self):
        """BepInEx just turned on and no stamps or avatars: the log doesn't say they were removed."""
        none = modpack.room_set([])
        with tempfile.TemporaryDirectory() as game:
            self.assertFalse(core.write_live(none, game))
            self.assertTrue(core.write_live(RS, game))
            self.assertFalse(core.write_live(RS, game))
            self.assertTrue(core.write_live(none, game))            # these were there
            self.assertFalse(core.write_live(none, game))
            with open(os.path.join(core.live_dir(game), "live.json"), "w") as f:
                f.write("{broken")
            self.assertTrue(core.write_live(none, game))


class WithoutThePlugin(unittest.TestCase):
    def test_nothing_of_yours_is_used_or_shared(self):
        mods = [{"stamps": ["s"], "avatars": ["a"], "stamps_on": True, "avatars_on": True}]
        with mock.patch.object(core, "my_mods", return_value=mods), \
                mock.patch.object(modpack, "room_set", side_effect=lambda m: m):
            with mock.patch.object(core, "live_mode", return_value=False):
                self.assertEqual(core.my_room_set({"game_dir": "g"}), [])
            with mock.patch.object(core, "live_mode", return_value=True):
                self.assertEqual(core.my_room_set({"game_dir": "g"}), mods)

    def test_your_models_are_not_shared(self):
        """Neither with your own server (Host / Play solo) nor with someone else's."""
        mine = dict(modelpack.empty(), swaps={"PawnTypeData_B": "PawnTypeData_E"})
        mine["hash"] = modelpack.set_hash(mine)
        ctx = types.SimpleNamespace(log=lambda *a: None)
        for live in (True, False):
            srv = types.SimpleNamespace(models=modelroom.ModelRoom())
            with self.subTest(live=live), mock.patch.multiple(
                    core, live_mode=mock.Mock(return_value=live), my_model_set=mock.Mock(return_value=mine),
                    steam_account=mock.Mock(return_value=("765", "Ann")), load_config=mock.Mock(return_value={}),
                    offer_models=mock.Mock(return_value=("accepted", "oid", [])), room_models=None, room_disabled=[],
                    room_disabled_fn=None, room_host=False, room_roster=None):
                sessions._models_room_start("g", srv)
                self.assertEqual(core.room_models["swaps"], mine["swaps"] if live else {})
                self.assertEqual(sessions._offer_own_models(ctx, "g", "http://x", ""), ("oid", mine) if live else None)
                self.assertEqual(core.offer_models.called, live)

    def test_one_line_for_everything_you_send(self):
        """Joining a server: one line for every kind of mod, with their total size; none if you bring none."""
        M = 1000000
        none = modpack.room_set([])
        mods = {"hash": "m", "mods": [{"stamps": [{"png": b"x" * M}], "avatars": [{"png": b"x" * 2 * M}]}]}
        models = dict(modelpack.empty(), hash="o", files={"a": {"size": 3 * M}, "b": {"size": 4 * M}})
        stages = [{"layout": "x" * 5 * M}]
        swap = dict(modelpack.empty(), hash="o", swaps={"PawnTypeData_A": "PawnTypeData_B"})        # no file at all
        for live, mine, own, scenarios, want in ((True, mods, models, stages, "15.0"), (True, mods, modelpack.empty(), [], "3.0"),
                                                 (True, none, models, [], "7.0"), (True, none, modelpack.empty(), stages, "5.0"),
                                                 (True, none, swap, [], "0.1"), (True, none, modelpack.empty(), [], None),
                                                 (False, none, models, stages, None)):
            said = []
            with self.subTest(want=want, live=live), mock.patch.multiple(
                    core, live_mode=mock.Mock(return_value=live), my_room_set=mock.Mock(return_value=mine),
                    my_model_set=mock.Mock(return_value=own), stage_own=mock.Mock(return_value=scenarios),
                    server_info=mock.Mock(return_value={}), same_release=mock.Mock(return_value=True)), \
                    mock.patch.object(sessions, "_offer_changed_first", side_effect=RuntimeError("far enough")):
                with self.assertRaisesRegex(RuntimeError, "far enough"):
                    sessions.join(types.SimpleNamespace(log=said.append), {"game_dir": "g"}, "765", "10.0.0.1:18080", "pw")
                self.assertEqual(said[1:], [sessions.t("mods_sending", mb=want)] if want else [])

    def test_you_are_told_when_you_play(self):
        for live in (True, False):
            said = []
            ctx = types.SimpleNamespace(log=said.append)
            with mock.patch.multiple(core, game_running=mock.Mock(return_value=False), unlock_game_files=mock.DEFAULT,
                                     install_mods=mock.Mock(return_value=False), live_mode=mock.Mock(return_value=live),
                                     update_plugin=mock.Mock(side_effect=RuntimeError("far enough"))):
                with self.assertRaisesRegex(RuntimeError, "far enough"):
                    sessions._play(ctx, "g", "http://x", "765", RS)
            self.assertEqual(said, [] if live else [sessions.t("mods_off_bep")])


class SameNames(unittest.TestCase):
    def test_every_image_reaches_the_others(self):
        """Images whose names come out the same once cleaned (cat.png and cat.jpg, names in Russian...)."""
        for names in (("cat.png", "cat.bmp", "CAT_.png"), ("кот.png", "пёс.png", "рыба.png"), ("a.png", "b.png")):
            with self.subTest(names=names), tempfile.TemporaryDirectory() as d:
                for kind in modpack.KINDS:
                    os.makedirs(os.path.join(d, "Pack", kind))
                    for i, name in enumerate(names):
                        im = Image.new("RGBA", (200, 200), (0, 0, 0, 0))
                        im.paste((80 * i, 90, 200, 255), (20, 20, 180, 120 + 20 * i))
                        im.save(os.path.join(d, "Pack", kind, name))
                mine = modpack.room_set([modpack.load_mod(os.path.join(d, "Pack"), "1")])
                theirs = modpack.room_set([modpack.load_mod(f) for f in
                                           modpack.unpack(modpack.pack(mine), os.path.join(d, "room"))])
                self.assertEqual(len({s["file"].lower() for s in mine["stamps"]}), len(names))
                self.assertEqual(len({a["data_id"] for a in mine["avatars"]}), len(names))
                for kind in modpack.KINDS:
                    self.assertEqual(mine[kind], theirs[kind])
                self.assertEqual(mine["hash"], theirs["hash"])


if __name__ == "__main__":
    unittest.main()
