"""Players' mods and models on a standalone server: each player's go once they are gone (server.py _mods_kept and
_mods_cleanup), and a player's new offer replaces the one they made before (modroom.py, modelroom.py)."""
import asyncio
import hashlib
import io
import json
import os
import shutil
import socket
import tempfile
import time
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import core
import i18n
import modelpack
import modelroom
import modpack
import modroom
import server
import sessions
from PIL import Image

GONE = server.IDLE_RESET + 1
UNLOCKED = {"mod_locks": types.SimpleNamespace(get=lambda room: None), "suspended_room": lambda pid: ""}    # a hub's


def room(members, phase="playing", recorded=False):
    return types.SimpleNamespace(members={p: {} for p in members}, phase=phase, recorded=recorded)


def app(rooms=(), connected=(), seen=None):
    hub = types.SimpleNamespace(sessions=[types.SimpleNamespace(player_id=p) for p in connected],
                                rooms={str(i): r for i, r in enumerate(rooms)},
                                seen={p: time.time() - ago for p, ago in (seen or {}).items()})
    return {"hub": hub}


class ModsKept(unittest.TestCase):
    def test_gone_with_no_seat(self):
        self.assertFalse(server._mods_kept(app(seen={"a": GONE}), "a"))

    def test_connected(self):
        self.assertTrue(server._mods_kept(app(connected=["a"]), "a"))

    def test_left_recently(self):
        self.assertTrue(server._mods_kept(app(seen={"a": 5}), "a"))

    def test_others_connected_do_not_keep_them(self):
        self.assertFalse(server._mods_kept(app(connected=["b"], seen={"a": GONE}), "a"))

    def test_seat_in_a_match_going(self):
        self.assertTrue(server._mods_kept(app([room(["a", "b"])], seen={"a": GONE}), "a"))

    def test_seat_in_a_match_over(self):
        self.assertFalse(server._mods_kept(app([room(["a"], phase="ended")], seen={"a": GONE}), "a"))
        self.assertFalse(server._mods_kept(app([room(["a"], recorded=True)], seen={"a": GONE}), "a"))


def pack_of(tmp, *names):
    """A pack with one mod per name, each with one stamp."""
    folders = []
    for n in names:
        d = os.path.join(tmp, "src", n, "stamps")
        os.makedirs(d, exist_ok=True)
        buf = io.BytesIO()
        Image.new("RGBA", (64, 64), (len(n) * 40 % 255, 0, 0, 255)).save(buf, "PNG")
        with open(os.path.join(d, "s.png"), "wb") as f:
            f.write(buf.getvalue())
        folders.append(os.path.dirname(d))
    return modpack.pack(modpack.room_set([modpack.load_mod(f, "owner") for f in folders]))


class ModRoomPlayers(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.room = modroom.ModRoom(offers_dir=os.path.join(self.tmp, "offers"), auto_accept=True)

    def tearDown(self):
        shutil.rmtree(self.tmp, ignore_errors=True)

    def uids(self):
        return sorted(m["name"] for m in self.room.rs["mods"])

    def test_drop_only_that_player(self):
        self.assertEqual(self.room.offer(pack_of(self.tmp, "a1"), "Ann", "pa"), "accepted")
        self.assertEqual(self.room.offer(pack_of(self.tmp, "b1"), "Ben", "pb"), "accepted")
        self.assertEqual(self.room.owners(), {"pa", "pb"})
        self.assertEqual(self.room.drop_players({"pa"}), ["Ann"])
        self.assertEqual(self.uids(), ["b1"])
        self.assertEqual(self.room.drop_players({"pa"}), [])

    def test_new_offer_replaces_the_old_one(self):
        self.room.offer(pack_of(self.tmp, "a1"), "Ann", "pa")
        self.assertEqual(self.room.offer(pack_of(self.tmp, "a1", "a2"), "Ann", "pa"), "accepted")
        self.assertEqual(self.uids(), ["a1", "a2"])
        self.assertEqual(len(self.room.accepted), 1)
        self.room.offer(pack_of(self.tmp, "a2"), "Ann", "pa")
        self.assertEqual(self.uids(), ["a2"])

    def test_replaced_offer_stays_accepted_when_the_host_decides(self):
        self.room.auto_accept = False
        self.assertEqual(self.room.offer(pack_of(self.tmp, "a1"), "Ann", "pa"), "pending")
        self.room.answer(self.room.pending_list()[0]["id"], True)
        self.assertEqual(self.room.offer(pack_of(self.tmp, "a1", "a2"), "Ann", "pa"), "accepted")
        self.assertEqual(self.uids(), ["a1", "a2"])


class EditedMods(unittest.TestCase):
    """An edited mod keeps its id (it depends on its folder only): its contents tell it from the room's version."""
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)
        pack_of(self.tmp, "a1")
        self.folder = os.path.join(self.tmp, "src", "a1")

    def own(self, text):
        modpack.set_text(self.folder, "s", text)
        return modpack.room_set([modpack.load_mod(self.folder, "owner")])

    def test_a_new_message_changes_the_digest_not_the_id(self):
        old, new = self.own("hello"), self.own("bye")
        self.assertEqual(list(modpack.mod_digests(old)), list(modpack.mod_digests(new)))
        self.assertNotEqual(modpack.mod_digests(old), modpack.mod_digests(new))
        self.assertEqual(modpack.mod_digests(new), modpack.mod_digests(self.own("bye")))

    def test_the_servers_summary_has_the_same_digest(self):
        room = modroom.ModRoom(offers_dir=os.path.join(self.tmp, "offers"), auto_accept=True)
        own = self.own("hello")
        room.offer(modpack.pack(own), "Ann", "pa")
        self.assertEqual({m["uid"]: m["hash"] for m in modpack.summary(room.rs)["mods"]}, modpack.mod_digests(own))

    def test_the_edited_version_replaces_the_one_in_the_room(self):
        room = modroom.ModRoom(offers_dir=os.path.join(self.tmp, "offers"), auto_accept=True)
        room.offer(modpack.pack(self.own("hello")), "Ann", "pa")
        self.assertEqual(room.offer(modpack.pack(self.own("bye")), "Ann", "pa"), "accepted")
        self.assertEqual([s["text"] for s in room.rs["stamps"]], ["bye"])

    def test_launcher_sees_what_to_offer(self):
        old, new = self.own("hello"), self.own("bye")
        uid = next(iter(modpack.mod_digests(new)))
        self.assertEqual(sessions._own_changed(new, modpack.mod_digests(old)), [uid])     # changed
        self.assertEqual(sessions._own_changed(new, modpack.mod_digests(new)), [])        # the same
        self.assertEqual(sessions._own_changed(new, {}), [uid])                           # not in the room
        self.assertEqual(sessions._own_changed(new, {uid: ""}), [])                       # none of its images in the room


class ModelFilesHere(unittest.TestCase):
    def test_files_on_this_pc_are_told_by_contents_not_name(self):
        tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, tmp, True)
        kept, other = b"kept model", b"same name, other model"
        with open(os.path.join(tmp, hashlib.sha256(kept).hexdigest() + ".glb"), "wb") as f:
            f.write(kept)
        with open(os.path.join(tmp, hashlib.sha256(other).hexdigest() + ".glb"), "wb") as f:
            f.write(b"a file with that name but other contents")
        ms = {"files": {hashlib.sha256(kept).hexdigest(): {}, hashlib.sha256(other).hexdigest(): {}}}
        with mock.patch.object(core, "temp_models_dir", return_value=tmp),                 mock.patch.object(core, "my_model_set", return_value={"files": {}}):
            self.assertEqual(core.models_missing(ms), [hashlib.sha256(other).hexdigest()])


