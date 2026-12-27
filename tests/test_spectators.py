"""Spectators (server/watch.py): a public match in progress offers spectator slots in the room list; a spectator gets
the match from a Sherlock seat, paced by their game, and nothing they do reaches the match or the players."""
import asyncio
import json
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import match
import watch

M = match
S, D, W, I = M.ROLE_CRIMINAL, M.ROLE_DETECTIVE, M.ROLE_WATSON, M.ROLE_IRENE
STAGE = {"matchItemCount": 42, "foodCount": 17, "weaponCount": 15}
LOOP = asyncio.new_event_loop()


def run(coro):
    return LOOP.run_until_complete(coro)


def settle(seconds=0.6):
    """Lets the spectators' catch-up (watch.run) go on."""
    run(asyncio.sleep(seconds))


class FakeStore:
    def __init__(self):
        self.users = {}
        self.sessions = {}
        self.path = "db.json"

    def user(self, pid):
        return self.users.setdefault(pid, {"name": pid, "match_count": 0})

    def save(self):
        pass


class Game(M.Session):
    """A connected game: keeps what it gets."""

    def __init__(self, hub, pid):
        super().__init__(hub, types.SimpleNamespace(closed=False))
        self.player_id = self.name = pid
        self.got = []
        hub.sessions.add(self)

    async def send(self, msg):
        self.got.append(msg)

    def controls(self):
        return [next(iter(m[5]["Control"])) for m in self.got
                if m[0] == M.EVENT and isinstance(m[5].get("Control"), dict)]

    def control(self, cmd):
        return [m[5]["Control"][cmd] for m in self.got
                if m[0] == M.EVENT and isinstance(m[5].get("Control"), dict) and cmd in m[5]["Control"]]

    def text(self):
        return json.dumps(self.got)


class Room:
    """A public room of people (player id -> role) and `bots` AIs, taken to the start of its match."""

    def __init__(self, roles, bots=0, private=False, is_async=False):
        h = self.hub = M.Hub(types.SimpleNamespace(s=FakeStore()))
        self.games = {pid: Game(h, pid) for pid in roles}
        owner, *rest = roles
        run(h.p_ReserveRoom(self.games[owner], {}))
        r = self.room = self.games[owner].room
        r.settings.update({"capacity": len(roles) + bots, "private": private, "async": is_async,
                           "irene_count": list(roles.values()).count(I), "watson_count": list(roles.values()).count(W)})
        r.fill_bots()
        for pid in rest:
            run(h.p_EnterRoom(self.games[pid], {"id": r.id}))
        with mock.patch.object(M, "COUNTDOWN_SECONDS", 0), \
                mock.patch.object(M.matchlog, "MatchLog", lambda *a, **k: None):
            run(r.p_StartCountDown(self.games[owner], {"player_ids": list(roles), "roles": list(roles.values())}))
            run(r.countdown_task)
        for pid, g in self.games.items():
            run(r.p_PrepareMatchData(g, {"additional_data": dict(STAGE)}))

    def watcher(self, pid="fan"):
        g = Game(self.hub, pid)
        res = run(self.hub.p_EnterRoom(g, {"id": self.room.id}))
        return g, res["result"]

    def call(self, game, proc, p=None):
        return run(self.hub.call(game, "match." + proc, p or {}))


