"""When a room's mods stop changing (server/modlock.py), through the server's own endpoints: alone every change shows, a
match keeps what it started with, and so does a room with other people in it."""
import asyncio
import hashlib
import json
import os
import shutil
import struct
import tempfile
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
from aiohttp.test_utils import TestClient, TestServer

import match
import modelpack
import server
from test_player_mods import pack_of

ANN, BEN, CAT = "101", "102", "103"
A, B = "PawnTypeData_A", "PawnTypeData_B"
SID = "Stage_CSR_house"


def pid(steam_id):
    return server.derived_ids(3, steam_id)[0]


class Session:
    """A player's game."""
    def __init__(self, who):
        self.player_id, self.name, self.subs, self.room = pid(who), who, {}, None
        self.replay = self.watching = None
        self.remote, self.ws = "127.0.0.1", types.SimpleNamespace(closed=False)

    def sub_for(self, topic):
        return None

    async def send(self, msg):
        pass


def layout(n):
    return {"base": "Stage_Yokn", "rooms": [n]}


class Base(unittest.TestCase):
    def setUp(self):
        for target, kw in (("cscrypto._keys", {"new": lambda: None}), ("modelpack.check_file", {})):
            p = mock.patch(target, **kw)
            p.start()
            self.addCleanup(p.stop)
        self.tmp = tempfile.mkdtemp()
        self.loop = asyncio.new_event_loop()
        asyncio.set_event_loop(self.loop)
        self.app = server.build_app(data_dir=self.tmp, player_mods="accept", idle_reset=True, async_matches=True,
                                    release="1.0.0", admin_password="secret")
        self.hub, self.locks = self.app["hub"], self.app["hub"].mod_locks

        async def start():
            client = TestClient(TestServer(self.app))
            await client.start_server()
            return client
        self.client = self.run_(start())

    def tearDown(self):
        self.run_(self.client.close())
        self.loop.close()
        shutil.rmtree(self.tmp, ignore_errors=True)

    def run_(self, coro):
        return self.loop.run_until_complete(coro)

    # ---- what a launcher does
    def ask(self, path, who, room=""):
        async def go():
            r = await self.client.get(path, params={"platform_id": who, **({"room": room} if room else {})})
            return await r.json()
        return self.run_(go())

    def send(self, path, body, who):
        async def go():
            r = await self.client.post(path, data=body, headers={"X-CSR-Platform-Id": who, "X-CSR-Player": who,
                                                                 "X-CSR-Version": "1.0.0"})
            return await r.json()
        return self.run_(go())

    def stamps(self, who, *names):
        self.send("/revival/mods/offer", pack_of(os.path.join(self.tmp, who), *names), who)

    def stage(self, who, n):
        self.send("/revival/stages/offer", json.dumps({"platform_id": who, "stages": [
            {"id": SID, "name": "House", "layout": layout(n)}] if n else []}), who)

    def model(self, who, data):
        """Offers that model for a character and uploads what the server asks for. Returns the file's sha."""
        sha = hashlib.sha256(data).hexdigest()
        ms = {"swaps": {A: modelpack.FILE_PREFIX + sha}, "files": {sha: {"kind": "model", "size": len(data)}}}
        got = self.send("/revival/models/offer", json.dumps(ms if data else {}), who)

        async def up(s):
            await self.client.put(f"/revival/models/upload/{got['id']}/{s}", data=data)
        for s in got["need"]:
            self.run_(up(s))
        return sha

    # ---- what a player has now
    def sees(self, who, room=""):
        """(their stamps mods, the stage's version, the model on the character)"""
        info = self.ask("/revival/info", who, room)
        stages = self.ask("/revival/stages", who, room)["stages"]
        models = self.ask("/revival/models", who, room)
        return ([m["name"] for m in info.get("mods", {}).get("mods", [])],
                [s["layout"]["rooms"][0] for s in stages],
                models["swaps"].get(A, "")[len(modelpack.FILE_PREFIX):])

    def downloads(self, sha):
        async def go():
            return (await self.client.get("/revival/models/file/" + sha)).status
        return self.run_(go()) == 200

    # ---- the game
    def session(self, who):
        s = Session(who)
        self.hub.sessions.add(s)
        return s

    def create(self, who, rid="000001", capacity=4):
        s = self.session(who)
        r = match.Room(self.hub, rid, s)
        r.settings["capacity"] = capacity
        self.hub.rooms[rid] = r
        r.join(s)
        r.fill_bots()
        return r

    def enter(self, room, who):
        s = self.session(who)
        room.join(s)
        return s

    def play(self, room):
        room.lock_mods(starting=True)
        room.phase = "command"

    def tick(self):
        self.locks.update_all()