class JoinCheck(unittest.TestCase):
    """Joining a room from the game's room list (sessions._join_check): the game joins at once when the room has
    nothing new; otherwise it asks in the game, and with Yes the launcher downloads before the game joins."""
    MODS = {"hash": "room", "stamps": 2, "avatars": 0, "mods": [{"uid": "u1", "name": "Ann's", "stamps": 2, "avatars": 0}]}

    def setUp(self):
        self.gd = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.gd, True)
        self.cur = {"mods": modpack.room_set([]), "models": {"hash": ""}, "hold": 0.0, "busy": False,
                    "stages": "", "stage_have": {"Stage_CSR_mine": "h0"}}
        self.info = {}
        for name, kw in (("server_info", {"side_effect": lambda *a, **k: self.info}),
                         ("download_mods", {"return_value": dict(modpack.room_set([]), hash="room")}),
                         ("write_live", {}), ("install_models", {}), ("models_missing", {"return_value": []}),
                         ("room_model_list", {"return_value": {"files": {}}}),
                         ("my_room_set", {"return_value": modpack.room_set([])}),
                         ("download_models", {"return_value": {"hash": "rm", "swaps": {}, "anims": {}, "files": {}}})):
            patcher = mock.patch.object(core, name, **kw)
            setattr(self, name, patcher.start())
            self.addCleanup(patcher.stop)
        self.logs = []
        ctx = types.SimpleNamespace(log=self.logs.append)
        self.stages_apply = mock.Mock()
        live = mock.patch.object(core, "live_mode", return_value=True)
        live.start()
        self.addCleanup(live.stop)
        self.stop = sessions._join_check(ctx, {"game_dir": self.gd}, "http://x", "", "765", self.cur, self.stages_apply)
        self.addCleanup(self.stop.set)

    def ask(self, rid="1", room="r1"):
        with open(os.path.join(core.live_dir(self.gd), "join_check.json"), "w", encoding="utf-8") as f:
            json.dump({"id": rid, "room": room}, f)

    def reply(self, state, rid="1"):
        path = os.path.join(core.live_dir(self.gd), "join_reply.json")
        for _ in range(50):
            try:
                with open(path, encoding="utf-8") as f:
                    r = json.load(f)
                if r["id"] == rid and r["state"] == state:
                    return r
            except (OSError, ValueError):
                pass
            time.sleep(0.1)
        self.fail("no %r reply" % state)

    def answer(self, yes, rid="1"):
        with open(os.path.join(core.live_dir(self.gd), "join_answer.json"), "w", encoding="utf-8") as f:
            json.dump({"id": rid, "accept": yes}, f)

    def test_the_game_knows_the_launcher_checks(self):
        self.assertTrue(os.path.exists(os.path.join(core.live_dir(self.gd), "join_on")))

    def test_nothing_new_joins_at_once(self):
        self.ask()
        self.reply("go")
        self.assertEqual(self.server_info.call_args_list[0].kwargs, {"steam_id": "765", "room": "r1"})
        self.assertEqual(self.server_info.call_args.kwargs, {"steam_id": "765", "room": "r1", "join": True})
        self.download_mods.assert_not_called()

    def test_waits_for_the_room_to_get_yours(self):
        """The room's players haven't loaded your mods yet: a window waits, then the game joins."""
        self.info = {"ready": False}
        self.ask()
        self.assertEqual(self.reply("wait")["body"], i18n.t("join_wait_room"))
        self.info = {"ready": True}
        self.reply("go")

    def test_watching_doesnt_wait(self):
        """A spectator brings nothing to the room: they don't count as joining it."""
        self.info = {"ready": False}
        with open(os.path.join(core.live_dir(self.gd), "join_check.json"), "w", encoding="utf-8") as f:
            json.dump({"id": "1", "room": "r1", "watch": True}, f)
        self.reply("go")
        self.assertFalse(any(c.kwargs.get("join") for c in self.server_info.call_args_list))

    def test_new_stamps_ask_then_download(self):
        self.info = {"mods": self.MODS}
        self.ask()
        self.assertIn("Ann's", self.reply("ask")["body"])
        self.download_mods.assert_not_called()
        self.answer(True)
        self.reply("go")
        self.assertEqual(self.download_mods.call_args.kwargs, {"steam_id": "765", "room": "r1"})
        self.write_live.assert_called_once()
        self.assertGreater(self.cur["hold"], time.time())

    def test_no_keeps_you_out(self):
        self.info = {"mods": self.MODS}
        self.ask()
        self.reply("ask")
        self.answer(False)
        time.sleep(0.8)
        self.download_mods.assert_not_called()
        self.assertEqual(self.cur["mods"]["hash"], "")

    def test_new_stages_ask_with_their_names_then_get_ready(self):
        self.info = {"stages": {"hash": "k1", "list": [{"id": "Stage_CSR_mine", "name": "Mine", "hash": "h0"},
                                                       {"id": "Stage_CSR_dock", "name": "Docks", "hash": "h1"}]}}
        self.ask()
        body = self.reply("ask")["body"]
        self.assertIn("Docks", body)
        self.assertNotIn("Mine", body)                   # already in the game
        self.stages_apply.assert_not_called()
        self.answer(True)
        self.reply("go")
        self.stages_apply.assert_called_once_with("r1")

    def test_fewer_stages_join_without_asking(self):
        self.cur["stages"] = "k0"
        self.info = {"stages": {"hash": "k1", "list": [{"id": "Stage_CSR_mine", "name": "Mine", "hash": "h0"}]}}
        self.ask()
        self.reply("go")
        self.stages_apply.assert_called_once_with("r1")

    def test_model_swaps_with_nothing_to_download_join_without_asking(self):
        self.info = {"models": {"hash": "rm", "models": 0, "anims": 0}}
        self.ask()
        self.reply("go")
        self.install_models.assert_called_once()
        self.assertEqual(self.cur["models"]["hash"], "rm")

    def test_new_model_files_ask_with_their_size(self):
        self.info = {"models": {"hash": "rm", "models": 1, "anims": 0}}
        self.room_model_list.return_value = {"files": {"a": {"size": 5_000_000}}}
        self.models_missing.return_value = ["a"]
        self.ask()
        self.assertIn("5.0", self.reply("ask")["body"])

    def test_one_line_with_everything_downloaded(self):
        """Stamps, 3D models and scenarios of a room: one line in the log, with what is new here added up."""
        def png(mb):
            return {"png": bytes([mb]) * mb * 1_000_000}
        new = dict(modpack.room_set([]), hash="room", stamps=[png(1), png(2)], avatars=[png(3)])
        for name, info, yours, want in (("all", {"mods": self.MODS, "models": {"hash": "rm", "models": 1}}, [], "11.0"),
                                        ("you have one", {"mods": self.MODS, "models": {"hash": "rm", "models": 1}}, [png(3)], "8.0"),
                                        ("no models", {"mods": self.MODS}, [], "6.0"),
                                        ("a scenario", {"stages": {"hash": "k", "list": [{"id": "s", "name": "S", "hash": "h"}]}},
                                         [], "0.1")):
            with self.subTest(name):
                self.logs.clear()
                self.cur.update(mods=modpack.room_set([]), models={"hash": ""}, stages="")
                self.info = dict(info, seat=True)
                self.download_mods.return_value = new
                self.my_room_set.return_value = dict(modpack.room_set([]), avatars=yours)
                self.download_models.side_effect = lambda *a, progress, **k: progress(5_000_000) or {"hash": "rm"}
                self.ask(rid=name)
                self.reply("go", rid=name)
                self.assertEqual(self.logs, [i18n.t("mods_downloading", mb=want)])

    def test_back_to_a_match_of_yours_downloads_without_asking(self):
        """A match keeps your seat (async): you already said yes to its mods. The game is told to wait for them."""
        self.info = {"mods": self.MODS, "seat": True}
        said = []
        real = core.join_reply
        with mock.patch.object(core, "join_reply", side_effect=lambda *a, **k: (said.append(a[2]), real(*a, **k))):
            self.ask()
            self.reply("go")
        self.assertEqual(said, ["wait", "go"])
        self.download_mods.assert_called_once()

    def test_a_failure_is_told_in_the_game(self):
        self.info = {"mods": self.MODS}
        self.download_mods.side_effect = ValueError("broken")
        self.ask()
        self.reply("ask")
        self.answer(True)
        self.assertIn("broken", self.reply("fail")["body"])