class Listing(unittest.TestCase):
    def test_public_match_in_progress_can_be_watched(self):
        r = Room({"mo": S, "sh": D})
        self.assertTrue(watch.can_watch(r.room, "fan"))
        self.assertFalse(watch.can_watch(r.room, "sh"))          # a player of the match
        row = json.loads(watch.row(r.room)[len(watch.WATCH_PREFIX):])
        self.assertEqual((row["watching"], row["slots"]), (0, watch.WATCH_SLOTS))
        self.assertEqual({p["name"]: p["role"] for p in row["players"]}, {"mo": "criminal", "sh": "detective"})

    def test_private_and_async_matches_cannot(self):
        self.assertFalse(watch.can_watch(Room({"mo": S, "sh": D}, private=True).room, "fan"))
        self.assertFalse(watch.can_watch(Room({"mo": S, "sh": D}, is_async=True).room, "fan"))

    def test_room_waiting_for_players_cannot(self):
        h = M.Hub(types.SimpleNamespace(s=FakeStore()))
        run(h.p_ReserveRoom(Game(h, "a"), {}))
        room = next(iter(h.rooms.values()))
        room.settings["private"] = False
        self.assertFalse(watch.can_watch(room, "fan"))

    def test_room_list(self):
        import server
        r = Room({"mo": S, "sh": D})
        r.hub.api.s.sessions["ssid"] = "fan"
        api = types.SimpleNamespace(hub=r.hub, s=r.hub.api.s, ws_url=lambda: "ws://x/ws",
                                    _async_forfeit=None)
        rooms = server.Api.match_ListRooms(api, {}, "ssid")["rooms"]
        self.assertEqual(len(rooms), 1)
        self.assertTrue(rooms[0]["owner_name"].startswith(watch.WATCH_PREFIX))
        self.assertTrue(rooms[0]["available"])
        # the game's own way into a match (by its id, as a rejoin does) finds it too
        self.assertEqual(len(server.Api.match_ListRooms(api, {"id": r.room.id}, "ssid")["rooms"]), 1)
        r.hub.api.s.sessions["ssid2"] = "sh"         # its players don't get it as a match to watch
        self.assertFalse(any(x["owner_name"].startswith(watch.WATCH_PREFIX)
                             for x in server.Api.match_ListRooms(api, {}, "ssid2")["rooms"]))