class ModLock(Base):
    # ---- alone
    def test_alone_in_the_room_every_change_shows(self):
        self.stamps(ANN, "a1")
        self.stage(ANN, 1)
        one = self.model(ANN, b"one")
        self.create(ANN)
        self.assertEqual(self.sees(ANN), (["a1"], [1], one))
        self.stamps(ANN, "a2")
        self.stage(ANN, 2)
        two = self.model(ANN, b"two")
        self.tick()
        self.assertEqual(self.sees(ANN), (["a2"], [2], two))
        self.assertEqual(self.ask("/revival/info", ANN)["locked"], "")

    def test_alone_a_match_keeps_what_it_started_with(self):
        self.stamps(ANN, "a1")
        self.stage(ANN, 1)
        one = self.model(ANN, b"one")
        r = self.create(ANN)
        self.play(r)
        self.stamps(ANN, "a2")
        self.stage(ANN, 2)
        two = self.model(ANN, b"two")
        self.tick()
        self.assertEqual(self.sees(ANN), (["a1"], [1], one))
        self.assertEqual(self.ask("/revival/info", ANN)["locked"], "match")
        self.assertTrue(self.downloads(one))
        r.phase = "ended"                                   # the results screen is still that match
        self.tick()
        self.assertEqual(self.sees(ANN), (["a1"], [1], one))
        r.phase = "lobby"
        self.tick()
        self.assertEqual(self.sees(ANN), (["a2"], [2], two))
        self.assertFalse(self.downloads(one))               # nothing uses the old file any more

    def test_going_back_to_a_match_after_closing_the_game(self):
        """The game loads the stage as soon as it goes back: the match's one has to be there before that."""
        self.stage(ANN, 1)
        r = self.create(ANN)
        self.play(r)
        self.hub.sessions.clear()
        r.sessions.clear()
        r.members[pid(ANN)].update(suspended=True, kept_until=2 ** 40)
        self.stage(ANN, 2)
        self.tick()
        self.assertEqual(self.sees(ANN)[1], [1])
        self.assertTrue(self.ask("/revival/info", ANN, "000001")["seat"])

    # ---- with other people
    def test_locks_when_someone_comes_in(self):
        for who, name in ((ANN, "a1"), (BEN, "b1")):
            self.stamps(who, name)
        self.stage(ANN, 1)
        one = self.model(ANN, b"one")
        r = self.create(ANN)
        s = self.enter(r, BEN)
        self.stamps(ANN, "a2")
        self.stamps(BEN, "b2")
        self.stage(ANN, 2)
        two = self.model(ANN, b"two")
        self.tick()
        for who in (ANN, BEN):
            got = self.sees(who)
            self.assertEqual((sorted(got[0]), *got[1:]), (["a1", "b1"], [1], one))
            self.assertEqual(self.ask("/revival/info", who)["locked"], "room")
        self.run_(r.leave(s))
        self.hub.sessions.remove(s)
        self.tick()
        self.assertEqual(self.sees(ANN), (["a2"], [2], two))      # alone again
        self.assertEqual(self.sees(BEN)[0], ["b2"])               # their own, for the next room

    def test_deleting_everything_waits_too(self):
        self.stamps(ANN, "a1")
        self.stage(ANN, 1)
        one = self.model(ANN, b"one")
        r = self.create(ANN)
        self.enter(r, BEN)
        self.stamps(ANN)
        self.stage(ANN, 0)
        self.model(ANN, b"")
        self.tick()
        self.assertEqual(self.sees(BEN), (["a1"], [1], one))
        self.assertTrue(self.downloads(one))
        self.hub.rooms.clear()
        self.tick()
        self.assertFalse(self.downloads(one))
        self.assertFalse(self.app["room"].owners() | self.app["models"].owners() | self.app["stages"].owners())

    def test_a_later_player_brings_theirs_as_they_are_then(self):
        self.stamps(CAT, "c1")
        r = self.create(ANN)
        self.enter(r, BEN)
        self.stamps(CAT, "c2")
        self.enter(r, CAT)
        self.stamps(CAT, "c3")
        self.tick()
        self.assertEqual(self.sees(ANN)[0], ["c2"])

    def test_back_right_after_leaving_brings_the_new_ones(self):
        self.stamps(BEN, "b1")
        r = self.create(ANN)
        self.run_(self.client.get("/revival/info", params={"platform_id": BEN, "room": r.id, "join": "1"}))
        ben = self.enter(r, BEN)
        self.stamps(BEN, "b2")
        self.assertEqual(self.sees(ANN)[0], ["b1"])
        self.run_(r.leave(ben))
        self.tick()
        self.assertEqual(self.sees(ANN)[0], [])         # no longer "about to join": theirs go with them
        self.enter(r, BEN)
        self.assertEqual(self.sees(ANN)[0], ["b2"])

    def test_who_comes_in_or_watches_gets_the_locked_ones(self):
        self.stage(ANN, 1)
        r = self.create(ANN)
        self.enter(r, BEN)
        self.play(r)
        self.stage(ANN, 2)
        self.tick()
        self.assertEqual(self.sees(CAT, room="000001")[1], [1])

    def test_an_edit_still_uploading_when_someone_comes_in(self):
        """Its files aren't here yet: that player locks once they are, instead of with nothing."""
        r = self.create(ANN)
        sha = hashlib.sha256(b"one").hexdigest()
        ms = {"swaps": {A: modelpack.FILE_PREFIX + sha}, "files": {sha: {"kind": "model", "size": 3}}}
        self.send("/revival/models/offer", json.dumps(ms), ANN)
        self.enter(r, BEN)
        self.assertNotIn(pid(ANN), self.locks.get(r).players)
        self.model(ANN, b"one")
        self.tick()
        two = self.model(ANN, b"two")
        self.assertEqual(self.sees(BEN)[2], sha)
        self.assertNotEqual(two, sha)

    def test_two_rooms_with_two_versions(self):
        """An async match keeps the old version while its player is in another room with the new one."""
        self.stage(ANN, 1)
        one = self.model(ANN, b"one")
        first = self.create(ANN)
        first.settings["async"] = True
        self.enter(first, BEN)
        self.play(first)
        s = first.sessions[pid(ANN)]
        self.run_(first.leave(s))
        self.hub.sessions.remove(s)
        self.stage(ANN, 2)
        two = self.model(ANN, b"two")
        second = self.create(ANN, "000002")
        self.enter(second, CAT)
        self.tick()
        self.assertEqual(self.sees(BEN)[1:], ([1], one))
        self.assertEqual(self.sees(CAT)[1:], ([2], two))
        self.assertEqual(self.sees(ANN)[1:], ([2], two))
        self.assertEqual(self.sees(ANN, room="000001")[1:], ([2], two))     # in a room, asking says that room's
        self.assertTrue(self.downloads(one) and self.downloads(two))

    def test_someone_gone_for_good_keeps_the_match_as_it_was(self):
        self.stage(BEN, 1)
        one = self.model(BEN, b"one")
        r = self.create(ANN)
        self.enter(r, BEN)
        self.play(r)
        for kind in ("room", "models", "stages"):
            self.app[kind].drop_players({pid(BEN)})
        self.assertEqual(self.sees(ANN)[1:], ([1], one))
        self.assertTrue(self.downloads(one))

    def test_the_characters_are_drawn_from_the_locked_models(self):
        r = self.create(ANN)
        self.enter(r, BEN)
        with mock.patch.object(self.app["models"], "view", wraps=self.app["models"].view) as view:
            r.draw_roster()
        self.assertIs(view.call_args.kwargs["lock"], self.locks.get(r))

    # ---- the admin page
    def test_a_removed_mod_goes_from_locked_rooms_too(self):
        self.stamps(ANN, "a1")
        self.stage(ANN, 1)
        one = self.model(ANN, b"one")
        r = self.create(ANN)
        self.enter(r, BEN)
        self.stamps(ANN)                                    # taken out on their PC: only the room has them now
        self.stage(ANN, 2)
        self.model(ANN, b"two")

        async def admin_(path, body=None):
            head = {"X-CSR-Admin": "secret"}
            got = await (self.client.post(path, headers=head, data=json.dumps(body)) if body
                         else self.client.get(path, headers=head))
            self.assertEqual(got.status, 200)
            return await got.json()
        listed = self.run_(admin_("/revival/admin/mods"))
        old = [m for m in listed["models"] if m["oid"] == self.locks.held()[0][1].models[0]["oid"]][0]
        first = next(s for o in listed["stages"] for s in o["stages"]
                     if s["hash"] == server.stageroom.layout_hash(layout(1)))
        mod = listed["mods"][0]
        for body in ({"kind": "mod", "oid": mod["oid"], "uid": mod["mods"][0]["uid"]},
                     {"kind": "models", "oid": old["oid"]},
                     {"kind": "stage", "pid": pid(ANN), "id": SID, "hash": first["hash"]}):
            self.run_(admin_("/revival/admin/mods/remove", body))
        self.assertEqual(self.sees(BEN), ([], [], ""))
        self.assertFalse(self.downloads(one))