class OwnChanges(unittest.TestCase):
    """On someone else's server, the mods you change while you're there go to it (sessions._own_changes_watcher)."""
    def setUp(self):
        self.mods, self.models, self.told, self.logs = {"hash": "m1"}, {"hash": "o1"}, [], []
        for name, kw in (("live_mode", {"return_value": True}), ("steam_account", {"return_value": ("765", "Ann")}),
                         ("my_room_set", {"side_effect": lambda cfg: self.mods}),
                         ("my_model_set", {"side_effect": lambda: self.models}),
                         ("offer_mods", {"return_value": "accepted"}),
                         ("offer_models", {"return_value": ("accepted", "oid", [])})):
            p = mock.patch.object(core, name, **kw)
            setattr(self, name, p.start())
            self.addCleanup(p.stop)
        self.cur = {"mods": {"hash": "m1"}, "models": {"hash": "o1"}}

    def watcher(self, sent=("m1", "o1")):
        ctx = types.SimpleNamespace(log=self.logs.append, mods_waiting=lambda: self.told.append(1))
        return sessions._own_changes_watcher(ctx, {"game_dir": "g"}, "http://x", "", self.cur, "765", sent, self.cur)

    def test_only_what_changed_goes(self):
        check = self.watcher()
        check()
        self.assertFalse(self.offer_mods.called or self.offer_models.called or self.told)
        self.mods = {"hash": "m2"}
        check()
        check()
        self.offer_mods.assert_called_once()
        self.offer_models.assert_not_called()
        self.models = {"hash": "o2"}
        check()
        self.assertEqual(self.cur["offer"], ("oid", self.models))        # its files are uploaded next
        self.assertEqual(len(self.told), 2)

    def test_models_wait_for_the_upload_going_on(self):
        check = self.watcher()
        self.models, self.cur["uploading"] = {"hash": "o2"}, True
        check()
        self.offer_models.assert_not_called()
        self.cur["uploading"] = False
        check()
        self.offer_models.assert_called_once()

    def test_none_left_takes_back_what_the_server_kept(self):
        self.mods = {"hash": ""}
        self.watcher(("", "o1"))()
        self.offer_mods.assert_called_once()

    def test_a_failure_is_said_once_and_tried_again_later(self):
        check = self.watcher()
        self.mods, self.offer_mods.side_effect = {"hash": "m2"}, ValueError("down")
        now = time.time()
        for later in (0, 1, 31, 62):
            with mock.patch.object(sessions.time, "time", return_value=now + later):
                check()
        self.assertEqual(self.offer_mods.call_count, 3)
        self.assertEqual(len(self.logs), 1)


class SharedLog(unittest.TestCase):
    """The log's line for the mods shared in a room (sessions._log_shared)."""
    def setUp(self):
        self.logs = []
        self.ctx = types.SimpleNamespace(log=self.logs.append)
        self.cur = {"mods": {"hash": ""}, "models": {"hash": ""}, "stages": ""}
        p = mock.patch.object(sessions, "t", lambda key, **kw: " ".join([key, *(str(v) for v in kw.values())]))
        p.start()
        self.addCleanup(p.stop)

    @staticmethod
    def player(name, own=False, hash="h", **n):
        return {"name": name, "own": own, "hash": hash, **n}

    def log(self, *players, room="ABCDEF", mods=""):
        self.logs.clear()
        info = {"mods": {"hash": mods}}
        if room:
            info["shared"] = {"room": room, "players": list(players)}
        sessions._log_shared(self.ctx, self.cur, info)
        return list(self.logs)

    def test_yours_is_one_line_for_each_room(self):
        me = self.player("Ann", True, stamps=3, avatars=0, stages=1)
        line = ["mods_shared ABCDEF shared_n_stamps 3, shared_n_stages 1"]
        self.assertEqual(self.log(me), line)
        self.assertEqual(self.log(me), [])
        self.assertEqual(self.log(self.player("Ann", True, "h2", stamps=4)), ["mods_shared ABCDEF shared_n_stamps 4"])
        self.assertEqual(self.log(room=None), [])
        self.assertEqual(self.log(me), line)                                # went out and in again

    def test_others_once_your_game_has_them(self):
        ben = self.player("Ben", models=2)
        self.assertEqual(self.log(ben, mods="room"), [])                    # still to be downloaded
        self.cur["mods"] = {"hash": "room"}
        self.assertEqual(self.log(ben, mods="room"), ["mods_shared_by Ben shared_n_models 2"])
        self.assertEqual(self.log(ben, mods="room"), [])


