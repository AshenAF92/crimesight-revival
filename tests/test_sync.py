"""The launcher's profile sync (/revival/sync): a launcher of another release is told so before the password is
checked, and the password goes in X-CSR-Password like every other request. Also which commands the game's API answers."""
import asyncio
import json
import shutil
import tempfile
import unittest
from unittest import mock

import _paths  # noqa: F401
from aiohttp.test_utils import TestClient, TestServer

import core, server

BODY = {"platform": 3, "platform_id": "76561198000000001", "profile": {}}


class Sync(unittest.TestCase):
    def setUp(self):
        keys = mock.patch("cscrypto._keys", lambda: None)     # no game keys needed here (none in CI either)
        keys.start()
        self.addCleanup(keys.stop)
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)
        self.loop = asyncio.new_event_loop()
        self.addCleanup(self.loop.close)
        app = server.build_app(data_dir=self.tmp, release="1.0.0", password="secret")

        async def start():
            client = TestClient(TestServer(app))
            await client.start_server()
            return client
        self.client = self.loop.run_until_complete(start())
        self.addCleanup(lambda: self.loop.run_until_complete(self.client.close()))

    def sync(self, headers):
        async def go():
            r = await self.client.post("/revival/sync", data=json.dumps(BODY), headers=headers)
            return r.status
        return self.loop.run_until_complete(go())

    def test_password_in_the_header(self):
        self.assertEqual(self.sync({"X-CSR-Version": "1.0.0", "X-CSR-Password": "secret"}), 200)
        self.assertEqual(self.sync({"X-CSR-Version": "1.0.0", "X-CSR-Password": "wrong"}), 403)

    def test_password_with_any_letter(self):
        """A header can't carry every letter: the launcher sends the password URL-encoded."""
        for pw in ("contraseña", "пароль", "a%41 b"):
            self.client.app["password"] = pw
            with mock.patch("urllib.request.urlopen", lambda req, timeout: req):
                sent = core._http("http://x", pw).get_header("X-csr-password")
            self.assertEqual(self.sync({"X-CSR-Version": "1.0.0", "X-CSR-Password": sent}), 200)
            self.assertEqual(self.sync({"X-CSR-Version": "1.0.0", "X-CSR-Password": "wrong"}), 403)

    def test_another_release_is_told_before_the_password(self):
        self.assertEqual(self.sync({"X-CSR-Version": "0.9.0"}), 426)

    def command(self, name, params, ssid=""):
        async def go():
            body = json.dumps({"command_name": name, "params": params, "ssid": ssid})
            with mock.patch("cscrypto.decrypt", lambda raw, key: raw), mock.patch("cscrypto.encrypt", lambda raw: raw):
                r = await self.client.post(server.API_PATH, data=body)
                return json.loads(await r.read())
        return self.loop.run_until_complete(go())

    def test_only_the_games_commands_are_answered(self):
        """The server's own functions can't be called: one of them forfeits the match of the player id it is given."""
        forfeit = mock.AsyncMock(return_value="ok")
        self.client.app["hub"].async_enabled = True
        with mock.patch.object(self.client.app["hub"], "async_forfeit", forfeit):
            self.assertEqual(self.command("_async_forfeit", "someone else", "ROOM")["result"], {})
        forfeit.assert_not_called()
        self.assertEqual(self.command("match.CountWaiting", {})["result"], {"count": 0})


if __name__ == "__main__":
    unittest.main()
