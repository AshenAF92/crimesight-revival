"""The server's admin page (server/admin.py): password, the shared mods it can remove (and keep out), the log, the
recent matches and each one's details, disconnecting a player."""
import asyncio
import json
import os
import shutil
import tempfile
import time
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
from aiohttp.test_utils import TestClient, TestServer

import admin
import match
import matchlog
import modelpack
import server
import stagemap
from test_player_mods import pack_of

PW = {"X-CSR-Admin": "secret"}


class AdminPage(unittest.TestCase):
    def setUp(self):
        keys = mock.patch("cscrypto._keys", lambda: None)     # no game keys needed here (none in CI either)
        keys.start()
        self.addCleanup(keys.stop)
        self.tmp = tempfile.mkdtemp()
        self.loop = asyncio.new_event_loop()
        asyncio.set_event_loop(self.loop)
        self.app = server.build_app(data_dir=self.tmp, player_mods="accept", idle_reset=True, release="1.0.0",
                                    admin_password="secret")
        async def start():
            client = TestClient(TestServer(self.app))
            await client.start_server()
            return client
        self.client = self.loop.run_until_complete(start())

    def tearDown(self):
        self.loop.run_until_complete(self.client.close())
        self.loop.close()
        shutil.rmtree(self.tmp, ignore_errors=True)

    def get(self, path, headers=PW):
        async def go():
            r = await self.client.get(path, headers=headers)
            return r.status, (await r.json() if r.content_type == "application/json" else await r.read())
        return self.loop.run_until_complete(go())

    def post(self, path, body, headers=PW):
        async def go():
            r = await self.client.post(path, headers=headers, data=json.dumps(body))
            return r.status, await r.json()
        return self.loop.run_until_complete(go())

    def test_password(self):
        self.assertEqual(self.get("/revival/admin/state", {})[0], 403)
        self.assertEqual(self.get("/revival/admin/state", {"X-CSR-Admin": "nope"})[0], 403)
        self.assertEqual(self.get("/revival/admin/state")[0], 200)

    def test_players_in_the_menus(self):
        """Every player with their game open is listed: a game in the menus isn't connected yet, but its launcher checks in."""
        players = lambda: self.get("/revival/admin/state")[1]["players"]      # noqa: E731
        pid = server.derived_ids(3, "76561190000000001")[0]
        self.get("/revival/match?platform_id=76561190000000001", {})
        self.assertEqual(players(), [])             # nobody this server knows
        self.app["api"].s.user(pid)["name"] = "Ann"
        self.app["releases"][pid] = "1.0.0"
        self.get("/revival/match?platform_id=76561190000000001", {})
        self.assertEqual(players(), [{"pid": pid, "name": "Ann", "release": "1.0.0", "room": "", "watching": False,
                                      "connected": False}])
        # in a room: listed once, with the room
        s = mock.Mock(player_id=pid, watching=None)
        s.name, s.ws.closed, s.room.id = "Ann", False, "ABCDEF"
        self.app["hub"].sessions.add(s)
        self.assertEqual([(p["room"], p["connected"]) for p in players()], [("ABCDEF", True)])
        # game closed: gone from the list once the launcher stops checking in
        self.app["hub"].sessions.discard(s)
        self.app["checked_in"][pid] -= admin.CHECKED_IN
        self.assertEqual(players(), [])

    def test_off_without_a_password(self):
        app = server.build_app(data_dir=self.tmp, release="1.0.0")

        async def go():
            client = TestClient(TestServer(app))
            await client.start_server()
            try:
                return (await client.get("/revival/admin/state", headers=PW)).status
            finally:
                await client.close()
        self.assertEqual(self.loop.run_until_complete(go()), 404)

    def test_remove_a_mod_and_keep_it_out(self):
        room = self.app["room"]
        data = pack_of(self.tmp, "good", "bad")
        self.assertEqual(room.offer(data, "Ann", "pa"), "accepted")
        status, mods = self.get("/revival/admin/mods")
        offer = mods["mods"][0]
        self.assertEqual(sorted(m["name"] for m in offer["mods"]), ["bad", "good"])
        bad = next(m for m in offer["mods"] if m["name"] == "bad")
        status, png = self.get(f"/revival/admin/mods/img?oid={offer['oid']}&uid={bad['uid']}&kind=stamps&n=0")
        self.assertEqual(status, 200)
        self.assertTrue(png.startswith(b"\x89PNG"))

        self.assertEqual(self.post("/revival/admin/mods/remove", {"kind": "mod", "oid": offer["oid"],
                                                                  "uid": bad["uid"]})[0], 200)
        self.assertEqual(sorted(m["name"] for m in room.rs["mods"]), ["good"])
        # the launcher offers everything again (a new session, or after a restart): "bad" stays out
        room.drop_players({"pa"})
        room.offer(data, "Ann", "pa")
        self.assertEqual(sorted(m["name"] for m in room.rs["mods"]), ["good"])
        # another player's mod with the same folder name isn't affected
        room.offer(pack_of(self.tmp, "bad"), "Ben", "pb")
        self.assertEqual(sorted(m["name"] for m in room.rs["mods"]), ["bad", "good"])

        removed = self.get("/revival/admin/mods")[1]["removed"]
        self.assertEqual(len(removed), 1)
        self.post("/revival/admin/mods/allow", {"key": removed[0]["key"]})
        room.drop_players({"pa", "pb"})
        room.offer(data, "Ann", "pa")
        self.assertEqual(sorted(m["name"] for m in room.rs["mods"]), ["bad", "good"])

    def test_allow_again_while_still_connected(self):
        """The player stays connected: their launcher offers the same mods again; once allowed, the mod comes back,
        and their offer keeps working (its folder isn't lost when it is looked at again)."""
        room = self.app["room"]
        data = pack_of(self.tmp, "good", "bad")
        room.offer(data, "Ann", "pa")
        offer = self.get("/revival/admin/mods")[1]["mods"][0]
        bad = next(m for m in offer["mods"] if m["name"] == "bad")
        self.post("/revival/admin/mods/remove", {"kind": "mod", "oid": offer["oid"], "uid": bad["uid"]})
        self.assertEqual(room.offer(data, "Ann", "pa"), "accepted")
        self.assertEqual([m["name"] for m in room.rs["mods"]], ["good"])
        self.post("/revival/admin/mods/allow", {"key": f"mod:pa:{bad['uid']}"})
        self.assertEqual(room.offer(data, "Ann", "pa"), "accepted")
        self.assertEqual(sorted(m["name"] for m in room.rs["mods"]), ["bad", "good"])
        self.assertIsNotNone(room.view_pack(["pa"]))

    def test_launcher_is_told_what_is_refused(self):
        """The offer's answer names the removed mods, so that player's launcher doesn't wait for them to arrive."""
        data = pack_of(self.tmp, "good", "bad")
        self.app["room"].offer(data, "Ann", "pa")
        offer = self.get("/revival/admin/mods")[1]["mods"][0]
        bad = next(m for m in offer["mods"] if m["name"] == "bad")
        self.post("/revival/admin/mods/remove", {"kind": "mod", "oid": offer["oid"], "uid": bad["uid"]})

        async def go():
            r = await self.client.post("/revival/mods/offer", data=data, headers={
                "X-CSR-Player": "Ann", "X-CSR-Platform-Id": "76561190000000001", "X-CSR-Version": "1.0.0"})
            return await r.json()
        got = self.loop.run_until_complete(go())
        self.assertEqual(got["refused"], [])          # another Steam account: nothing refused for it
        with mock.patch("server.derived_ids", lambda n, sid: ["pa"]):
            got = self.loop.run_until_complete(go())
        self.assertEqual(got["refused"], [bad["uid"]])

    def test_replaced_characters_by_their_names(self):
        self.assertEqual(admin._names({s: "x" for s in modelpack.SLOTS + modelpack.RULERS}),
                         ["Agatha", "Berkeley", "Catherine", "Dorothy", "Ellery", "Freeman", "Moriarty", "Sherlock", "Traitor"])

    def test_remove_a_scenario(self):
        stages = self.app["stages"]
        lay = {"rooms": []}
        sid = "Stage_CSR_rude"
        self.assertEqual(stages.offer([{"id": sid, "name": "Rude", "layout": lay}], "Ann", "pa"), "accepted")
        self.assertEqual(self.post("/revival/admin/mods/remove", {"kind": "stage", "pid": "pa", "id": sid})[0], 200)
        self.assertEqual(stages.owners(), set())
        stages.offer([{"id": sid, "name": "Rude", "layout": lay}], "Ann", "pa")
        self.assertEqual(stages.owners(), set())                     # refused when sent again
        stages.offer([{"id": sid, "name": "Rude", "layout": {"rooms": [1]}}], "Ann", "pa")
        self.assertEqual(stages.owners(), {"pa"})                    # an edited layout is something else

    def test_remove_waits_for_the_match(self):
        """A match that isn't over keeps using it (stamps, the scenario being played): it goes once that match ends."""
        room, stages, hub = self.app["room"], self.app["stages"], self.app["hub"]
        room.offer(pack_of(self.tmp, "bad"), "Ann", "pa")
        stages.offer([{"id": "Stage_CSR_rude", "name": "Rude", "layout": {"rooms": []}}], "Ann", "pa")
        match = types.SimpleNamespace(members={"pa": {"role": 1}}, recorded=False, phase="playing")
        hub.rooms["000001"] = match
        offer = self.get("/revival/admin/mods")[1]["mods"][0]
        got = self.post("/revival/admin/mods/remove", {"kind": "mod", "oid": offer["oid"],
                                                       "uid": offer["mods"][0]["uid"]})[1]
        self.assertTrue(got["waiting"])
        self.post("/revival/admin/mods/remove", {"kind": "stage", "pid": "pa", "id": "Stage_CSR_rude"})
        self.assertEqual([m["name"] for m in room.rs["mods"]], ["bad"])   # still there during the match
        self.assertEqual(stages.owners(), {"pa"})
        room.drop_players({"pa"})
        room.offer(pack_of(self.tmp, "bad"), "Ann", "pa")                 # offered again: not refused yet
        self.assertEqual([m["name"] for m in room.rs["mods"]], ["bad"])
        self.assertTrue(all(r["waiting"] for r in self.get("/revival/admin/mods")[1]["removed"]))

        match.recorded = True                                              # the match ends
        hub.on_ended()
        self.assertEqual(room.rs["mods"], [])
        self.assertEqual(stages.owners(), set())
        room.offer(pack_of(self.tmp, "bad"), "Ann", "pa")                 # and from now on it is refused
        self.assertEqual(room.rs["mods"], [])

    def test_a_restart_ends_the_wait(self):
        """A restart ends every match: what was waiting is refused from then on."""
        self.app["api"].s.db["removed_mods"] = {"mod:pa:x": {"kind": "mod", "pid": "pa", "uid": "x", "waiting": True}}
        self.app["api"].s.save()
        app = server.build_app(data_dir=self.tmp, player_mods="accept", release="1.0.0", admin_password="secret")
        self.assertEqual(app["api"].s.db["removed_mods"]["mod:pa:x"].get("waiting"), None)
        self.assertTrue(app["room"].blocked("mod:pa:x"))

    def test_announcement(self):
        """Sent from the page, it reaches the launchers with the match info until it expires; empty takes it down."""
        def match_info():
            async def go():
                r = await self.client.get("/revival/match?platform_id=76561190000000001")
                return await r.json()
            return self.loop.run_until_complete(go())
        self.assertIsNone(match_info()["announce"])
        self.post("/revival/admin/announce", {"text": "  Restart\nat 21:00  ", "minutes": 30})
        got = match_info()["announce"]
        self.assertEqual(got["text"], "Restart at 21:00")                  # one line
        self.assertTrue(1790 <= got["left"] <= 1800)
        self.assertEqual(self.get("/revival/admin/state")[1]["announcement"]["text"], "Restart at 21:00")
        self.app["api"].s.db["announcement"]["until"] = time.time() - 1      # expired
        self.assertIsNone(match_info()["announce"])
        self.post("/revival/admin/announce", {"text": "Again", "minutes": 30})
        self.post("/revival/admin/announce", {"text": ""})
        self.assertIsNone(match_info()["announce"])

    def test_log_and_matches(self):
        with open(os.path.join(self.tmp, "server.log"), "w", encoding="utf-8") as f:
            f.write("".join(f"line {i}\n" for i in range(1000)))
        lines = self.get("/revival/admin/log?lines=100")[1]["lines"]
        self.assertEqual(len(lines), 100)
        self.assertEqual(lines[-1], "line 999")
        os.makedirs(os.path.join(self.tmp, "match_logs"))
        with open(os.path.join(self.tmp, "match_logs", "2026-12.jsonl"), "w", encoding="utf-8") as f:
            for i in range(3):
                f.write(json.dumps({"match_id": f"m{i}", "date": 100 + i, "ended": 200 + i, "winner": "sherlock",
                                    "players": [{"name": "Ann", "role": "detective", "bot": False}]}) + "\n")
        got = self.get("/revival/admin/matches")[1]["matches"]
        self.assertEqual([m["id"] for m in got], ["m2", "m1", "m0"])     # newest first

    @staticmethod
    def quiet():
        return mock.patch.object(match.log, "exception")

    def log_of(self, mid, stage, turns=1, **ref):
        """A match log with those turns, everyone on the squares of ref."""
        ref = dict({"pawns": [{"pawnId": 0, "gridId": 10, "roomId": 3, "gridList": [{"gridId": 11, "roomId": 3}]},
                              {"pawnId": 1, "gridId": -10, "roomId": 4}]}, **ref)
        ml = matchlog.MatchLog(self.tmp, mid, stage, {"max_turn": 10},
                               {"p1": {"name": "Ann", "role": 2}, "b1": {"name": "AI", "role": 1, "bot": True}}, 1, 0,
                               match.ROLE_KEY)
        for n in range(1, turns + 1):
            ml.turn_state(n, ref)
            ml.turn_orders(n, [{"pawnId": 0, "type": 2, "grid": 11}], {0: "M"}, False, {0: ("criminal", "p1")})
            ml.turn_end(n, dict(ref, pawns=[{"pawnId": 0, "gridId": 11, "roomId": 3}]))
        return ml

    def test_a_past_match(self):
        ml = self.log_of("m1", match.STAGES[0], turns=2, roomList=[{"roomId": 7, "gridList": [{"gridId": 12}]}],
                         threatList=[{"uniqId": 50, "gridId": 12, "roomId": 7, "isWitness": 1}])
        ml.tried(1, "p1", "x", "no", {})
        ml.finish("moriarty", "kill")
        self.assertEqual(self.get("/revival/admin/match?id=m1", {})[0], 403)
        got = self.get("/revival/admin/match?id=m1")[1]
        m = got["match"]
        self.assertEqual((m["killer"], m["target"], m["winner"], got["live"]), (1, 0, "moriarty", False))
        self.assertEqual(got["how"], "Ann killed the target")
        self.assertEqual([t["end"][0][8] for t in m["turns"]], [11, 11])        # the square where they end the turn
        self.assertEqual((m["turns"][0]["threat_squares"], m["traitor"]), ([[50, 12, 0]], 1))
        self.assertNotIn("tries", m)
        self.assertEqual(got["squares"], stagemap.SQUARES[match.STAGES[0]])
        self.assertEqual(self.get("/revival/admin/match?id=nope")[0], 404)
        self.assertEqual(self.get("/revival/admin/match")[0], 404)

    LAYOUT = {"base": "Stage_Yokn", "rooms": [{"src": 0, "i": -1, "j": 0, "rot": 0},                     # 3x2
                                               {"src": 2, "i": 2, "j": 0, "rot": 1},                      # 2x2, a corner apart
                                               {"src": 14, "from": "Stage_Yokn_v1030", "i": -2, "j": 1}]}  # 1x1

    def test_custom_scenario_map(self):
        """The whole scenario from the first turn, with the game's room ids where they are known."""
        rooms = stagemap.rooms_of(self.LAYOUT)
        self.assertEqual([sorted(r) for r in rooms], [[-11, -10, 0, 1, 10, 11], [21, 30, 31], [20], [-21]])
        ml = self.log_of("new", "Stage_CSR_x", turns=0)
        ml.rooms(rooms)
        ref = {"pawns": [{"pawnId": 0, "gridId": 10, "roomId": 3, "gridList": [{"gridId": 30, "roomId": 5}]}],
               "gaspipeList": [{"uniqId": 60, "roomId": 8}], "csrObjects": {"gas": [[60, -21, 1, 1]]}}
        ml.turn_state(1, ref)
        ml.finish("draw")
        got = self.get("/revival/admin/match?id=new")[1]
        self.assertEqual(got["squares"], {"-11": 3, "-10": 3, "0": 3, "1": 3, "10": 3, "11": 3, "21": 5, "30": 5, "31": 5,
                                          "20": "r2", "-21": 8})
        self.assertFalse({"rooms", "room_ids"} & set(got["match"]))
        # from before the log had the rooms: no map
        self.log_of("old", "Stage_CSR_x").finish("draw")
        self.assertEqual(self.get("/revival/admin/match?id=old")[1]["squares"], {})

    def test_custom_scenario_rooms_at_the_start(self):
        """A match on a custom scenario gets its rooms from the layout its players share."""
        self.app["stages"].offer([{"id": "Stage_CSR_x", "name": "X", "layout": self.LAYOUT}], "Ann", "p1")
        room = match.Room(self.app["hub"], "ABCDEF", mock.Mock(player_id="p1"))
        room.members["p1"] = {"name": "Ann", "role": 2}
        room.control = mock.AsyncMock()
        for stage, rooms in (("Stage_CSR_x", stagemap.rooms_of(self.LAYOUT)), ("Stage_CSR_gone", None)):
            room.current_stage = stage
            with mock.patch.object(match, "COUNTDOWN_SECONDS", 0):
                self.loop.run_until_complete(room._countdown())
            self.assertEqual(room.mlog.rec["rooms"], rooms)

    def test_layouts_it_cannot_read(self):
        for lay in (None, {}, {"rooms": []}, {"base": "Stage_New", "rooms": [{"src": 0, "i": 0, "j": 0}]},
                    {"base": "Stage_Yokn", "rooms": [{"src": 99, "i": 0, "j": 0}]},
                    {"base": "Stage_Yokn", "rooms": [{"src": 0, "i": 0, "j": 9}]},                 # off the grid
                    {"base": "Stage_Yokn", "rooms": [{"src": 0, "i": float("inf"), "j": 0}]},
                    {"base": "Stage_Yokn", "rooms": [{"src": 1, "i": 0, "j": 0}, {"src": 5, "i": 0, "j": 1}]}):   # overlap
            self.assertIsNone(stagemap.rooms_of(lay))

    def test_every_scenario_has_its_map(self):
        self.assertEqual(set(stagemap.ROOMS), set(match.STAGES))
        for stage, rooms in stagemap.ROOMS.items():
            self.assertEqual(sorted(rooms), list(range(len(rooms))), stage)
            self.assertEqual(sum(map(len, rooms.values())), len(stagemap.SQUARES[stage]), stage)   # no square in two rooms

    def test_a_live_match(self):
        room = match.Room(self.app["hub"], "ABCDEF", mock.Mock(player_id="p1"))
        self.app["hub"].rooms["ABCDEF"] = room
        row = lambda: self.get("/revival/admin/state")[1]["rooms"][0]["match"]      # noqa: E731
        room.match_id, room.mlog = "live", self.log_of("live", match.STAGES[0])
        self.assertIsNone(row())                    # in the lobby: that log is the last match's
        self.assertEqual(self.get("/revival/admin/match?id=live")[0], 404)
        room.phase, room.taking_orders = "playing", True
        self.assertEqual(row(), "live")
        got = self.get("/revival/admin/match?id=live")[1]
        self.assertEqual((got["live"], got["ordering"], len(got["match"]["turns"])), (True, True, 1))
        room.recorded = True                        # over, its result on screen
        self.assertFalse(self.get("/revival/admin/match?id=live")[1]["live"])

    def test_names_of_the_new_characters(self):
        room = match.Room(self.app["hub"], "ABCDEF", mock.Mock(player_id="p1"))
        self.assertEqual(room.cast_names(), {})
        room.roster = {"positions": {"PawnTypeData_A": None, "PawnTypeData_C": "c1"}, "traitor": None}
        self.app["hub"].model_room = mock.Mock(view=lambda *a, **k: {"chars": {"c1": {"name": "Zoe"}}})
        self.assertEqual(room.cast_names(), {2: "Zoe"})
        # through the start of a match, and a failure there never stops it
        for view, names in ((self.app["hub"].model_room.view, {"2": "Zoe"}), (mock.Mock(side_effect=KeyError), None)):
            self.app["hub"].model_room.view = view
            room.control = mock.AsyncMock()
            with mock.patch.object(match, "COUNTDOWN_SECONDS", 0), self.quiet():
                self.loop.run_until_complete(room._countdown())
            room.control.assert_awaited_with("StartMatch", None)
            self.assertEqual(room.mlog and room.mlog.rec["cast"], names)
        ml = self.log_of("m", match.STAGES[0])
        ml.cast({2: "Zoe"})
        ml.finish("draw")
        self.assertEqual(self.get("/revival/admin/match?id=m")[1]["match"]["cast"], {"2": "Zoe"})

    def test_ai_player_switch(self):
        state = lambda: self.get("/revival/admin/state")[1]["ai_player"]      # noqa: E731
        press = lambda **body: self.assertEqual(self.post("/revival/admin/ai_player", body)[0], 200)      # noqa: E731
        folder = os.path.join(self.tmp, "ai_player")
        self.assertIsNone(state())                      # off by default
        self.assertEqual(self.post("/revival/admin/ai_player", {"on": True}, {})[0], 403)
        press(take_out=True)                            # nothing to take out
        self.assertIsNone(state())
        press(on=True)
        first = self.app["hub"].ai_player
        press(on=True)                                  # already on: the same one
        self.assertIs(self.app["hub"].ai_player, first)
        self.assertEqual(state(), {"name": "Claude", "room": ""})
        self.assertIn("board.json", os.listdir(folder))
        press(on=False)
        self.assertIsNone(state())
        self.assertEqual(os.listdir(folder), [])
        press(on=True)
        self.assertIsNot(self.app["hub"].ai_player, first)
        self.loop.run_until_complete(first.loop)        # the one turned off ends on its own

    def test_ai_player_switch_is_kept(self):
        """A restart (every release does one) leaves the AI player as it was."""
        def restarted(password="secret"):
            app = server.build_app(data_dir=self.tmp, idle_reset=True, release="1.0.0", admin_password=password)

            async def run():
                async with TestClient(TestServer(app)):
                    ai = app["hub"].ai_player
                    return ai and (ai.name, ai.loop is not None and not ai.loop.done())
            return self.loop.run_until_complete(run())
        self.assertIsNone(restarted())
        self.post("/revival/admin/ai_player", {"on": True})
        self.assertEqual(restarted(), ("Claude", True))     # on, and running
        self.assertEqual(restarted(), ("Claude", True))     # turning the server off isn't turning the switch off
        self.assertIsNone(restarted(password=""))           # no admin page to turn it off from
        ai = self.app["hub"].ai_player
        self.post("/revival/admin/ai_player", {"on": False})
        self.loop.run_until_complete(ai.loop)
        self.assertIsNone(restarted())

    def test_disconnect(self):
        closed = []

        async def close():
            closed.append(1)
        class Sess:
            player_id = "pa"
            ws = types.SimpleNamespace(closed=False, close=close)
        self.app["hub"].sessions.add(Sess())
        self.assertEqual(self.post("/revival/admin/disconnect", {"pid": "pa"})[1]["closed"], 1)
        self.assertEqual(closed, [1])