class YourServer(unittest.TestCase):
    """Play solo and hosting against a real server: your changes reach your game while the room lets them, and a match
    keeps what it started with, also after you delete the files (sessions, server/modlock.py)."""
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)
        self.model = os.path.join(self.tmp, "own.glb")
        self.live = []
        for target, name, kw in ((core, "app_dir", {"return_value": self.tmp}), (core, "live_mode", {"return_value": True}),
                                 (core, "write_live", {"side_effect": lambda rs, gd: self.live.append(rs)}),
                                 (core, "install_models", {}), (core, "characters", {"return_value": []}),
                                 (core, "room_models", {"new": None}),
                                 (core, "my_room_set", {"side_effect": lambda cfg: self.own}),
                                 (core, "my_model_set", {"side_effect": self.models}),
                                 (modelpack, "check_file", {}), (server.cscrypto, "_keys", {"new": lambda: None})):
            p = mock.patch.object(target, name, **kw)
            p.start()
            self.addCleanup(p.stop)
        self.mod(b"one", "a1")
        with socket.socket() as s:
            s.bind(("127.0.0.1", 0))
            port = s.getsockname()[1]
        self.srv = server.BackgroundServer(port=port, release="dev", data_dir=os.path.join(self.tmp, "data"),
                                           mods=self.own["mods"], owner="765", player_mods="ignore").start()
        self.addCleanup(self.srv.stop)
        self.srv.models.set_base(core.session_models(core.my_model_set()))
        cur = {"mods": self.own, "models": self.srv.models.local(), "hold": 0.0, "busy": False}
        self.cur, self.waits, self.logs = cur, [], []
        ctx = types.SimpleNamespace(log=self.logs.append, mods_locked=self.waits.append)
        cfg, url = {"game_dir": self.tmp}, f"http://127.0.0.1:{port}"
        self.check = sessions._both(sessions._host_offers_watcher(ctx, cfg, self.srv),
                                    sessions._room_watcher(ctx, cfg, url, "", cur, "765"),
                                    sessions._room_models_watcher(ctx, cfg, url, "", cur, "765"))

    def mod(self, model, *stamps):
        folder = tempfile.mkdtemp(dir=self.tmp)
        pack_of(folder, *stamps)
        self.own = modpack.room_set([modpack.load_mod(os.path.join(folder, "src", s), "765") for s in stamps])
        if model:
            with open(self.model, "wb") as f:
                f.write(model)
        elif os.path.exists(self.model):
            os.remove(self.model)

    def models(self):
        ms = modelpack.empty()
        if os.path.exists(self.model):
            sha = core._sha256_file(self.model)
            ms["files"][sha] = {"kind": "model", "size": os.path.getsize(self.model), "name": "own", "path": self.model}
            ms["swaps"]["PawnTypeData_A"] = modelpack.FILE_PREFIX + sha
        ms["hash"] = modelpack.set_hash(ms)
        return ms

    def game_has(self):
        data = [open(f["path"], "rb").read() for f in self.cur["models"]["files"].values()]
        return [m["name"] for m in self.cur["mods"]["mods"]], data

    def on_server(self, fn):
        async def go():
            fn()
            self.srv.app["hub"].mod_locks.update_all()
        asyncio.run_coroutine_threadsafe(go(), self.srv.loop).result(5)

    def test_a_match_keeps_them_and_the_room_does_not(self):
        hub = self.srv.app["hub"]
        pid = server.derived_ids(3, "765")[0]
        sess = mock.Mock(player_id=pid, subs={}, room=None, replay=None, watching=None, remote="127.0.0.1")
        sess.name = "Ann"
        room = server.match.Room(hub, "000001", sess)

        def create():
            hub.rooms[room.id] = room
            hub.sessions.add(sess)
            room.join(sess)
        self.on_server(create)
        self.check()
        self.assertEqual(self.game_has(), (["a1"], [b"one"]))
        shared = sessions.t("mods_shared", room=room.id, what="%s, %s" % (sessions.t("shared_n_stamps", n=1),
                                                                          sessions.t("shared_n_models", n=1)))
        self.assertEqual(self.logs, [shared])
        self.mod(b"two!", "a2")                                             # in the room: right away
        self.check()
        self.assertEqual(self.game_has(), (["a2"], [b"two!"]))
        self.assertEqual(self.waits, [])
        self.on_server(lambda: setattr(room, "phase", "command"))
        self.mod(None)                                                      # everything deleted mid-match
        self.check()
        self.check()
        self.assertEqual(self.game_has(), (["a2"], [b"two!"]))
        self.assertEqual(self.waits, ["match"])
        self.on_server(lambda: setattr(room, "phase", "lobby"))
        self.check()
        self.assertEqual(self.game_has(), ([], []))
        self.assertEqual(self.waits, ["match", ""])
        self.assertEqual(set(self.logs), {shared})                          # nothing else to say in a room

    def test_a_kind_switched_off_is_not_shared(self):
        """Mods > Avatars off: the server used to load the whole folder, with the kind you had turned off."""
        mods = [dict(m, stamps=[]) for m in self.own["mods"]]
        self.assertEqual(modroom.ModRoom(mods).rs["hash"], "")


class BackWithoutThePlugin(unittest.TestCase):
    """You played on someone else's server with your mods, removed BepInEx and came back: the server drops what it still
    had of yours (sessions._own_changes_watcher), except in a room that is locked (server/modlock.py)."""
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)
        self.live = True
        for target, name, kw in ((core, "live_mode", {"side_effect": lambda gd: self.live}),
                                 (core, "steam_account", {"return_value": ("765", "Ann")}),
                                 (core, "my_mods", {"side_effect": lambda cfg: self.mine}),
                                 (core, "my_model_set", {"side_effect": lambda: self.models}),
                                 (modelpack, "check_file", {}), (server.cscrypto, "_keys", {"new": lambda: None})):
            p = mock.patch.object(target, name, **kw)
            p.start()
            self.addCleanup(p.stop)
        pack_of(self.tmp, "a1")
        self.mine = [dict(modpack.load_mod(os.path.join(self.tmp, "src", "a1"), "765"), stamps_on=True, avatars_on=True)]
        path = os.path.join(self.tmp, "own.glb")
        with open(path, "wb") as f:
            f.write(b"one")
        sha = core._sha256_file(path)
        self.models = dict(modelpack.empty(), swaps={"PawnTypeData_A": modelpack.FILE_PREFIX + sha},
                           files={sha: {"kind": "model", "size": 3, "name": "own", "path": path}})
        self.models["hash"] = modelpack.set_hash(self.models)
        self.cfg = {"game_dir": self.tmp}

    def serve(self, **kw):
        """That server, with your mods on it from before."""
        with socket.socket() as s:
            s.bind(("127.0.0.1", 0))
            port = s.getsockname()[1]
        self.srv = server.BackgroundServer(port=port, release="dev", data_dir=os.path.join(self.tmp, "data"), **kw).start()
        self.addCleanup(self.srv.stop)
        self.url = f"http://127.0.0.1:{port}"
        core.offer_mods(self.url, "", core.my_room_set(self.cfg), "Ann", "765")
        _, oid, need = core.offer_models(self.url, "", self.models, "Ann", "765")
        for room in (self.srv.room, self.srv.models):            # a friend's launcher takes them
            for off in room.pending_list():
                room.answer(off["id"], True)
        core.upload_models(self.url, "", oid, self.models, need or list(self.models["files"]))
        self.assertEqual(self.has(), (["a1"], 1))

    def has(self, who="765"):
        """What that player sees: (the mods, how many characters with another model)."""
        info = core.server_info(self.url, steam_id=who)
        return [m["name"] for m in (info.get("mods") or {}).get("mods", [])], (info.get("models") or {}).get("models", 0)

    def come_back(self):
        """You join, up to opening the game; then the watchers' first check. Returns how much was downloaded."""
        got = []

        def play(ctx, gd, url, steam_id, rs, watch, server):
            watch()
        with mock.patch.multiple(sessions, _play=play, _stages=mock.Mock(), _roster_watcher=mock.Mock(),
                                 _join_check=mock.Mock(), _room_watcher=mock.Mock(), _room_models_watcher=mock.Mock(),
                                 _presence_watcher=mock.Mock(), _session_mods_end=mock.Mock()), \
                mock.patch.object(core, "room_models", None), mock.patch.object(core, "public_ip", return_value=""), \
                mock.patch.object(core, "save_config"), mock.patch.object(core, "same_release", return_value=True), \
                mock.patch.object(core, "sync_profile", return_value={"w": 0, "l": 0, "d": 0}), \
                mock.patch.object(core, "app_dir", return_value=self.tmp), \
                mock.patch.object(core, "download_mods", side_effect=lambda *a, **k: got.append("mods") or self.mine_set), \
                mock.patch.object(core, "download_models", side_effect=lambda *a, **k: got.append("models") or self.models):
            self.mine_set = core.my_room_set(self.cfg)
            sessions.join(types.SimpleNamespace(log=lambda *a: None), self.cfg, "765", self.url, "")
        return got

    def test_the_server_drops_them(self):
        for name, kw in (("public", {"player_mods": "accept", "idle_reset": True}), ("friend", {"player_mods": "ask"})):
            with self.subTest(name):
                self.live = True
                self.serve(**kw)
                self.come_back()
                self.assertEqual(self.has(), (["a1"], 1))         # with BepInEx they stay
                self.live = False
                self.assertEqual(self.come_back(), [])            # nothing to download: it couldn't be used
                self.assertEqual(self.has(), ([], 0))
                self.assertFalse(self.srv.room.owners() | self.srv.models.owners())

    def on_server(self, fn):
        async def go():
            fn()
            self.srv.app["hub"].mod_locks.update_all()
        asyncio.run_coroutine_threadsafe(go(), self.srv.loop).result(5)

    def test_a_match_keeps_them(self):
        self.serve(player_mods="accept", idle_reset=True)
        hub, players = self.srv.app["hub"], []
        for who in ("765", "766"):
            players.append(mock.Mock(player_id=server.derived_ids(3, who)[0], subs={}, room=None, replay=None,
                                     watching=None, remote="127.0.0.1"))
            players[-1].name = who
        ann, ben = players
        room = server.match.Room(hub, "000001", ben)

        def start():
            hub.rooms[room.id] = room
            hub.sessions.update(players)
            room.join(ben)
            room.join(ann)
            room.phase = "command"
        self.on_server(start)
        self.live = False
        self.come_back()
        self.on_server(lambda: None)
        self.assertEqual(self.has("766"), (["a1"], 1))            # Ben still sees them
        self.on_server(lambda: setattr(room, "phase", "lobby"))
        self.assertEqual(self.has("766"), (["a1"], 1))            # the match is over, but you're both still in the room

        def leave():
            room.members.pop(ann.player_id)
            room.sessions.pop(ann.player_id)
            hub.sessions.discard(ann)
        self.on_server(leave)
        self.assertEqual(self.has("766"), ([], 0))
        self.assertEqual(self.has(), ([], 0))


