"""Saved files survive damage (server/savefile.py): the server's db.json and the launcher's config.json go back to
their last good copy. And the server's text log: dated lines, limited size."""
import json
import logging
import os
import re
import tempfile
import threading
import unittest
from unittest import mock

import _paths  # noqa: F401
import core
import savefile
import server


def busy_for(times):
    """An os.replace or open that Windows refuses that many times, as when another program has the file."""
    left = [times]

    def wrap(real):
        def call(*a, **k):
            if left[0]:
                left[0] -= 1
                raise PermissionError(13, "busy")
            return real(*a, **k)
        return call
    return wrap


class Folder(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.dir = tmp.name
        logging.getLogger("crimesight").setLevel(logging.CRITICAL)
        self.addCleanup(logging.getLogger("crimesight").setLevel, logging.NOTSET)

    def path(self, name):
        return os.path.join(self.dir, name)

    def write(self, name, data):
        with open(self.path(name), "wb") as f:
            f.write(data)

    def read(self, name):
        with open(self.path(name), encoding="utf-8") as f:
            return json.load(f)


class SaveFile(Folder):
    def setUp(self):
        super().setUp()
        self.file = self.path("db.json")
        savefile.save(self.file, {"n": 1})
        savefile.save(self.file, {"n": 2})

    def test_keeps_the_copy_before(self):
        self.assertEqual((self.read("db.json"), self.read("db.json.bak")), ({"n": 2}, {"n": 1}))
        self.assertEqual(sorted(os.listdir(self.dir)), ["db.json", "db.json.bak"])      # nothing else left behind

    def test_damaged_file(self):
        for damage in (b"", b'{"n": ', b"\0" * 50, b"\xff\xfe\x00", b"null"):
            self.write("db.json", damage)
            self.assertEqual(savefile.load(self.file), {"n": 1}, damage)
            self.assertEqual(self.read("db.json"), {"n": 1})                            # back in its place

    def test_both_damaged(self):
        self.write("db.json", b"")
        self.write("db.json.bak", b"")
        with self.assertRaises(ValueError):              # never taken for an empty one, which would wipe everything
            savefile.load(self.file)

    def test_deleted_on_purpose(self):
        os.remove(self.file)
        with self.assertRaises(OSError):
            savefile.load(self.file)

    def test_busy_file(self):
        p = self.path("a.json")
        savefile.save(p, {"n": 1})
        for write in (savefile.save, core._write_json, core._write_json_if_changed):
            with mock.patch("os.replace", busy_for(3)(os.replace)):
                write(p, {"n": write.__name__})
            self.assertEqual(savefile.load(p), {"n": write.__name__})
        with mock.patch("builtins.open", busy_for(3)(open)):
            self.assertEqual(savefile.load(p), {"n": "_write_json_if_changed"})
        with mock.patch.object(savefile, "BUSY_SECONDS", 0.1), mock.patch("os.replace", busy_for(999)(os.replace)), \
                self.assertRaises(PermissionError):
            core._write_json(p, {})                         # busy for good: whoever saves is told

    def test_two_at_once(self):
        p, failed = self.path("a.json"), []
        savefile.save(p, {"n": 0})

        def work():
            try:
                for n in range(40):
                    savefile.save(p, {"n": n})
                    savefile.load(p)
            except (OSError, ValueError) as e:
                failed.append(e)
        both = [threading.Thread(target=work) for _ in range(3)]
        for t in both:
            t.start()
        for t in both:
            t.join()
        self.assertEqual(failed, [])

    def test_saves_even_without_a_copy(self):
        with mock.patch.object(savefile, "_copy", side_effect=PermissionError):
            savefile.save(self.file, {"n": 3})
        self.assertEqual(self.read("db.json"), {"n": 3})


class Users(Folder):
    def test_progress(self):
        st = server.Store(self.path("db.json"))
        st.user("p1")["name"] = "Ann"
        st.save()
        st.save()
        self.write("db.json", b"")
        self.assertEqual(server.Store(self.path("db.json")).user("p1")["name"], "Ann")

    def test_settings(self):
        with mock.patch.object(core, "app_dir", lambda: self.dir):
            for port in (1, 2):
                core.write_config({"port": port, "roster_v": 3})
            self.write("config.json", b'{"port"')
            self.assertEqual(core.load_config()["port"], 1)

    def test_reset_profile_leaves_no_copy(self):
        sid = "76561190000000001"
        pid, _ = server.derived_ids(3, sid)
        with mock.patch.object(core, "app_dir", lambda: self.dir), mock.patch.object(core, "server_list", lambda c: []), \
                mock.patch.dict(os.environ):
            st = core._store()
            core._local_user(st, sid)["name"] = "OldName"
            st.save()
            st.save()
            for name in ("server.log", "server.log.1"):
                self.write(os.path.join("data", name), b"OldName")
            core.reset_profile({}, sid)
            self.assertEqual(core._store().user(pid)["name"], "")
        for folder, _, names in os.walk(self.dir):
            for name in names:
                with open(os.path.join(folder, name), "rb") as f:
                    self.assertNotIn(b"OldName", f.read(), name)


class ServerLog(Folder):
    def setUp(self):
        super().setUp()
        root = logging.getLogger()
        before, level = root.handlers[:], root.level
        root.handlers[:] = []

        def back():
            for h in root.handlers:
                h.close()
            root.handlers[:] = before
            root.setLevel(level)
        self.addCleanup(back)
        self.log = logging.getLogger("test_server_log")

    def lines(self, name="server.log"):
        with open(self.path(name), encoding="utf-8") as f:
            return f.read().splitlines()

    def start(self):
        with mock.patch.object(server.sys, "stderr", None), mock.patch.object(server, "LOG_MAX_BYTES", 2000):
            server.setup_logging(self.dir)

    def test_date_and_level(self):
        self.start()
        self.log.warning("hello")
        self.assertTrue(re.fullmatch(r"\d{4}-\d\d-\d\d \d\d:\d\d:\d\d WARNING hello", self.lines()[-1]))

    def test_size(self):
        self.start()
        for i in range(500):
            self.log.info("line %d", i)
        self.assertEqual(sorted(os.listdir(self.dir)), ["server.log", "server.log.1"])
        self.assertTrue(all(os.path.getsize(self.path(n)) <= 2100 for n in os.listdir(self.dir)))
        self.assertTrue(self.lines()[-1].endswith("line 499"))

    def test_log_open_elsewhere(self):
        self.start()
        with mock.patch.object(server.os, "replace", side_effect=PermissionError):
            for i in range(200):
                self.log.info("line %d", i)
        self.assertEqual(len(self.lines()), 200)         # nothing lost


if __name__ == "__main__":
    unittest.main()
