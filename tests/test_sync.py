"""The launcher's profile sync (/revival/sync): a launcher of another release is told so before the password is
checked, and the password goes in X-CSR-Password like every other request."""
import asyncio
import json
import shutil
import tempfile
import unittest
from unittest import mock

import _paths  # noqa: F401
from aiohttp.test_utils import TestClient, TestServer

import server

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

    def test_another_release_is_told_before_the_password(self):
        self.assertEqual(self.sync({"X-CSR-Version": "0.9.0"}), 426)


if __name__ == "__main__":
    unittest.main()