class Watching(unittest.TestCase):
    def test_spectator_gets_the_sherlock_seat(self):
        r = Room({"mo": S, "sh": D})
        g, res = r.watcher()
        self.assertTrue(res["success"])
        self.assertEqual(r.room.watch_seat, "sh")
        settle()
        self.assertNotIn("RoleData", g.controls())                           # held until their game is ready
        r.call(g, "PrepareMatchData", {"additional_data": dict(STAGE)})
        settle()
        self.assertIn("RoleData", g.controls())
        self.assertEqual(g.control("RoleData")[0]["weaponList"], [])          # Sherlock's: no weapons
        self.assertNotIn("sh", g.text().replace('"PlayerName": "sh"', ""))  # their game takes the seat as its own
        enter = g.control("Enter")[0]
        self.assertEqual(enter["PlayerId"], "fan")
        sent = next(m for m in g.got if m[0] == M.EVENT and "Enter" in (m[5].get("Control") or {}))
        self.assertEqual(sent[3]["var"]["random_seed"], r.room.vars["random_seed"])   # the stage layout's seed
        self.assertEqual(g.control("CsrWatch")[0], {"On": "1", "PlayerId": "fan", "PlayerName": "sh",
                                                   "OwnName": "fan"})      # the seat's name, and their own for after
        self.assertNotIn("fan", r.room.members)

    def test_never_the_killer_or_the_target(self):
        r = Room({"mo": S, "sh": D})
        g, _ = r.watcher()
        role = r.call(g, "GetRole")["result"]
        self.assertEqual((role["role"], role["killer"], role["target"]), (D, -1, -1))

    def test_moriarty_private_channel_is_not_sent(self):
        r = Room({"mo": S, "ir": I, "sh": D})
        g, _ = r.watcher()
        settle()
        before = len(g.got)
        with mock.patch.object(M.Room, "on_player_message", lambda *a, **k: asyncio.sleep(0)), \
                mock.patch.object(M.Room, "private_team", lambda *a, **k: "moriarty"):
            run(r.hub.publish(r.games["mo"], [16, 1, {}, r.room.topic, [], {"tag": "stamp", "id": 0}]))
        settle()
        self.assertEqual(len(g.got), before)

    def test_someone_outside_the_room_neither_hears_it_nor_sends_to_it(self):
        r = Room({"mo": S, "sh": D})
        out = Game(r.hub, "out")
        run(r.hub.dispatch(out, [M.SUBSCRIBE, 1, {}, r.room.topic]))
        run(r.room.control("ChangeSettings", None))
        self.assertEqual(out.controls(), [])
        before = len(r.games["sh"].got)
        run(r.hub.publish(out, [M.PUBLISH, 1, {}, r.room.topic, [], {"Control": {"Breakup": None}}]))
        self.assertEqual(len(r.games["sh"].got), before)

    def test_ai_sherlock_seat(self):
        r = Room({"mo": S}, bots=1)
        seat = r.room.watch_seat
        self.assertTrue(r.room.members[seat].get("bot"))
        g, _ = r.watcher()
        settle()
        r.call(g, "PrepareMatchData", {"additional_data": dict(STAGE)})
        settle()
        self.assertEqual(len(g.control("RoleData")), 1)
        self.assertEqual(g.control("RoleData")[0]["weaponList"], [])
        self.assertNotEqual(r.games["mo"].control("RoleData")[0]["weaponList"], [])        # Moriarty's own

    def test_paced_by_the_spectators_game(self):
        r = Room({"mo": S, "sh": D})
        for g in r.games.values():
            r.call(g, "SetCommandPhase", {"reference_data": {"turn": 1, "pawns": []}})
        self.assertIn("StartCommandPhase", r.games["sh"].controls())
        w, _ = r.watcher()
        settle()
        self.assertNotIn("StartCommandPhase", w.controls())       # held until their game is ready for it
        self.assertEqual(w.replay["wait"], "PrepareMatchData")
        r.call(w, "PrepareMatchData", {"additional_data": dict(STAGE)})
        settle()
        r.call(w, "SetCommandPhase", {"reference_data": {"turn": 1, "pawns": []}})
        settle()
        self.assertIn("StartCommandPhase", w.controls())
        self.assertTrue(w.replay.get("live"))
        self.assertEqual(w.control("CsrCatchUp")[-1], {"On": "0"})

    def _to_actions(self):
        """A match whose players have given turn 1's orders, watched from its start up to that command phase."""
        r = Room({"mo": S, "sh": D})
        w, _ = r.watcher()
        settle()
        r.call(w, "PrepareMatchData", {"additional_data": dict(STAGE)})
        settle()
        for g in list(r.games.values()) + [w]:
            r.call(g, "SetCommandPhase", {"reference_data": {"turn": 1, "pawns": []}})
        settle()
        return r, w

    def test_actions_wait_for_the_spectators_orders(self):
        r, w = self._to_actions()
        for g in r.games.values():
            r.call(g, "SetActionPhase", {"payload": {"list": []}})
        settle()
        self.assertNotIn("StartActionPhase", w.controls())           # their game still shows the orders phase
        self.assertEqual(w.control("CsrWatch")[-1], {"On": "1", "Orders": "1"})   # the plugin ends it
        r.call(w, "SetActionPhase", {"payload": {"list": []}})
        settle(1.5)
        self.assertIn("StartActionPhase", w.controls())
        self.assertEqual(w.control("CsrWatch")[-1], {"On": "1", "Orders": "0"})

    def test_caught_up_during_the_actions_stays_fast_until_played(self):
        """Joining during the actions: the catch-up reaches them as the players play them, and at normal speed their
        game would stay that far behind for the rest of the match."""
        r, _ = self._to_actions()
        for g in r.games.values():
            r.call(g, "SetActionPhase", {"payload": {"list": []}})
        settle()
        w, _ = r.watcher("late")
        settle()
        r.call(w, "PrepareMatchData", {"additional_data": dict(STAGE)})
        settle()
        r.call(w, "SetCommandPhase", {"reference_data": {"turn": 1, "pawns": []}})
        settle()
        r.call(w, "SetActionPhase", {"payload": {"list": []}})
        settle(1.5)
        self.assertIn("StartActionPhase", w.controls())
        self.assertTrue(w.replay.get("live"))
        self.assertEqual(w.control("CsrCatchUp")[-1]["On"], "1")      # still fast: their game plays the actions
        r.call(w, "SetTurnEnd", {"reference_data": {"turn": 1, "pawns": []}})
        settle()
        self.assertEqual(w.control("CsrCatchUp")[-1], {"On": "0"})

    def test_results_wait_for_their_turn_end(self):
        """A match ending at a turn's end (murder, or the final turn): the results once their game has played it."""
        r, w = self._to_actions()
        for g in list(r.games.values()) + [w]:
            r.call(g, "SetActionPhase", {"payload": {"list": []}})
        settle(1.5)
        self.assertIn("StartActionPhase", w.controls())
        run(r.room.end_by_kill())
        settle()
        self.assertNotIn("StartResultPhase", w.controls())            # their game still plays the actions
        self.assertEqual(w.control("CsrWatch")[-1], {"On": "1", "Orders": "0"})
        r.call(w, "SetTurnEnd", {"reference_data": {"turn": 1, "pawns": []}})
        settle()
        self.assertIn("StartResultPhase", w.controls())
        self.assertEqual(w.control("CsrWatch")[-1], {"On": "0"})

    def test_orders_given_before_the_players_do_not_hold_it(self):
        r, w = self._to_actions()
        r.call(w, "SetActionPhase", {"payload": {"list": []}})     # its own timer ran out first
        for g in r.games.values():
            r.call(g, "SetActionPhase", {"payload": {"list": []}})
        settle(1.5)
        self.assertIn("StartActionPhase", w.controls())
        self.assertNotIn({"On": "1", "Orders": "1"}, w.control("CsrWatch"))

    def test_ready_signals_again_while_held(self):
        """Their game may reach a wait for everyone's "done waiting" after the recorded ones came (the match over)."""
        r = Room({"mo": S, "sh": D})
        run(r.hub.publish(r.games["mo"], [16, 1, {}, r.room.topic, [], {"tag": "endWaitInstruct", "id": 0}]))
        with mock.patch.object(watch, "HEARTBEAT", 0.2):
            g, _ = r.watcher()
            settle()
            r.call(g, "PrepareMatchData", {"additional_data": dict(STAGE)})
            settle(0.5)
            n = [m[5] for m in g.got if m[0] == M.EVENT].count({"tag": "endWaitInstruct", "id": 0})
            settle(0.5)
            self.assertGreater([m[5] for m in g.got if m[0] == M.EVENT].count({"tag": "endWaitInstruct", "id": 0}), n)
            r.call(g, "LeaveRoom")
            settle(0.3)

    def test_ready_signals_after_the_end(self):
        """The answer before the results also waits for everyone's: the signals go on until they leave."""
        r = Room({"mo": S, "sh": D})
        run(r.hub.publish(r.games["mo"], [16, 1, {}, r.room.topic, [], {"tag": "endWaitInstruct", "id": 0}]))
        with mock.patch.object(watch, "HEARTBEAT", 0.2):
            g, _ = r.watcher()
            settle()
            r.call(g, "PrepareMatchData", {"additional_data": dict(STAGE)})
            run(r.room.forfeit("mo", reason="surrenders"))
            settle()
            self.assertIsNone(g.replay)                                     # the match is over for them
            count = lambda: [m[5] for m in g.got if m[0] == M.EVENT].count({"tag": "endWaitInstruct", "id": 0})
            n = count()
            settle(0.5)
            self.assertGreater(count(), n)
            r.call(g, "Rematch")                                            # home: no more
            settle(0.3)
            n = count()
            settle(0.5)
            self.assertEqual(count(), n)

    def test_four_slots(self):
        r = Room({"mo": S, "sh": D})
        for n in range(watch.WATCH_SLOTS):
            self.assertTrue(r.watcher(f"fan{n}")[1]["success"])
        self.assertFalse(watch.has_slot(r.room))
        self.assertFalse(r.watcher("late")[1]["success"])


