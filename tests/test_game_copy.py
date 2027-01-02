"""Which copy of the game the launcher sets up and opens: always the same one."""
import os
import tempfile
import unittest
from unittest import mock

import _paths  # noqa: F401
import core
import sessions


class GameCopy(unittest.TestCase):
    def setUp(self):
        d = tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.dir = d.name
        self.steam = self.copy("Steam", "steamapps", "common", "CrimeSight")
        self.other = self.copy("Downloads", "CrimeSight")
        with open(os.path.join(self.dir, "Steam", "steamapps", f"appmanifest_{core.APP_ID}.acf"), "w") as f:
            f.write('"AppState"\n{\n\t"installdir"\t\t"CrimeSight"\n}\n')
        for p in (mock.patch.object(core, "app_dir", lambda: d.name),
                  mock.patch.object(core, "find_game", lambda: self.steam)):
            p.start()
            self.addCleanup(p.stop)

    def copy(self, *where):
        folder = os.path.join(self.dir, *where)
        meta = os.path.join(folder, "CrimeSight_Data", "il2cpp_data", "Metadata")
        os.makedirs(meta)
        for f in (os.path.join(meta, "global-metadata.dat"), self.exe(folder)):
            open(f, "w").close()
        return folder

    def exe(self, folder):
        return os.path.join(folder, "CrimeSight.exe")

    def on(self, windows):
        p = mock.patch.object(core, "IS_WINDOWS", windows)
        p.start()
        self.addCleanup(p.stop)

    def test_the_picked_copy_is_set_up_and_opened(self):
        self.on(windows=True)
        cfg = core.load_config()
        core.pick_game(cfg, self.exe(self.other))
        core.check_game(cfg)
        self.assertEqual(core.load_config()["game_dir"], self.other)
        self.assertEqual(core.game_exe_path(), self.exe(self.other))

    def test_a_copy_that_goes_away_and_comes_back(self):
        self.on(windows=True)
        cfg = core.load_config()
        core.pick_game(cfg, self.exe(self.other))
        os.rename(self.other, self.other + "-away")
        core.check_game(cfg)
        os.rename(self.other + "-away", self.other)
        core.check_game(cfg)
        self.assertEqual(cfg["game_dir"], self.steam)
        self.assertEqual(core.game_exe_path(), self.exe(self.steam))

    def test_not_the_game(self):
        cfg = core.load_config()
        with self.assertRaises(ValueError):
            core.pick_game(cfg, os.path.join(self.dir, "CrimeSight.exe"))
        self.assertFalse(cfg.get("game_dir"))

    def session(self, folder):
        """Opens the game as a session does, with that copy picked. Returns (launches, how long it waits, log)."""
        cfg, log = core.load_config(), []
        core.pick_game(cfg, self.exe(folder))
        core.check_game(cfg)
        self.assertEqual(cfg["game_dir"], folder)
        ctx = mock.Mock(log=lambda text, *a: log.append(text))
        quiet = [mock.patch.object(core, f) for f in (
            "update_plugin", "install_cursor", "install_music", "install_models", "unlock_game_files", "set_rejoin",
            "set_player", "set_server_features", "point_game_to")]
        for p in quiet:
            p.start()
            self.addCleanup(p.stop)
        with mock.patch.object(core, "launch_game") as launch, mock.patch.object(core, "wait_game") as wait:
            sessions._play(ctx, folder, "http://127.0.0.1:18080", "76561190000000077")
        return launch.call_count, wait.call_args.args[1], "\n".join(log)

    def test_linux_steams_copy(self):
        self.on(windows=False)
        launches, wait, _ = self.session(self.steam)
        self.assertEqual((launches, wait), (1, 180))

    def test_linux_another_copy_next_to_steams(self):
        self.on(windows=False)
        launches, _, log = self.session(self.copy("Steam", "steamapps", "common", "CrimeSight build"))
        self.assertEqual(launches, 0)
        self.assertIn("CrimeSight build", log)

    def test_steams_copy_is_found(self):
        mock.patch.stopall()
        lib = os.path.join(self.dir, "Steam")
        with mock.patch.object(core, "steam_path", lambda: lib):
            self.assertEqual(core.find_game(), self.steam)
            self.assertEqual(core._steam_game_dir(lib), self.steam)
            os.remove(os.path.join(lib, "steamapps", f"appmanifest_{core.APP_ID}.acf"))
            self.assertEqual(core.find_game(), self.steam)            # (its usual folder)
            self.assertIsNone(core._steam_game_dir(lib))

    def test_linux_another_copy_is_opened_by_the_player(self):
        self.on(windows=False)
        launches, wait, log = self.session(self.other)
        self.assertEqual((launches, wait), (0, float("inf")))      # never Steam's, and no hurry
        self.assertIn(self.exe(self.other), log)
        self.assertIn('WINEDLLOVERRIDES="winhttp=n,b"', log)

    def test_windows_opens_any_copy(self):
        self.on(windows=True)
        launches, wait, _ = self.session(self.other)
        self.assertEqual((launches, wait), (1, 180))


if __name__ == "__main__":
    unittest.main()