class ModelRoomPlayers(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.room = modelroom.ModelRoom(offers_dir=os.path.join(self.tmp, "offers"))

    def tearDown(self):
        shutil.rmtree(self.tmp, ignore_errors=True)

    def accept(self, oid, pid, shas):
        have = {}
        for s in shas:
            path = self.room.upload_path(s)
            open(path, "wb").close()
            have[s] = path
        ms = dict(modelpack.empty(), files={s: {} for s in shas})
        self.room.accepted[oid] = {"player": pid.upper(), "pid": pid, "ms": ms, "have": have}
        return have

    def test_drop_keeps_files_another_offer_uses(self):
        a = self.accept("a", "pa", ["1", "2"])
        self.accept("b", "pb", ["2"])
        self.assertEqual(self.room.drop_players({"pa"}), ["PA"])
        self.assertFalse(os.path.exists(a["1"]))
        self.assertTrue(os.path.exists(a["2"]))
        self.assertEqual(self.room.owners(), {"pb"})


class RoomWatcher(unittest.TestCase):
    """sessions._room_watcher: every check says what your game has (a room waits for its players to load a newcomer's
    mods), and right after joining it keeps the room's until the server sees you in it."""
    def setUp(self):
        self.cur = {"mods": dict(modpack.room_set([]), hash="m1"), "models": {"hash": "o1"}, "hold": 0.0, "busy": False}
        self.info = {"mods": {"hash": "m1"}}
        for name, kw in (("server_info", {"side_effect": lambda *a, **k: self.info}), ("live_mode", {"return_value": True}),
                         ("download_mods", {"return_value": dict(modpack.room_set([]), hash="m2")}), ("write_live", {}), ("my_room_set", {"return_value": modpack.room_set([])})):
            patcher = mock.patch.object(core, name, **kw)
            setattr(self, name, patcher.start())
            self.addCleanup(patcher.stop)
        self.check = sessions._room_watcher(types.SimpleNamespace(log=lambda *a: None), {"game_dir": "g"}, "http://x",
                                            "", self.cur, "765")

    def test_says_what_the_game_has(self):
        self.check()
        self.assertEqual(self.server_info.call_args.kwargs["loaded"], ("m1", "o1", True))
        self.assertIs(self.cur["info"], self.info)

    def test_new_ones_loaded_and_said_at_once(self):
        self.info = {"mods": {"hash": "m2"}}
        self.check()
        self.write_live.assert_called_once()
        self.assertEqual(self.server_info.call_args.kwargs["loaded"], ("m2", "o1", True))

    def test_one_line_for_what_someone_brings(self):
        """Someone comes in with stamps, a scenario and a model: one line; your own changes give none."""
        logs, img = [], {"png": b"x" * 2_000_000}
        ctx = types.SimpleNamespace(log=logs.append)
        models = sessions._room_models_watcher(ctx, {"game_dir": "g"}, "http://x", "", self.cur, "765")
        self.cur.update(stage_have={}, stage_own={"mine"})
        with mock.patch.multiple(core, install_models=mock.DEFAULT, room_models=None, download_models=mock.Mock(
                side_effect=lambda *a, progress, **k: progress(4_000_000) or {"hash": "o2"})):
            for info, yours, want in (
                    ({"mods": {"hash": "m2"}, "models": {"hash": "o2"},
                      "stages": {"hash": "k", "list": [{"id": "his", "name": "S", "hash": "h"}]}}, [], ["6.0"]),
                    ({"mods": {"hash": "m3"}, "models": {"hash": "o2"},
                      "stages": {"hash": "k2", "list": [{"id": "mine", "name": "S", "hash": "h"}]}}, [img], []),
                    ({"mods": {"hash": "m3"}, "models": {"hash": "o2"},
                      "stages": {"hash": "k3", "list": [{"id": "his", "name": "S", "hash": "h2"}]}}, [img], ["0.1"])):
                logs.clear()
                self.info = dict(info, in_room=True)
                self.cur["mods"] = dict(modpack.room_set([]), hash=self.cur["mods"]["hash"])
                self.my_room_set.return_value = dict(modpack.room_set([]), stamps=yours)
                self.download_mods.return_value = dict(modpack.room_set([]), hash=info["mods"]["hash"], stamps=[img])
                for _ in range(2):
                    self.check()
                    models()
                self.assertEqual(logs, [sessions.t("mods_downloading", mb=x) for x in want])

    def test_just_joined_keeps_the_rooms(self):
        self.cur["hold"] = time.time() + 60
        self.info = {"mods": {"hash": "m2"}, "in_room": False}           # outside a room as far as the server knows
        self.check()
        self.download_mods.assert_not_called()
        self.info["in_room"] = True
        self.check()
        self.assertEqual(self.cur["hold"], 0.0)
        self.download_mods.assert_called_once()


class HostModelsAdded(unittest.TestCase):
    """Host: a guest's 3D models are added without asking, like their stamps, if hot reload is on
    (sessions._host_offers_watcher)."""
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)
        self.room = modelroom.ModelRoom(offers_dir=os.path.join(self.tmp, "offers"))
        self.srv = types.SimpleNamespace(models=self.room, room=modroom.ModRoom())
        self.logs = []
        self.cfg = {"game_dir": self.tmp}
        self.ctx = types.SimpleNamespace(log=self.logs.append)

    def offer(self, pid="pa"):
        ms = dict(modelpack.empty(), swaps={"PawnTypeData_B": "PawnTypeData_E"})
        ms["hash"] = modelpack.set_hash(ms)
        return self.room.offer(modelpack.manifest(ms), pid.upper(), pid)

    def check(self, live=True):
        with mock.patch.object(core, "live_mode", return_value=live), \
                mock.patch.object(core, "my_model_set", return_value=modelpack.empty()), \
                mock.patch.object(core, "my_room_set", return_value=self.srv.room.rs):
            sessions._host_offers_watcher(self.ctx, self.cfg, self.srv)()

    def test_added_without_asking(self):
        status, oid, _ = self.offer()
        self.assertEqual(status, "pending")
        self.check()
        self.assertEqual(self.room.state(oid)[0], "accepted")
        self.assertEqual(self.room.pending_list(), [])

    def test_without_hot_reload_turned_down(self):
        _, oid, _ = self.offer()
        self.check(live=False)
        self.assertEqual(self.room.state(oid)[0], "rejected")