class OthersModelsOff(Base):
    """A player with the other players' models off (Mods > Models in the launcher): only what they see changes."""
    def choose(self, who, off, room=""):
        async def go():
            r = await self.client.get("/revival/info", params={"platform_id": who, "own_models": str(int(off)),
                                                               **({"room": room} if room else {})})
            return await r.json()
        return self.run_(go())

    def models(self, who, room=""):
        return self.ask("/revival/models", who, room)

    def test_the_others_are_hidden_and_yours_stay_shared(self):
        self.model(ANN, b"one")
        two = self.model(BEN, b"two")
        r = self.create(ANN)
        self.choose(BEN, True)
        info = self.choose(BEN, True, room=r.id)
        self.assertEqual(self.sees(BEN, room=r.id)[2], two)                 # Ann came first, but hers are off
        self.assertEqual(info["models"]["hash"], self.models(BEN, r.id)["hash"])
        self.enter(r, BEN)
        self.enter(r, CAT)
        got = self.models(BEN)
        self.assertEqual((got["swaps"], list(got["files"])), ({A: modelpack.FILE_PREFIX + two}, [two]))
        self.run_(r.leave(r.sessions[pid(ANN)]))
        self.tick()
        self.assertEqual(self.sees(CAT)[2], two)

    def test_nothing_of_theirs_is_listed_before_joining(self):
        self.model(ANN, b"one")
        r = self.create(ANN)
        self.assertIn("models", self.choose(BEN, False, room=r.id))
        self.assertNotIn("models", self.choose(BEN, True, room=r.id))

    def new_character(self, who, cid="abcdefghij", data=b"new"):
        sha = hashlib.sha256(data).hexdigest()
        ms = {"chars": {cid: {"name": "New", "model": modelpack.FILE_PREFIX + sha}},
              "files": {sha: {"kind": "model", "size": len(data)}}}
        got = self.send("/revival/models/offer", json.dumps(ms), who)

        async def up():
            await self.client.put(f"/revival/models/upload/{got['id']}/{sha}", data=data)
        self.run_(up())
        return cid

    def test_new_characters_are_hidden_too(self):
        anns = self.new_character(ANN)
        bens = self.new_character(BEN, "bbbbbbbbbb", b"ben")
        r = self.create(ANN)
        self.choose(BEN, True)
        self.enter(r, BEN)
        self.assertEqual((list(self.models(BEN)["chars"]), len(self.models(BEN)["files"])), ([bens], 1))
        self.assertEqual(sorted(self.models(ANN)["chars"]), sorted([anns, bens]))
        cast = self.app["models"].draw([], (anns, bens), r.people(), self.locks.get(r))["positions"]
        self.assertLessEqual({anns, bens}, set(cast.values()))              # the cast is everyone's

    def test_a_creator_who_doesnt_see_them_leaves_their_ticks_alone(self):
        anns = self.new_character(ANN)
        bens = self.new_character(BEN, "bbbbbbbbbb", b"ben")
        r = self.create(CAT)
        self.choose(CAT, True)
        self.enter(r, ANN)
        self.enter(r, BEN)

        def select(*ids):
            self.send("/revival/roster/select", json.dumps({"platform_id": CAT, "disabled": ids}), CAT)
            return r.disabled
        r.disabled, r.chosen_by, r.guest_chars = {anns}, r.owner, {anns, bens}  # Ben's is ticked
        self.assertEqual(select("orig:" + B), {anns, "orig:" + B})
        self.assertEqual(select(), {anns})
        self.locks.get(r).players[pid(CAT)].only_own = False                # seeing them, they decide on them
        self.assertEqual(select(bens), {bens})

    def test_the_guests_new_characters_start_unticked(self):
        anns, bens = self.new_character(ANN), "bbbbbbbbbb"

        def select(who, *ids, **more):
            return self.send("/revival/roster/select", json.dumps({"platform_id": who, "disabled": ids, **more}), who).get("disabled")

        def off():
            return self.ask("/revival/roster", ANN)["disabled"]
        r = self.create(ANN)
        self.assertEqual(select(ANN, "orig:" + B, start=True), ["orig:" + B])         # the creator's own: as they had it
        self.enter(r, BEN)
        self.assertEqual(off(), ["orig:" + B])
        self.new_character(BEN, bens, b"ben")                               # it gets there after them
        self.locks.rooms.clear()
        self.assertEqual(off(), [bens, "orig:" + B])
        self.assertEqual(select(ANN), [])                                   # ticked: it stays so
        self.assertEqual(off(), [])
        self.enter(r, CAT)
        cats = self.new_character(CAT, "cccccccccc", b"cat")
        self.locks.rooms.clear()
        self.assertEqual(select(ANN, anns), [anns, cats])                   # came while they were choosing
        self.assertEqual(select(ANN, anns), [anns])
        self.run_(r.leave(r.sessions[pid(ANN)]))                            # the room is now Ben's
        self.assertEqual(r.owner, pid(BEN))
        self.assertEqual(select(BEN, start=True), [cats])

    def test_the_choice_goes_with_whoever_has_the_room(self):
        r = self.create(ANN)
        self.enter(r, BEN)

        def off():
            return self.ask("/revival/roster", ANN)["disabled"]
        self.send("/revival/roster/select", json.dumps({"platform_id": ANN, "disabled": ["orig:" + A], "start": True}), ANN)
        self.assertEqual(off(), ["orig:" + A])
        r.owner = pid(BEN)
        self.assertEqual(off(), [])                                         # the server's own, until Ben's gets there
        self.send("/revival/roster/select", json.dumps({"platform_id": BEN, "disabled": ["orig:" + B], "start": True}), BEN)
        self.assertEqual(off(), ["orig:" + B])
        r.owner = pid(ANN)                                                  # a host's launcher sends none: theirs is the server's
        self.assertEqual(off(), [])

    def test_the_draw_leaves_out_what_came_last(self):
        r = self.create(ANN)
        self.send("/revival/roster/select", json.dumps({"platform_id": ANN, "disabled": [], "start": True}), ANN)
        bens = self.new_character(BEN)
        self.enter(r, BEN)
        for _ in range(20):
            r.draw_roster()
            self.assertNotIn(bens, r.roster["positions"].values())

    def test_a_change_waits_like_any_other(self):
        one = self.model(ANN, b"one")
        r = self.create(ANN)
        ben = self.enter(r, BEN)
        self.play(r)
        self.choose(BEN, True)
        self.tick()
        self.assertEqual(self.sees(BEN)[2], one)
        self.run_(r.leave(ben))                             # still their match: going back gives what they had
        self.hub.sessions.remove(ben)
        self.assertEqual(self.sees(BEN, room=r.id)[2], one)
        r.phase = "lobby"
        r.members.pop(pid(BEN), None)
        self.tick()
        self.enter(r, BEN)
        self.assertEqual(self.sees(BEN)[2], "")
        self.choose(BEN, False)                             # and on again waits too
        self.assertEqual(self.sees(BEN)[2], "")

    def test_alone_it_changes_after_the_match(self):
        r = self.create(ANN)
        self.play(r)
        self.choose(ANN, True)
        self.assertFalse(self.locks.get(r).players[pid(ANN)].only_own)
        r.phase = "lobby"
        self.tick()
        self.assertIsNone(self.locks.get(r))

    def test_a_spectators_waits_too(self):
        one = self.model(ANN, b"one")
        r = self.create(ANN)
        self.play(r)
        cat = self.session(CAT)
        cat.room = r
        r.watchers[pid(CAT)] = cat
        self.tick()
        self.choose(CAT, True)
        self.tick()
        self.assertEqual(self.sees(CAT)[2], one)
        r.watchers.clear()
        self.tick()
        r.watchers[pid(CAT)] = cat
        self.tick()
        self.assertEqual(self.sees(CAT)[2], "")

    def test_joining_doesnt_wait_for_models_someone_has_off(self):
        r = self.create(ANN)
        self.choose(ANN, True)
        self.model(BEN, b"two")
        self.hub.joining[pid(BEN)] = {"room": r.id, "since": 1, "last": server.time.time()}
        seen = self.ask("/revival/info", ANN)
        self.assertNotIn("models", seen)
        self.hub.loaded[pid(ANN)] = {"mods": "", "models": "", "live": True, "at": server.time.time()}
        self.assertTrue(server._join_ready(self.app, pid(BEN), r))
        self.app["models"].set_only_own(pid(ANN), False)
        self.locks.rooms.clear()
        self.assertFalse(server._join_ready(self.app, pid(BEN), r))