class PlayersUnaffected(unittest.TestCase):
    def test_spectator_calls_do_not_touch_the_match(self):
        r = Room({"mo": S, "sh": D})
        g, _ = r.watcher()
        pending = json.dumps(r.room.pending)
        r.call(g, "SetCommandPhase", {"reference_data": {"turn": 1, "pawns": []}})
        r.call(g, "SetActionPhase", {"payload": {"list": [{"type": 5}]}})
        r.call(g, "Abandon", {"message": ""})
        self.assertEqual(json.dumps(r.room.pending), pending)
        self.assertFalse(r.room.recorded)
        self.assertEqual(r.room.phase, "playing")

    def test_spectator_publishes_reach_nobody(self):
        r = Room({"mo": S, "sh": D})
        g, _ = r.watcher()
        before = {p: len(x.got) for p, x in r.games.items()}
        run(r.hub.publish(g, [16, 1, {}, r.room.topic, [], {"tag": "ping", "id": 0}]))
        self.assertEqual({p: len(x.got) for p, x in r.games.items()}, before)

    def test_players_get_only_the_count(self):
        r = Room({"mo": S, "sh": D})
        before = {p: len(x.got) for p, x in r.games.items()}
        g, _ = r.watcher()
        settle()
        for p, x in r.games.items():
            self.assertEqual(len(x.got), before[p] + 1)
            self.assertEqual(x.control("CsrWatchers"), [{"Count": "1"}])
            self.assertNotIn("fan", x.text())
        self.assertFalse(any(e[1].get("Control", {}).get("CsrWatchers") for e in r.room.watch_log))

    def test_spectators_get_the_count_too(self):
        r = Room({"mo": S, "sh": D})
        g, _ = r.watcher()
        settle()
        r.call(g, "PrepareMatchData", {"additional_data": dict(STAGE)})
        settle()
        g2, _ = r.watcher("fan2")
        settle()
        self.assertEqual(g.control("CsrWatchers")[-1], {"Count": "2"})      # counting themselves
        g.got.clear()
        run(r.room.catch_up_signal(g, False))                               # caught up: the count again
        self.assertEqual(g.control("CsrWatchers"), [{"Count": "2"}])

    def test_count_goes_down_when_they_leave(self):
        r = Room({"mo": S, "sh": D})
        g, _ = r.watcher()
        g2, _ = r.watcher("fan2")
        settle()
        r.call(g, "LeaveRoom")
        settle(0.1)
        self.assertEqual([c["Count"] for c in r.games["mo"].control("CsrWatchers")], ["1", "2", "1"])
        run(r.room.leave(g2, disconnected=True))
        settle(0.1)
        self.assertEqual(r.games["sh"].control("CsrWatchers")[-1], {"Count": "0"})

    def test_returning_player_gets_the_count(self):
        r = Room({"mo": S, "sh": D})
        r.watcher()
        settle()
        sh = r.games["sh"]
        sh.got.clear()
        run(r.room.catch_up_signal(sh, False))
        self.assertEqual(sh.control("CsrWatchers"), [{"Count": "1"}])

    def test_live_messages_only_through_the_recording(self):
        r = Room({"mo": S, "sh": D})
        g, _ = r.watcher()
        settle()
        g.replay["wait"] = "SetCommandPhase"        # their game is behind: nothing jumps the queue
        n = len(g.got)
        run(r.room.control("Sync", {"Data": {}}))
        self.assertEqual(len(g.got), n)