class LauncherRefusedMods(unittest.TestCase):
    """The launcher doesn't hold the game back waiting for mods the server refuses."""

    def setUp(self):
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)

    def own(self, *names):
        import modpack
        folders = []
        for n in names:
            pack_of(self.tmp, n)
            folders.append(os.path.join(self.tmp, "src", n))
        return modpack.room_set([modpack.load_mod(f, "owner") for f in folders])

    def run_offer(self, own, room, refused):
        import core
        import sessions

        def offer(url, pw, rs, player, sid, refused=None):
            refused.extend(refused_uids)
            return "accepted"
        refused_uids = refused
        ctx = types.SimpleNamespace(log=lambda *a: None)
        with mock.patch.object(core, "my_room_set", lambda cfg: own), \
                mock.patch.object(core, "steam_account", lambda: ("1", "Ann")), \
                mock.patch.object(core, "offer_mods", offer), \
                mock.patch.object(core, "server_info", side_effect=AssertionError("waited")) as info:
            got = sessions._offer_own(ctx, {}, "http://x", "", room)
        return got, info.called

    def test_no_wait_for_refused(self):
        own = self.own("good", "bad")
        room = self.own("good")
        bad = next(m["uid"] for m in own["mods"] if m["name"] == "bad")
        got, waited = self.run_offer(own, room, [bad])
        self.assertIs(got, room)
        self.assertFalse(waited)

    def test_still_waits_for_the_others(self):
        own = self.own("good", "bad")
        bad = next(m["uid"] for m in own["mods"] if m["name"] == "bad")
        with self.assertRaises(AssertionError):           # "good" isn't in the room: it waits for it
            self.run_offer(own, self.own(), [bad])


class LauncherAnnounce(unittest.TestCase):
    def test_file_for_the_plugin(self):
        import core
        tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, tmp, True)
        with mock.patch.object(core, "live_dir", lambda gd: tmp):
            core.set_announce("game", {"id": "1", "text": "Héllo", "left": 60})
            with open(os.path.join(tmp, "announce.json"), encoding="utf-8") as f:
                got = json.load(f)
            self.assertEqual(got["text"], "Héllo")
            self.assertTrue(time.time() + 55 < got["until"] <= time.time() + 61)
            core.set_announce("game", None)
            self.assertFalse(os.path.exists(os.path.join(tmp, "announce.json")))


if __name__ == "__main__":
    unittest.main()