class RefusedModel(Base):
    def test_nobody_keeps_waiting_for_it(self):
        one = self.model(ANN, b"one")
        r = self.create(ANN)
        with mock.patch("modelpack.check_file", side_effect=modelpack.ModelError("model with too many vertices")):
            self.model(ANN, b"huge")
        self.assertFalse(self.app["models"].arriving(pid(ANN)))
        self.assertEqual(self.sees(ANN)[2], "")
        self.assertFalse(self.downloads(one))
        self.enter(r, BEN)
        self.assertIn(pid(ANN), self.locks.get(r).players)                  # locked like anyone else
        self.assertTrue(server._join_ready(self.app, pid(ANN), r))
        self.run_(r.leave(r.sessions[pid(BEN)]))
        self.tick()
        two = self.model(ANN, b"two")                                       # a good one afterwards is taken
        self.assertEqual(self.sees(ANN)[2], two)


class VertexLimit(unittest.TestCase):
    def check(self, *parts):
        """A model whose parts use these vertices: (which list, how many it has)."""
        lists = sorted({p for p in parts})
        doc = {"asset": {"version": "2.0"}, "skins": [{"joints": [0]}], "nodes": [{}],
               "accessors": [{"count": n, "type": "VEC3", "componentType": 5126} for _, n in lists],
               "meshes": [{"primitives": [{"attributes": {"POSITION": lists.index(p)}} for p in parts]}]}
        j = json.dumps(doc).encode()
        j += b" " * (-len(j) % 4)
        modelpack.check_glb(b"glTF" + struct.pack("<IIII", 2, 20 + len(j), len(j), 0x4E4F534A) + j, "model")

    def test_shared_vertices_count_once(self):
        most = modelpack.MAX_VERTICES
        self.check(("a", most - 10), ("b", 10), ("b", 10), ("b", 10))
        with self.assertRaisesRegex(modelpack.ModelError, "vertices"):
            self.check(("a", most), ("b", 10))

    def test_not_without_limit(self):
        """The game loads them once for each part: a small file can't ask it for millions."""
        with self.assertRaisesRegex(modelpack.ModelError, "vertices"):
            self.check(*[("a", modelpack.MAX_VERTICES)] * 3)