class NewCharactersUnticked(unittest.TestCase):
    """A character you add in the launcher starts unticked in the Character Selection wherever you are, mid-session
    too: as host or solo (your server's list) and in a room you created on someone else's server. Nothing else in the
    Selection changes (sessions._new_characters)."""
    def setUp(self):
        self.chars = [{"id": "aaaaaaaaaa"}]
        p = mock.patch.object(core, "characters", lambda: [dict(c) for c in self.chars])
        p.start()
        self.addCleanup(p.stop)

    def test_turn_off_touches_nothing_else(self):
        room = modelroom.ModelRoom()
        room.set_disabled(["orig:PawnTypeData_C"])
        self.assertEqual(room.turn_off({"bbbbbbbbbb"}), ["bbbbbbbbbb", "orig:PawnTypeData_C"])

    def test_only_the_ones_added_since(self):
        fresh = sessions._new_characters()
        self.assertEqual(fresh(), set())
        self.chars.append({"id": "bbbbbbbbbb"})
        self.assertEqual(fresh(), {"bbbbbbbbbb"})
        self.assertEqual(fresh(), set())

    def test_host(self):
        room = modelroom.ModelRoom()
        room.set_disabled(["orig:PawnTypeData_C"])
        srv = types.SimpleNamespace(models=room, room=modroom.ModRoom())
        with mock.patch.object(core, "live_mode", return_value=True), \
                mock.patch.object(core, "my_model_set", return_value=modelpack.empty()), \
                mock.patch.object(core, "my_room_set", return_value=srv.room.rs):
            check = sessions._host_offers_watcher(types.SimpleNamespace(log=lambda *a: None), {"game_dir": "g"}, srv)
            check()
            self.assertEqual(room.disabled, {"orig:PawnTypeData_C"})
            self.chars.append({"id": "bbbbbbbbbb"})
            check()
        self.assertEqual(room.disabled, {"orig:PawnTypeData_C", "bbbbbbbbbb"})

    def test_room_you_created(self):
        sent, started = [], []
        def select(url, pw, sid, ids, start):
            sent.append(sorted(ids))
            started.append(start)
            return sorted(ids)
        with mock.patch.object(core, "roster_state", return_value=(None, ["orig:PawnTypeData_C"], "R1", True)), \
                mock.patch.object(core, "roster_select", side_effect=select), \
                mock.patch.object(core, "roster_answer", return_value=None), \
                mock.patch.object(core, "load_config", return_value={"roster_disabled": ["orig:PawnTypeData_C"]}), \
                mock.patch.object(core, "room_models", None):
            check = sessions._roster_watcher(types.SimpleNamespace(log=lambda *a: None), {"game_dir": "g"},
                                             "http://x", "765", None)
            self.addCleanup(check.stop)
            check()
            self.assertEqual(sent, [["orig:PawnTypeData_C"]])           # the room starts with your saved choice
            self.chars.append({"id": "bbbbbbbbbb"})
            check()
        self.assertEqual(sent[-1], ["bbbbbbbbbb", "orig:PawnTypeData_C"])
        self.assertEqual(started, [True, False])

    def test_a_room_that_comes_back_gets_your_choice_again(self):
        now, sent = [("R1", True)], []
        with mock.patch.object(core, "roster_state", side_effect=lambda *a: (None, [], *now[0])), \
                mock.patch.object(core, "roster_select", side_effect=lambda *a: sent.append(a[4]) or []), \
                mock.patch.object(core, "roster_answer", return_value=None), \
                mock.patch.object(core, "load_config", return_value={}), \
                mock.patch.object(core, "room_models", None):
            check = sessions._roster_watcher(types.SimpleNamespace(log=lambda *a: None), {"game_dir": "g"}, "http://x", "765", None)
            check.stop()
            for state, times in ((("R1", True), 1), ((None, False), 1), (("R1", True), 1),        # a cut in between isn't a new room
                                 (("R1", False), 1), (("R1", True), 2)):
                now[0] = state
                check()
                self.assertEqual(sent, [True] * times)

    def test_the_guests_arent_kept_for_the_next_room(self):
        self.assertEqual(sessions._own_choice(["aaaaaaaaaa", "gggggggggg", "orig:PawnTypeData_C", modelpack.ORIG_TRAITOR]),
                         ["aaaaaaaaaa", "orig:PawnTypeData_C", modelpack.ORIG_TRAITOR])


