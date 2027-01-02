"""Who you are for the game and for this PC's server: the launcher's Steam account."""
import json
import os
import tempfile
import unittest
from unittest import mock

import _paths  # noqa: F401
import core
import webapp


class PlayerAccount(unittest.TestCase):
    def setUp(self):
        d = tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.dir = d.name
        for p in (mock.patch.object(core, "app_dir", lambda: d.name),
                  mock.patch.object(core, "steam_account", lambda: ("76561190000000077", "SteamName"))):
            p.start()
            self.addCleanup(p.stop)

    def test_the_game_gets_the_launchers_account(self):
        core.set_player(self.dir, "76561190000000077")
        with open(os.path.join(core.live_dir(self.dir), "player.json"), encoding="utf-8") as f:
            self.assertEqual(json.load(f), {"platform_id": "76561190000000077", "name": "SteamName"})

    def test_steam_opened_after_the_launcher(self):
        api = webapp.Api()
        api._cfg["game_dir"] = self.dir
        api._steam = ("76561190000000001", "Before")
        with mock.patch.object(webapp.threading, "Thread"), mock.patch.object(webapp, "js"):
            self.assertEqual(api.start("solo", {}), {"ok": True})
        self.assertEqual(api._steam, ("76561190000000077", "SteamName"))

    def test_login_kept_by_the_game_after_deleting_the_save(self):
        import server
        sid = core.steam_account()[0]
        pid, token = server.derived_ids(3, sid)
        with mock.patch.object(core, "data_dir", lambda: self.dir), mock.patch.dict(os.environ), \
                mock.patch.object(core.LocalServer, "_logging", True, create=True), \
                mock.patch.object(server, "BackgroundServer"):
            core.LocalServer()
            store = core._store()
            self.assertEqual(store.account_by_token(token)["player_id"], pid)
            self.assertEqual(store.account_by_platform(3, sid)["player_id"], pid)
            store.db["users"][pid]["name"] = "Kept"
            store.save()
            core.LocalServer()                              # an account that is there is left alone
            self.assertEqual(core._store().db["users"][pid]["name"], "Kept")

    def test_login_from_the_first_versions(self):
        import server
        store = server.Store(os.path.join(self.dir, "db.json"))
        acc = store.add_account(3, "76561190000000077")
        acc["legacy_tokens"] = ["old-random"]
        store.add_account(3, "76561190000000001")
        store.save()
        api = server.Api(server.Store(store.path), None)
        for token in ("old-random", acc["token"]):
            self.assertEqual(api.account_SignIn({"token": token}, None)["player_id"], acc["player_id"])
        for token in ("unknown", "", None):
            with self.assertRaises(server.ApiError):
                api.account_SignIn({"token": token}, None)


if __name__ == "__main__":
    unittest.main()