class Shared(Base):
    """What each player brought to the room, for the launcher's log (/revival/info "shared")."""
    def shared(self, who):
        got = self.ask("/revival/info", who).get("shared")
        return got and (got["room"], [(p["name"], p["own"], p["stamps"], p["models"], p["stages"]) for p in got["players"]])

    def test_each_player_with_how_much(self):
        self.stamps(ANN, "a1")
        self.model(ANN, b"one")
        self.stage(ANN, 1)
        self.assertIsNone(self.shared(ANN))                                 # not in a room
        room = self.create(ANN)
        self.assertEqual(self.shared(ANN), (room.id, [(ANN, True, 1, 1, 1)]))
        self.stamps(BEN, "b1", "b2")
        self.enter(room, BEN)
        self.session(CAT)
        self.assertEqual(self.shared(ANN)[1], [(ANN, True, 1, 1, 1), (BEN, False, 2, 0, 0)])
        self.assertEqual([p[1] for p in self.shared(BEN)[1]], [False, True])
        before = self.ask("/revival/info", ANN)["shared"]
        self.stamps(BEN, "b3")                                              # locked: nothing new to say
        self.assertEqual(self.ask("/revival/info", ANN)["shared"], before)


class HostsServer(unittest.TestCase):
    """The host's own mods are the server's (modroom / modelroom base): locked the same way."""
    def test_the_hosts_models_for_someone_who_has_the_others_off(self):
        base = modelpack.empty()
        base.update(swaps={A: B})
        base["hash"] = modelpack.set_hash(base)
        tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, tmp, ignore_errors=True)
        models = server.modelroom.ModelRoom(offers_dir=os.path.join(tmp, "m"))
        models.set_base(base)
        # the guest changes the same character: kept, though the host's counts for the others
        for who, target in (("guest", B), ("other", B)):
            state, oid, _ = models.offer({"swaps": {A: target}}, who, who)
            self.assertEqual(state, "pending")
            models.answer(oid, True)
        models.set_only_own("guest", True)
        models.set_only_own("host", True)
        self.assertEqual(models.view(["host"], seen_by="guest")["swaps"], {})
        self.assertEqual(models.view(["host", "guest"], seen_by="guest")["swaps"], {A: B})
        self.assertEqual(models.view(["host"], seen_by="host", host=True)["swaps"], {A: B})
        models.set_base(modelpack.empty())
        self.assertEqual(models.view(["host", "guest"], seen_by="host", host=True)["swaps"], {})

    def test_the_host_leaves_the_ticks_they_dont_see_alone(self):
        models = server.modelroom.ModelRoom()
        models.ms = dict(modelpack.empty(), chars={"off": {}, "on": {}, "mine": {}})
        self.assertEqual(models.unseen_off({"off", "mine", "gone", "orig:" + A}, {"mine"}), {"off"})
        self.assertEqual(models.unseen_off({"off", "mine"}, {"off", "on", "mine"}), set())

    def test_the_hosts_wait_too(self):
        base = modelpack.empty()
        base.update(swaps={A: B})
        base["hash"] = modelpack.set_hash(base)
        models = server.modelroom.ModelRoom()
        models.set_base(base)
        mods, stages = server.modroom.ModRoom(), server.stageroom.StageRoom()
        room = mock.Mock(id="1", phase="lobby", people=lambda: list(people), counting_down=lambda: False, watchers={})
        locks = server.modlock.ModLocks(types.SimpleNamespace(rooms={"1": room}), mods, models, stages, lambda r: [])
        people = ["host"]
        locks.update_all()
        self.assertIsNone(locks.get(room))
        people.append("guest")
        locks.update_all()
        models.set_base(modelpack.empty())
        self.assertEqual(models.view(people, lock=locks.get(room))["swaps"], {A: B})
        self.assertEqual(models.view(people)["swaps"], {})
        people.remove("guest")
        locks.update_all()
        self.assertIsNone(locks.get(room))


if __name__ == "__main__":
    unittest.main()
