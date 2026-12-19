"""Players' mods and models on a standalone server: each player's go once they are gone (server.py _mods_kept and
_mods_cleanup), and a player's new offer replaces the one they made before (modroom.py, modelroom.py)."""
import hashlib
import io
import json
import os
import shutil
import tempfile
import time
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import core
import modelpack
import modelroom
import modpack
import modroom
import server
import sessions
from PIL import Image

GONE = server.IDLE_RESET + 1


def room(members, phase="playing", recorded=False):
    return types.SimpleNamespace(members={p: {} for p in members}, phase=phase, recorded=recorded)


def app(rooms=(), connected=(), seen=None, last_seen_ago=GONE):
    hub = types.SimpleNamespace(sessions=[types.SimpleNamespace(player_id=p) for p in connected],
                                rooms={str(i): r for i, r in enumerate(rooms)},
                                seen={p: time.time() - ago for p, ago in (seen or {}).items()})
    return {"hub": hub, "last_seen": [time.time() - last_seen_ago]}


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

    def test_older_launcher_offer_stays_while_anyone_is_around(self):
        self.assertTrue(server._mods_kept(app(connected=["b"]), ""))
        self.assertTrue(server._mods_kept(app(last_seen_ago=5), ""))
        self.assertFalse(server._mods_kept(app(), ""))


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
        self.assertEqual(sessions._own_changed(new, {uid: ""}), [])                       # older server: can't tell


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
                         ("download_mods", {"return_value": {"hash": "room", "mods": []}}),
                         ("write_live", {}), ("install_models", {}), ("models_missing", {"return_value": []}),
                         ("room_model_list", {"return_value": {"files": {}}}),
                         ("download_models", {"return_value": {"hash": "rm", "swaps": {}, "anims": {}, "files": {}}})):
            patcher = mock.patch.object(core, name, **kw)
            setattr(self, name, patcher.start())
            self.addCleanup(patcher.stop)
        ctx = types.SimpleNamespace(log=lambda *a: None)
        self.stages_apply = mock.Mock()
        live = mock.patch.object(core, "live_mode", return_value=True)
        live.start()
        self.addCleanup(live.stop)
        self.stop = sessions._join_check(ctx, self.gd, "http://x", "", "765", self.cur, self.stages_apply)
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
        self.assertEqual(self.server_info.call_args.kwargs, {"steam_id": "765", "room": "r1"})
        self.download_mods.assert_not_called()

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

    def test_a_failure_is_told_in_the_game(self):
        self.info = {"mods": self.MODS}
        self.download_mods.side_effect = ValueError("broken")
        self.ask()
        self.reply("ask")
        self.answer(True)
        self.assertIn("broken", self.reply("fail")["body"])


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


class HostModelsAdded(unittest.TestCase):
    """Host: a guest's 3D models are added without asking, like their stamps, if hot reload is on
    (sessions._host_models_watcher)."""
    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)
        self.room = modelroom.ModelRoom(offers_dir=os.path.join(self.tmp, "offers"))
        self.srv = types.SimpleNamespace(models=self.room)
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
                mock.patch.object(core, "install_models"):
            sessions._host_models_watcher(self.ctx, self.cfg, self.srv)()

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


class PerRoomSets(unittest.TestCase):
    """Each room only uses its own players' mods and models, the first one in the room first; outside a room a player
    sees only theirs (ModRoom.view, ModelRoom.view, server._seen_by)."""

    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.mods = modroom.ModRoom(offers_dir=os.path.join(self.tmp, "offers"), auto_accept=True, per_player=True)
        self.models = modelroom.ModelRoom(offers_dir=os.path.join(self.tmp, "models"), auto_accept=True,
                                          per_player=True)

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
        mine = types.SimpleNamespace(people=lambda: ["first", pid])
        other = types.SimpleNamespace(people=lambda: ["first"])
        hub = types.SimpleNamespace(room_of=lambda p, remote: mine if self.in_room else None, rooms={"r1": other}, seen={})
        query = {"platform_id": "765"}
        req = types.SimpleNamespace(app={"room": self.mods, "hub": hub}, query=query, remote="1.2.3.4")
        self.in_room = False
        self.assertEqual(server._seen_by(req), ([pid], [pid], False))               # outside a room: only yours
        query["room"] = "r1"                                                         # about to join it
        self.assertEqual(server._seen_by(req), (["first", pid], ["first", pid], True))
        self.in_room = True
        self.assertEqual(server._seen_by(req), (["first", pid, pid], ["first", pid], True))
        query.pop("platform_id")
        self.assertIsNone(server._seen_by(req))

    def test_the_launcher_asking_keeps_your_mods(self):
        pid = server.derived_ids(3, "765")[0]
        hub = types.SimpleNamespace(room_of=lambda p, remote: None, rooms={}, seen={}, sessions=[])
        req = types.SimpleNamespace(app={"room": self.mods, "hub": hub}, query={"platform_id": "765"}, remote="")
        server._seen_by(req)
        self.assertTrue(server._mods_kept({"hub": hub, "last_seen": [0]}, pid))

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


if __name__ == "__main__":
    unittest.main()