class SendingModels(unittest.TestCase):
    """The files of your models offer going to someone else's server (sessions._room_models_watcher)."""
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, ignore_errors=True)
        path = os.path.join(self.tmp, "a.glb")
        with open(path, "wb") as fh:
            fh.write(b"model")
        self.own = {"files": {"s1": {"path": path, "size": 5}}}
        self.said, self.sent = [], []

    def upload(self, *answers):
        """What core.upload_models does when the server answers that (an exception, or taken)."""
        answers = list(answers)

        def http(url, *a, **kw):
            self.sent.append(url)
            got = answers.pop(0)
            if isinstance(got, Exception):
                raise got
            return io.BytesIO(b"{}")
        return mock.patch.object(core, "_http", side_effect=http)

    @staticmethod
    def refused(code, body):
        return core.urllib.error.HTTPError("http://x", code, "", {}, io.BytesIO(body))

    def test_the_servers_reason_is_said(self):
        for body, said in ((b'{"error": "model with too many vertices"}', "too many vertices"), (b"<html>", "400"), (b"[]", "400")):
            with self.upload(self.refused(400, body)), self.assertRaisesRegex(ValueError, said):
                core.upload_models("http://x", "", "o1", self.own, ["s1"])
        with self.upload(self.refused(409, b"{}")):                         # it already had it
            core.upload_models("http://x", "", "o1", self.own, ["s1"])

    def watch(self, *answers):
        cur = {"offer": ("o1", self.own), "hold": 0.0, "busy": True}
        check = sessions._room_models_watcher(types.SimpleNamespace(log=self.said.append), {"game_dir": self.tmp}, "http://x", "", cur, "765")
        now = [1000.0]

        def tick(later):
            now[0] += later
            check()
        for p in (self.upload(*answers), mock.patch.object(core, "offer_models_state", return_value=("accepted", ["s1"])),
                  mock.patch.object(sessions.time, "time", side_effect=lambda: now[0]),
                  mock.patch.object(sessions.threading, "Thread", side_effect=lambda target, args, daemon: mock.Mock(
                      start=lambda: target(*args)))):
            p.start()
            self.addCleanup(p.stop)
        return cur, tick

    def test_a_dropped_upload_is_sent_again(self):
        cur, tick = self.watch(ConnectionResetError("cut"), core.urllib.error.URLError("cut"), None)
        tick(0)
        tick(5)
        self.assertEqual(len(self.sent), 1)                                 # not at once
        tick(30)
        self.assertEqual((len(self.sent), len([x for x in self.said if "cut" in x])), (2, 1))
        tick(31)
        tick(31)
        self.assertEqual((len(self.sent), cur["offer"], cur["uploading"]), (3, None, False))

    def test_a_refused_one_isnt(self):
        cur, tick = self.watch(self.refused(400, b'{"error": "too big"}'))
        tick(0)
        tick(60)
        self.assertEqual((len(self.sent), cur["offer"]), (1, None))


class OthersModels(unittest.TestCase):
    """The launcher tells the server whether you have the other players' models off (Mods > Models)."""
    def test_the_choice_goes_with_every_question(self):
        asked = []

        def urlopen(url, timeout=0):
            asked.append(url)
            return io.BytesIO(b'{"server": "crimesight-revival"}')
        for cfg, said in (({}, "own_models=0"), ({"others_models": False}, "own_models=1")):
            with mock.patch.object(core, "load_config", return_value=cfg), \
                    mock.patch.object(core.urllib.request, "urlopen", side_effect=urlopen):
                core.server_info("http://x", steam_id="765", room="ABCDEF")
                self.assertIn("&" + said, asked[-1])
                core.server_info("http://x")                            # not saying who asks: nothing to say
                self.assertNotIn("own_models", asked[-1])

    def test_a_hidden_new_character_is_the_original_of_its_seat(self):
        tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, tmp, ignore_errors=True)
        roster = {"id": "r-1", "positions": {"PawnTypeData_A": "aaaaaaaaaa"}, "traitor": "tttttttttt"}
        self.assertEqual(core._room_install_set(modelpack.empty(), roster)[0], {})
        core._install_roster(tmp, modelpack.empty(), roster)
        with open(os.path.join(tmp, "roster.json"), encoding="utf-8") as f:
            got = json.load(f)
        self.assertEqual((got["positions"], got["traitor"]), ({"PawnTypeData_A": None}, None))