class Leaving(unittest.TestCase):
    def test_leave_and_disconnect(self):
        r = Room({"mo": S, "sh": D})
        g, _ = r.watcher()
        r.call(g, "LeaveRoom")
        self.assertEqual(r.room.watchers, {})
        self.assertIsNone(g.room)
        g2, _ = r.watcher("fan2")
        run(r.room.leave(g2, disconnected=True))
        self.assertEqual(r.room.watchers, {})
        self.assertEqual(set(r.room.members), {"mo", "sh"})

    def test_results_then_home(self):
        r = Room({"mo": S, "sh": D})
        g, _ = r.watcher()
        settle()
        r.call(g, "PrepareMatchData", {"additional_data": dict(STAGE)})
        run(r.room.forfeit("mo", reason="surrenders"))
        settle()
        self.assertIn("Abandon", g.controls())
        self.assertEqual(g.control("CsrWatch")[-1], {"On": "0"})     # their input back for the results
        self.assertIsNone(g.replay)
        self.assertFalse(watch.watching(r.room))                    # the slot is free
        r.call(g, "Rematch")
        self.assertIn("Breakup", g.controls())
        self.assertEqual(r.room.watchers, {})

    def test_match_over_and_room_closed_while_catching_up(self):
        r = Room({"mo": S, "sh": D})
        g, _ = r.watcher()
        settle()                                                    # held: their game is still loading
        run(r.room.forfeit("mo", reason="surrenders"))
        for pid in ("mo", "sh"):
            r.call(r.games[pid], "LeaveRoom")
        self.assertIn(r.room.id, r.hub.rooms)                       # open while they catch up
        r.call(g, "PrepareMatchData", {"additional_data": dict(STAGE)})
        settle()
        self.assertIn("Abandon", g.controls())                      # the end all the same
        self.assertEqual(g.control("CsrWatch")[-1], {"On": "0"})
        self.assertNotIn(r.room.id, r.hub.rooms)                    # closed once they are done


if __name__ == "__main__":
    unittest.main()
