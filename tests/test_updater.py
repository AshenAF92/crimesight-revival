"""Launcher update: the new version takes the launcher's place, and if it can't, the current one stays there."""
import hashlib
import io
import os
import tempfile
import unittest
from unittest import mock

import _paths  # noqa: F401
import updater

NEW = b"new version"


class Reply(io.BytesIO):
    headers = {"Content-Length": str(len(NEW))}


class Apply(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.exe = os.path.join(tmp.name, "launcher.exe")
        with open(self.exe, "wb") as f:
            f.write(b"current version")
        self.opened = mock.Mock()
        for p in (mock.patch.object(updater.sys, "executable", self.exe),
                  mock.patch.object(updater.urllib.request, "urlopen", lambda *a, **k: Reply(NEW)),
                  mock.patch.object(updater.subprocess, "Popen", self.opened),
                  mock.patch.object(updater.os, "_exit")):
            p.start()
            self.addCleanup(p.stop)

    def apply(self, sha=hashlib.sha256(NEW).hexdigest()):
        updater.apply({"url": "https://example.invalid/launcher.exe", "sha256": sha})

    def read(self, path):
        with open(path, "rb") as f:
            return f.read()

    def test_update(self):
        with open(self.exe + ".old", "wb") as f:
            f.write(b"left by an earlier update")
        self.apply()
        self.assertEqual(self.read(self.exe), NEW)
        self.assertEqual(self.read(self.exe + ".old"), b"current version")
        self.opened.assert_called_once()

    def test_new_version_blocked(self):
        real = os.replace

        def replace(src, dst):
            if src.endswith(".new"):
                raise PermissionError("in use")
            real(src, dst)
        with mock.patch.object(updater.os, "replace", replace), self.assertRaises(PermissionError):
            self.apply()
        self.assertEqual(self.read(self.exe), b"current version")
        self.opened.assert_not_called()

    def test_damaged_download(self):
        with self.assertRaises(ValueError):
            self.apply(sha="0" * 64)
        self.assertEqual(self.read(self.exe), b"current version")
        self.assertFalse(os.path.exists(self.exe + ".new"))
        self.opened.assert_not_called()


if __name__ == "__main__":
    unittest.main()