class PerRoomSets(unittest.TestCase):
    """Each room only uses its own players' mods and models, the first one in the room first; outside a room a player
    sees only theirs (ModRoom.view, ModelRoom.view, server._seen_by)."""

    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.mods = modroom.ModRoom(offers_dir=os.path.join(self.tmp, "offers"), auto_accept=True, per_player=True)
        self.models = modelroom.ModelRoom(offers_dir=os.path.join(self.tmp, "models"), auto_accept=True)

    def tearDown(self):
        shutil.rmtree(self.tmp, ignore_errors=True)

    def swaps(self, pid, **swaps):
        self.assertEqual(self.models.offer({"swaps": swaps}, pid.upper(), pid)[0], "accepted")

    def names(self, pids):
        return sorted(m["name"] for m in self.mods.view(pids)["rs"]["mods"])

    def test_each_room_its_own_models(self):
        self.swaps("pa", PawnTypeData_A="PawnTypeData_B", PawnTypeData_F="PawnTypeData_B")
        self.swaps("pb", PawnTypeData_F="sherlock", PawnTypeData_B="moriarty")
        self.assertEqual(self.models.view(["pb"])["swaps"], {"PawnTypeData_F": "sherlock", "PawnTypeData_B": "moriarty"})
        self.assertEqual(self.models.view(["pa", "pb"])["swaps"], {"PawnTypeData_A": "PawnTypeData_B",
                                                                   "PawnTypeData_F": "PawnTypeData_B",
                                                                   "PawnTypeData_B": "moriarty"})
        self.assertEqual(self.models.view(["pb", "pa"])["swaps"]["PawnTypeData_F"], "sherlock")

    def test_an_offer_others_already_cover_still_counts(self):
        self.swaps("pa", PawnTypeData_A="PawnTypeData_B")
        self.swaps("pb", PawnTypeData_A="PawnTypeData_B")
        self.assertEqual(self.models.view(["pb"])["swaps"], {"PawnTypeData_A": "PawnTypeData_B"})

    def test_each_room_its_own_stamps(self):
        self.mods.offer(pack_of(self.tmp, "a1"), "Ann", "pa")
        self.mods.offer(pack_of(self.tmp, "a1", "b1"), "Ben", "pb")
        self.assertEqual(self.names(["pa"]), ["a1"])
        self.assertEqual(self.names(["pb"]), ["a1", "b1"])
        self.assertEqual(self.names([]), [])
        self.assertEqual(self.mods.view(["pa", "pb"])["rs"]["hash"], self.mods.view(["pb", "pa"])["rs"]["hash"])

    def test_seen_by(self):
        pid = server.derived_ids(3, "765")[0]
        mine = types.SimpleNamespace(id="r0", members={"first": {}, pid: {}}, people=lambda: ["first", pid])
        other = types.SimpleNamespace(id="r1", members={"first": {}}, people=lambda: ["first"])
        hub = types.SimpleNamespace(**UNLOCKED, room_of=lambda p, remote: mine if self.in_room else None, rooms={"r1": other},
                                    seen={}, joining={})
        query = {"platform_id": "765"}
        req = types.SimpleNamespace(app={"room": self.mods, "hub": hub}, query=query, remote="1.2.3.4")
        self.in_room = False
        self.assertEqual(server._seen_by(req), ([pid], [pid], False, None))               # outside a room: only yours
        query["room"] = "r1"                                                         # about to join it
        self.assertEqual(server._seen_by(req), (["first", pid], ["first", pid], True, None))
        self.in_room = True
        self.assertEqual(server._seen_by(req), (["first", pid, pid], ["first", pid], True, None))
        query.pop("platform_id")
        self.assertEqual(server._seen_by(req), ([], [], True, None))                      # no id: only the server's own

    def test_the_host_keeps_theirs_outside_a_room(self):
        """The host's own mods are the server's own: outside a room they still see them."""
        self.mods.owner = "765"
        hub = types.SimpleNamespace(**UNLOCKED, room_of=lambda p, remote: None, rooms={}, seen={}, joining={})
        req = types.SimpleNamespace(app={"room": self.mods, "hub": hub}, query={"platform_id": "765"}, remote="")
        self.assertTrue(server._seen_by(req)[2])

    def test_the_room_sees_who_is_joining(self):
        """Someone about to join: the players in the room already see their mods and models, after their own."""
        room = types.SimpleNamespace(id="r1", members={"first": {}}, people=lambda: ["first"])
        hub = types.SimpleNamespace(**UNLOCKED, room_of=lambda p, remote: room, rooms={"r1": room}, seen={},
                                    joining={"late": {"room": "r1", "since": 2, "last": time.time()},
                                             "new": {"room": "r1", "since": 1, "last": time.time()},
                                             "gone": {"room": "r1", "since": 0, "last": 0},
                                             "else": {"room": "r2", "since": 0, "last": time.time()}})
        req = types.SimpleNamespace(app={"room": self.mods, "hub": hub}, query={"platform_id": "765"}, remote="")
        self.assertEqual(server._seen_by(req)[1], ["first", "new", "late"])
        self.assertNotIn("gone", hub.joining)                                         # stopped asking: forgotten

    def ready_app(self, loaded, sessions=("pa",)):
        self.mods.offer(pack_of(self.tmp, "a1"), "Ann", "pa")
        self.mods.offer(pack_of(self.tmp, "b1"), "Ben", "pb")
        room = types.SimpleNamespace(id="r1", members={"pa": {}}, people=lambda: ["pa"],
                                     sessions={p: None for p in sessions})
        hub = types.SimpleNamespace(**UNLOCKED, joining={"pb": {"room": "r1", "since": 0, "last": time.time()}}, loaded=loaded)
        return {"room": self.mods, "models": self.models, "hub": hub}, room

    def test_join_waits_for_the_room_to_load_yours(self):
        app, room = self.ready_app({})
        both = self.mods.view(["pa", "pb"])["rs"]["hash"], self.models.view(["pa", "pb"])["hash"]
        app["hub"].loaded["pa"] = {"mods": self.mods.view(["pa"])["rs"]["hash"], "models": both[1], "live": True,
                                   "at": time.time()}
        self.assertFalse(server._join_ready(app, "pb", room))                       # Ann's game hasn't got Ben's yet
        app["hub"].loaded["pa"]["mods"] = both[0]
        self.assertTrue(server._join_ready(app, "pb", room))

    def test_join_doesnt_wait_for_who_cant_load_them(self):
        app, room = self.ready_app({})
        old = {"mods": "", "models": "", "live": True, "at": time.time()}
        app["hub"].loaded["pa"] = dict(old, live=False)                              # no hot reload
        self.assertTrue(server._join_ready(app, "pb", room))
        app["hub"].loaded["pa"] = dict(old, at=0)                                    # their launcher stopped saying
        self.assertTrue(server._join_ready(app, "pb", room))
        app["hub"].loaded["pa"] = old
        self.assertTrue(server._join_ready(app, "pb", self.ready_app({}, sessions=())[1]))   # their game isn't in it

    def test_join_waits_for_your_models_to_arrive(self):
        app, room = self.ready_app({})
        self.models.auto_accept = False
        self.models.offer({"swaps": {"PawnTypeData_A": "PawnTypeData_B"}}, "PB", "pb")
        self.assertFalse(server._join_ready(app, "pb", room))                       # the host hasn't taken them

    def test_the_launcher_asking_keeps_your_mods(self):
        pid = server.derived_ids(3, "765")[0]
        hub = types.SimpleNamespace(**UNLOCKED, room_of=lambda p, remote: None, rooms={}, seen={}, sessions=[])
        req = types.SimpleNamespace(app={"room": self.mods, "hub": hub}, query={"platform_id": "765"}, remote="")
        server._seen_by(req)
        self.assertTrue(server._mods_kept({"hub": hub}, pid))

    def test_outside_a_room_without_the_servers_own(self):
        self.models.set_base({"swaps": {"PawnTypeData_C": "PawnTypeData_B"}, "anims": {}, "chars": {}, "files": {},
                              "hash": "x"})
        self.swaps("pa", PawnTypeData_A="PawnTypeData_B")
        self.assertEqual(self.models.view(["pa"], False)["swaps"], {"PawnTypeData_A": "PawnTypeData_B"})
        self.assertEqual(self.models.view(["pa"])["swaps"], {"PawnTypeData_C": "PawnTypeData_B",
                                                             "PawnTypeData_A": "PawnTypeData_B"})

    def test_room_draws_from_its_players(self):
        self.swaps("pa", PawnTypeData_A="PawnTypeData_B")
        with mock.patch.object(modelpack, "draw", side_effect=lambda ms, *a: ms["swaps"]) as draw:
            self.assertEqual(self.models.draw(set(), (), ["pb"]), {})
            self.assertEqual(self.models.draw(set(), (), ["pa"]), {"PawnTypeData_A": "PawnTypeData_B"})
        self.assertEqual(draw.call_count, 2)

    def test_same_stamps_from_two_players(self):
        self.mods.offer(pack_of(self.tmp, "a1"), "Ann", "pa")
        self.assertEqual(self.mods.offer(pack_of(self.tmp, "a1"), "Ben", "pb"), "accepted")
        self.mods.drop_players({"pa"})
        self.assertEqual(self.names(["pb"]), ["a1"])


class SelectorOriginals(unittest.TestCase):
    """The Character Selection shows the originals as themselves after a match, whoever took their place in it."""

    def pool(self, swaps):
        sha = "ab" * 32
        with tempfile.TemporaryDirectory() as d:
            glb = os.path.join(d, "m.glb")
            open(glb, "wb").close()
            rm = {"swaps": swaps, "anims": {}, "files": {sha: {"kind": "model", "path": glb}},
                  "chars": {"new1": {"name": "New", "role": "pawn", "model": modelpack.FILE_PREFIX + sha, "anims": {}}}}
            draw = {"id": "1-1", "positions": {"PawnTypeData_F": "new1"}, "traitor": None}
            with mock.patch.object(core, "room_disabled_fn", None), mock.patch.object(core, "room_disabled", []):
                core._install_roster(d, rm, draw)
            with open(os.path.join(d, "roster_pool.json"), encoding="utf-8") as f:
                items = json.load(f)["items"]
            return core._room_install_set(rm, draw)[0], {i.get("key"): i.get("wears") for i in items if i.get("key")}

    def test_drawn_character_is_not_a_swap(self):
        seen, wears = self.pool({})
        self.assertEqual(seen, {"PawnTypeData_F": "custom:rm_" + "ab" * 8})        # in the match, yes
        self.assertEqual(set(wears.values()), {None})

    def test_chosen_swaps_stay(self):
        wears = self.pool({"PawnTypeData_A": "PawnTypeData_B", "PawnTypeData_F": modelpack.FILE_PREFIX + "ab" * 32,
                           "PawnTypeData_C": modelpack.FILE_PREFIX + "cd" * 32})[1]
        self.assertEqual(wears["PawnTypeData_A"], "PawnTypeData_B")
        self.assertEqual(wears["PawnTypeData_F"], "custom:rm_" + "ab" * 8)
        self.assertIsNone(wears["PawnTypeData_C"])                                  # its file isn't there


if __name__ == "__main__":
    unittest.main()
