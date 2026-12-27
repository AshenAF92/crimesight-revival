"""A whole match through the server (server/match.py), the way the games drive it: countdown, start, turns
(orders, actions, end of turn) and every way it can end: murder, arrest on the last turn, final deduction
(right, wrong, a teammate who accused wrong), surrender. Only the network is faked."""
import asyncio
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import match

M = match
S, D, W, I = M.ROLE_CRIMINAL, M.ROLE_DETECTIVE, M.ROLE_WATSON, M.ROLE_IRENE
STAGE = {"matchItemCount": 42, "foodCount": 17, "weaponCount": 15}


class FakeStore:
    def __init__(self):
        self.users = {}
        self.path = "db.json"

    def user(self, pid):
        return self.users.setdefault(pid, {"name": pid, "match_count": 0})

    def save(self):
        pass


def session(pid):
    s = types.SimpleNamespace(player_id=pid, name=pid, subs={}, room=None, replay=None, watching=None, remote="",
                              ws=types.SimpleNamespace(closed=False))
    s.sub_for = lambda topic: None

    async def send(msg):
        pass
    s.send = send
    return s


LOOP = asyncio.new_event_loop()


def run(coro):
    return LOOP.run_until_complete(coro)


def pawn(pid, grid, room, weapon=False, blind=False):
    return {"pawnId": pid, "gridId": grid, "roomId": room, "isHaveWeapon": weapon, "isBlind": blind}


def ref(turn, pawns, **extra):
    """A turn summary as the plugin sends it (reference_data)."""
    d = {"turn": turn, "pawns": pawns}
    d.update(extra)
    return d


# Six characters spread over the mansion: nobody shares a room (room 9, where the murders are, is empty)
APART = [pawn(i, 100 + i * 10, i) for i in range(6)]


class Match:
    """A room of people (player id -> role) taken through the countdown to the start of the match."""

    def __init__(self, roles, killer=0, target=1):
        h = M.Hub(types.SimpleNamespace(s=FakeStore()))
        self.hub = h
        self.s = {pid: session(pid) for pid in roles}
        owner = next(iter(roles))
        r = self.room = M.Room(h, "000001", self.s[owner])
        h.rooms[r.id] = r
        r.settings.update({"capacity": len(roles), "irene_count": list(roles.values()).count(I),
                           "watson_count": list(roles.values()).count(W)})
        for pid, role in roles.items():
            r.members[pid] = {"name": pid, "role": role, "match_count": 0}
            self.s[pid].room = r
            r.sessions[pid] = self.s[pid]
        r.killer, r.target = killer, target
        self.sent = []          # (command, data, who it went to: None = everyone)

        async def control(cmd, data=None):
            self.sent.append((cmd, data, None))
        r.control = control

        async def control_to(pids, cmd, data=None):
            self.sent.append((cmd, data, set(pids)))
        r.control_to = control_to
        r.bot_announce = self._quiet
        self.results = []
        real = r.conclude

        def conclude(winner, extra=None, quitter=None, draws=None):
            self.results.append((winner, quitter, set(draws or ())))
            real(winner, extra, quitter, draws)
        r.conclude = conclude
        with mock.patch.object(M, "COUNTDOWN_SECONDS", 0), \
                mock.patch.object(M.matchlog, "MatchLog", lambda *a, **k: None):
            run(r.p_StartCountDown(self.s[owner], {}))
            run(r.countdown_task)
        for pid in roles:
            run(r.p_PrepareMatchData(self.s[pid], {"additional_data": dict(STAGE)}))

    @staticmethod
    async def _quiet(delay=None):
        pass

    def last(self, cmd):
        return [d for c, d, _ in self.sent if c == cmd][-1]

    def has(self, cmd):
        return any(c == cmd for c, _, _ in self.sent)

    def command(self, summary):
        for pid, s in self.s.items():
            run(self.room.p_SetCommandPhase(s, {"reference_data": summary}))

    def act(self, orders=None):
        """Everyone sends their orders ({player: [order, ...]}); returns what the game gets for each role."""
        orders = orders or {}
        for pid, s in self.s.items():
            run(self.room.p_SetActionPhase(s, {"payload": {"list": orders.get(pid, [])}}))
        return self.last("StartActionPhase")["Data"]

    def turn_end(self, summary):
        for pid, s in self.s.items():
            run(self.room.p_SetTurnEnd(s, {"reference_data": summary}))

    def turn(self, n, end, orders=None):
        self.command(ref(n, APART))
        data = self.act(orders)
        self.turn_end(end)
        return data

    def accuse(self, accusations):
        for s in self.s.values():
            run(self.room.p_SetSelectionPhase(s, {}))
        for pid, killer in accusations.items():
            run(self.room.p_SetAnswerPhase(self.s[pid], {"killer": killer}))


class Start(unittest.TestCase):
    def test_roles_are_kept_and_the_match_starts(self):
        m = Match({"mo": S, "sh": D})
        self.assertEqual(m.room.members["mo"]["role"], S)
        self.assertEqual(m.room.members["sh"]["role"], D)
        self.assertTrue(m.has("StartMatch"))
        self.assertEqual(m.room.phase, "playing")
        self.assertIn(m.room.current_stage, M.STAGES)

    def test_one_item_per_piece_of_furniture(self):
        r = Match({"mo": S, "sh": D}).room
        self.assertEqual(sorted(r.object_items.values()), list(range(42)))
        self.assertEqual(r.food_items, set(range(17)))
        self.assertEqual(r.weapon_items, set(range(17, 32)))

    def test_what_each_role_knows(self):
        m = Match({"mo": S, "sh": D, "ir": I, "wa": W})
        got = {next(iter(to)): d for c, d, to in m.sent if c == "RoleData"}
        self.assertEqual(len(got["mo"]["weaponList"]), 15)        # Moriarty: every weapon and all the food
        self.assertEqual(len(got["mo"]["foodList"]), 17)
        for pid in ("sh", "ir", "wa"):                              # the rest: 2 food spots and no weapons
            self.assertEqual(got[pid]["weaponList"], [])
            self.assertEqual(len(got[pid]["foodList"]), M.FOOD_OPEN_COUNT)

    def test_every_role_picked_is_kept(self):
        m = Match({"mo": S, "sh": D, "ir": I, "wa": W})
        self.assertEqual({p: mb["role"] for p, mb in m.room.members.items()}, {"mo": S, "sh": D, "ir": I, "wa": W})

    def test_two_players_asking_for_moriarty(self):
        m = Match({"a": S, "b": S, "c": D})
        roles = sorted(mb["role"] for mb in m.room.members.values())
        self.assertEqual(roles.count(S), 1)


class Turns(unittest.TestCase):
    def test_a_turn_goes_through_every_phase(self):
        m = Match({"mo": S, "sh": D})
        m.command(ref(1, APART))
        self.assertEqual(m.last("StartCommandPhase")["Turn"], 1)
        data = m.act({"sh": [{"pawnId": 2, "type": 1, "grid": 150, "targetId": -1}]})
        self.assertEqual(set(data), {"detective", "criminal", "irene", "watson"})
        moved = [c for c in data["detective"]["commandList"] if c["pawnId"] == 2]
        self.assertEqual(moved[0]["grid"], 150)
        m.turn_end(ref(1, APART))
        self.assertEqual(m.last("StartTransitionPhase")["Turn"], 1)
        self.assertEqual(m.results, [])

    def test_everyone_is_waited_for(self):
        m = Match({"mo": S, "sh": D})
        run(m.room.p_SetCommandPhase(m.s["mo"], {"reference_data": ref(1, APART)}))
        self.assertFalse(m.has("StartCommandPhase"))
        run(m.room.p_SetCommandPhase(m.s["sh"], {"reference_data": ref(1, APART)}))
        self.assertTrue(m.has("StartCommandPhase"))

    def test_furniture_searched_twice_in_one_turn_gives_the_same_item(self):
        m = Match({"mo": S, "sh": D})
        search = {"type": M.INSTRUCT_SEARCH, "grid": 100, "targetId": 7}
        data = m.turn(1, ref(1, APART), {"mo": [dict(search, pawnId=0)], "sh": [dict(search, pawnId=2)]})
        items = {c["pawnId"]: c["itemId"] for c in data["detective"]["commandList"] if c["pawnId"] in (0, 2)}
        self.assertEqual(items[0], m.room.object_items[7])
        self.assertEqual(items[2], items[0])
        data = m.turn(2, ref(2, APART), {"sh": [dict(search, pawnId=3)]})
        later = [c for c in data["detective"]["commandList"] if c["pawnId"] == 3][0]
        self.assertEqual(later["itemId"], -1)                       # searched before: nothing left


class Endings(unittest.TestCase):
    def test_murder(self):
        m = Match({"mo": S, "sh": D})
        alone = [pawn(0, 200, 9, weapon=True), pawn(1, 200, 9)] + APART[2:]
        m.turn(1, ref(1, alone))
        self.assertTrue(m.last("StartResultPhase")["Data"]["isKill"])
        self.assertEqual(m.results[0][0], "moriarty")
        self.assertEqual(m.room.phase, "ended")

    def test_no_murder_without_a_weapon(self):
        m = Match({"mo": S, "sh": D})
        m.turn(1, ref(1, [pawn(0, 200, 9), pawn(1, 200, 9)] + APART[2:]))
        self.assertFalse(m.has("StartResultPhase"))

    def test_a_witness_stops_the_murder(self):
        m = Match({"mo": S, "sh": D})
        seen = [pawn(0, 200, 9, weapon=True), pawn(1, 200, 9), pawn(2, 210, 9)] + APART[3:]
        m.turn(1, ref(1, seen))
        self.assertFalse(m.has("StartResultPhase"))

    def test_an_unconscious_witness_does_not_count(self):
        m = Match({"mo": S, "sh": D})
        seen = [pawn(0, 200, 9, weapon=True), pawn(1, 200, 9), pawn(2, 210, 9, blind=True)] + APART[3:]
        m.turn(1, ref(1, seen))
        self.assertTrue(m.last("StartResultPhase")["Data"]["isKill"])

    def test_in_a_blackout_only_the_same_square_sees(self):
        m = Match({"mo": S, "sh": D})
        dark = [pawn(0, 200, 9, weapon=True), pawn(1, 200, 9), pawn(2, 210, 9)] + APART[3:]
        m.turn(1, ref(1, dark, isBlack=1))
        self.assertTrue(m.last("StartResultPhase")["Data"]["isKill"])

    def test_last_turn_without_a_murder_is_an_arrest(self):
        m = Match({"mo": S, "sh": D})
        m.turn(1, ref(1, APART, isLastTurn=1))
        self.assertFalse(m.last("StartResultPhase")["Data"]["isKill"])
        self.assertEqual(m.results[0][0], "sherlock")

    def test_right_accusation_wins(self):
        m = Match({"mo": S, "sh": D})
        m.accuse({"sh": 0})
        self.assertEqual(m.results[0][0], "sherlock")
        self.assertEqual(m.last("StartAnswerPhase")["Data"]["selections"], [{"player_id": "sh", "killer": 0}])

    def test_wrong_accusation_is_a_draw(self):
        m = Match({"mo": S, "sh": D})
        m.accuse({"sh": 3})
        self.assertEqual(m.results[0][0], "draw")

    def test_a_teammate_who_accused_wrong_only_draws(self):
        m = Match({"mo": S, "sh": D, "wa": W})
        m.accuse({"sh": 0, "wa": 4})
        winner, _, draws = m.results[0]
        self.assertEqual(winner, "sherlock")
        self.assertEqual(draws, {"wa"})

    def test_only_one_answer_per_player(self):
        m = Match({"mo": S, "sh": D, "wa": W})
        for s in m.s.values():
            run(m.room.p_SetSelectionPhase(s, {}))
        run(m.room.p_SetAnswerPhase(m.s["sh"], {"killer": 3}))
        run(m.room.p_SetAnswerPhase(m.s["sh"], {"killer": 0}))      # a second answer is ignored
        run(m.room.p_SetAnswerPhase(m.s["wa"], {"killer": 4}))
        self.assertEqual(m.results[0][0], "draw")

    def test_surrender_alone_loses(self):
        m = Match({"mo": S, "sh": D})
        run(m.room.p_Abandon(m.s["mo"], {"message": "{}"}))
        self.assertEqual(m.results[0][:2], ("sherlock", "mo"))
        self.assertEqual(m.last("Abandon")["Data"]["csr_winner"], "sherlock")

    def test_surrender_with_a_teammate_asks_them_first(self):
        m = Match({"mo": S, "ir": I, "sh": D})
        run(m.room.p_Abandon(m.s["mo"], {"message": "{}"}))
        self.assertEqual(m.results, [])
        self.assertTrue(m.has("CsrSurrenderVote"))
        run(m.room.p_Abandon(m.s["ir"], {"message": '{"csr_vote": "yes"}'}))
        self.assertEqual(m.results[0][0], "sherlock")
        self.assertEqual(m.results[0][1], {"mo", "ir"})

    def test_the_result_goes_on_each_profile(self):
        m = Match({"mo": S, "sh": D})
        m.accuse({"sh": 0})
        users = m.hub.api.s.users
        self.assertEqual(set(users), {"mo", "sh"})
        self.assertNotEqual(users["mo"], {"name": "mo", "match_count": 0})


class Settings(unittest.TestCase):
    def room(self, **settings):
        r = M.Room(M.Hub(types.SimpleNamespace(s=FakeStore())), "000001", session("a"))
        r.settings.update(settings)
        r.clamp_turns()
        return r.settings

    def test_turn_time_10_to_999(self):
        self.assertEqual(self.room(time_limit=5)["time_limit"], 10)
        self.assertEqual(self.room(time_limit=10)["time_limit"], 10)
        self.assertEqual(self.room(time_limit=5000)["time_limit"], 999)
        self.assertEqual(self.room(time_limit="x")["time_limit"], 90)

    def test_turns_1_to_99(self):
        self.assertEqual(self.room(max_turn=0)["max_turn"], 1)
        self.assertEqual(self.room(max_turn=150)["max_turn"], 99)


class LeaveMessage(unittest.TestCase):
    """The game reads the owner in a "Leave" message as "the host left" (its Host Changed notice): it only goes when
    the room has a new owner. Sent every time, freeing an AI's seat told the host "AI_1 has left. You are now the host"."""

    def lobby(self):
        r = M.Room(M.Hub(types.SimpleNamespace(s=FakeStore())), "000001", session("a"))
        r.owner, r.phase = "a", "lobby"
        r.members = {"a": {"name": "a", "role": 0}, "b": {"name": "b", "role": 0},
                     "bot0001": {"name": "AI_1 (Normal)", "role": 0, "bot": True, "slot": 1, "difficulty": "normal"}}
        r.sessions = {pid: session(pid) for pid in ("a", "b")}
        sent = []

        async def control(cmd, data=None):
            sent.append((cmd, data))
        r.control = control
        return r, sent

    def test_freeing_an_ai_seat_keeps_the_host(self):
        r, sent = self.lobby()
        run(r.set_bot_difficulty(session("a"), "bot0001", "free"))
        self.assertEqual(sent, [("Leave", {"PlayerId": "bot0001", "PlayerName": "AI_1 (Normal)"})])

    def test_a_guest_leaving_keeps_the_host(self):
        r, sent = self.lobby()
        run(r.leave(r.sessions["b"]))
        self.assertEqual(sent[-1], ("Leave", {"PlayerId": "b", "PlayerName": "b"}))
        self.assertEqual(r.owner, "a")

    def test_the_host_leaving_names_the_new_one(self):
        r, sent = self.lobby()
        run(r.leave(r.sessions["a"]))
        self.assertEqual(sent[-1], ("Leave", {"PlayerId": "a", "PlayerName": "a", "OwnerId": "b", "OwnerName": "b"}))

    def test_a_host_who_quit_mid_match_is_handed_over_at_the_rematch(self):
        r, _ = self.lobby()
        r.owner = "b"                                   # replace_with_ai moved the room on quietly
        self.assertEqual(r.leave_info("bot0001", "AI_1 (Normal)"), {"PlayerId": "bot0001", "PlayerName": "AI_1 (Normal)"})
        self.assertEqual(r.leave_info("a", "a"), {"PlayerId": "a", "PlayerName": "a", "OwnerId": "b", "OwnerName": "b"})
        self.assertEqual(r.leave_info("c", "c"), {"PlayerId": "c", "PlayerName": "c"})      # told once


class AiTakesOver(unittest.TestCase):
    """Someone leaves mid-match while others play (replace_with_ai) or drops out (cover_with_ai): an AI plays their role
    with their name tagged, and the others' games are told."""

    def match(self):
        m = Match({"mo": S, "sh": D, "wa": W})
        m.sent.clear()
        self.addCleanup(self.stop_bots, m.room)
        return m

    @staticmethod
    def stop_bots(room):
        if room.bot_task:
            room.bot_task.cancel()
            run(asyncio.sleep(0))           # lets it finish cancelling

    def test_leaving_for_good(self):
        m = self.match()
        run(m.room.replace_with_ai(m.s["wa"]))
        w = m.room.members["wa"]
        self.assertTrue(w["bot"] and w["replaced"])
        self.assertNotIn("covering", w)
        self.assertEqual(w["human_name"], "wa")
        self.assertTrue(w["name"].startswith("wa (") and w["name"] != "wa")
        self.assertNotIn("wa", m.room.sessions)
        self.assertEqual([(c, d["PlayerId"], to) for c, d, to in m.sent if c == "CsrReplaced"], [("CsrReplaced", "wa", None)])

    def test_dropping_out_while_it_loads(self):
        m = self.match()
        r = m.room
        r.phase = "starting"
        run(r.leave(m.s["wa"], disconnected=True))
        for pid in ("mo", "sh"):
            run(r.p_PrepareMatchData(m.s[pid], {"additional_data": dict(STAGE)}))
        told = [to for c, _, to in m.sent if c == "RoleData"]
        self.assertIn({"wa"}, told)         # recorded for when they come back: without it their game waits for ever

    def test_coming_back_while_it_loads(self):
        m = self.match()
        r, wa = m.room, m.s["wa"]
        r.phase, r.replay_log = "starting", {pid: [] for pid in m.s}
        run(r.leave(wa, disconnected=True))
        r.members["wa"].pop("suspended")
        wa.replay = {"i": 0, "wait": None, "early": []}
        r.join(wa)
        run(r.replay_run(wa))
        for pid in ("mo", "sh"):
            run(r.p_PrepareMatchData(m.s[pid], {"additional_data": dict(STAGE)}))
        self.assertFalse(m.has("RoleData"))                 # it waits for theirs
        run(r.p_PrepareMatchData(wa, {"additional_data": dict(STAGE)}))
        self.assertEqual(r.phase, "playing")
        m.command(ref(1, APART))
        m.sent.clear()
        run(r.p_PrepareMatchData(wa, {"additional_data": dict(STAGE)}))
        run(r.leave(m.s["mo"], disconnected=True))
        self.assertFalse(m.has("RoleData"))                 # the match doesn't start over

    def test_leaving_while_catching_up(self):
        m = self.match()
        m.s["wa"].replay = {"i": 0, "wait": "SetCommandPhase", "early": []}
        run(m.room.leave(m.s["wa"]))
        self.assertIsNone(m.s["wa"].replay)                 # or their next room would send them nothing

    def test_dropping_out_with_a_surrender_to_answer(self):
        for phase in ("starting", "command"):
            with self.subTest(phase):
                m = Match({"mo": S, "sh": D, "wa": W})
                r = m.room
                self.addCleanup(self.stop_bots, r)
                if phase == "starting":
                    r.phase = phase
                    for pid in ("mo", "sh"):
                        run(r.p_PrepareMatchData(m.s[pid], {"additional_data": dict(STAGE)}))
                else:
                    m.command(ref(1, APART))
                    for pid in ("mo", "sh"):
                        run(r.p_SetActionPhase(m.s[pid], {"payload": {"list": []}}))
                run(r.p_Abandon(m.s["sh"], {"message": "sh"}))
                m.sent.clear()
                run(r.leave(m.s["wa"], disconnected=True))       # nobody left to say no: the team surrenders
                self.assertEqual(r.phase, "ended")
                self.assertFalse(m.has("RoleData") or m.has("StartActionPhase"))

    def test_everyone_drops_out_and_one_comes_back(self):
        m = self.match()
        r = m.room
        r.replay_log = {pid: [] for pid in m.s}
        m.command(ref(1, APART))
        for pid in ("wa", "sh", "mo"):
            run(r.leave(m.s[pid], disconnected=True))
        self.assertNotIn("covering", r.members["mo"])       # the last one: the match waits
        self.assertEqual(r.reference, {})                   # nobody's old turn data is used from now on
        sh = m.s["sh"]
        r.members["sh"].pop("suspended")
        sh.replay = {"i": 0, "wait": None, "early": [], "last": "StartCommandPhase"}
        r.join(sh)
        run(r.replay_run(sh))
        self.assertFalse(r.members["sh"].get("bot"))
        self.assertTrue(r.members["mo"]["covering"])

    def test_the_owner_leaving_hands_the_room_on(self):
        m = self.match()
        run(m.room.replace_with_ai(m.s["mo"]))
        self.assertIn(m.room.owner, ("sh", "wa"))

    def test_dropping_out_keeps_the_seat(self):
        m = self.match()
        run(m.room.cover_with_ai("wa"))
        w = m.room.members["wa"]
        self.assertTrue(w["bot"] and w["covering"])
        self.assertNotIn("replaced", w)
        self.assertEqual([(c, to) for c, _, to in m.sent if c == "CsrReplaced"], [("CsrReplaced", {"mo", "sh"})])


class Rematch(unittest.TestCase):
    """Each player's game asks for the rematch. Only the first one sets the room up again: a late one (a player still on
    the Results screen when the host started) once reset the match that was starting, which ran with no killer and no
    target (black screen for everyone)."""

    def ended(self):
        m = Match({"mo": S, "sh": D})
        m.room.phase = "ended"
        m.sent.clear()
        return m

    def test_first_one_sets_the_room_up_again(self):
        m = self.ended()
        run(m.room.p_Rematch(m.s["mo"], {}))
        self.assertEqual(m.room.phase, "lobby")
        self.assertEqual([(c, to) for c, _, to in m.sent], [("Rematch", None)])

    def test_late_one_in_the_room_only_takes_that_player_back(self):
        m = self.ended()
        run(m.room.p_Rematch(m.s["mo"], {}))
        seed = m.room.vars["random_seed"]
        m.sent.clear()
        run(m.room.p_Rematch(m.s["sh"], {}))
        self.assertEqual(m.room.vars["random_seed"], seed)
        self.assertEqual([(c, to) for c, _, to in m.sent], [("Rematch", {"sh"})])

    def test_late_one_during_the_countdown_changes_nothing(self):
        m = self.ended()
        r = m.room
        run(r.p_Rematch(m.s["mo"], {}))
        with mock.patch.object(M, "COUNTDOWN_SECONDS", 0.05), \
                mock.patch.object(M.matchlog, "MatchLog", lambda *a, **k: None):
            run(r.p_StartCountDown(m.s["mo"], {}))
            killer, target, seed = r.killer, r.target, r.vars["random_seed"]
            m.sent.clear()
            run(r.p_Rematch(m.s["sh"], {}))
            self.assertEqual(m.sent, [])
            run(r.countdown_task)
        self.assertNotEqual(killer, -1)
        self.assertEqual((r.killer, r.target, r.vars["random_seed"]), (killer, target, seed))
        self.assertTrue(m.has("StartMatch"))

    def test_late_one_during_the_match_changes_nothing(self):
        m = Match({"mo": S, "sh": D})
        m.sent.clear()
        run(m.room.p_Rematch(m.s["sh"], {}))
        self.assertEqual(m.room.phase, "playing")
        self.assertEqual(m.sent, [])

    def test_the_last_match_does_not_count_in_the_next(self):
        m = self.ended()
        m.room.reference = {"sh": ref(7, APART)}
        run(m.room.leave(m.s["sh"]))
        run(m.room.p_Rematch(m.s["mo"], {}))
        self.assertEqual(m.room.reference, {})

    def test_a_dropped_player_is_out_of_the_room(self):
        m = Match({"mo": S, "sh": D, "wa": W})
        m.command(ref(1, APART))
        wa = m.s.pop("wa")
        wa.ws.closed = True
        run(m.room.leave(wa, disconnected=True))
        self.assertTrue(m.room.members["wa"]["covering"])
        m.room.phase = "ended"
        run(m.room.p_Rematch(m.s["mo"], {}))
        self.assertNotIn("wa", m.room.members)
        self.assertEqual(len(m.room.members), 3)            # a normal AI in their seat
        self.assertTrue(m.has("Leave"))

    def test_a_seat_left_on_the_results_screen_is_filled(self):
        m = Match({"mo": S, "sh": D, "wa": W})
        m.room.phase, m.room.recorded = "ended", True
        run(m.room.leave(m.s["wa"]))
        run(m.room.p_Rematch(m.s["mo"], {}))
        self.assertEqual((len(m.room.members), m.room.vars["attendance"]), (3, 3))      # else the host can't start

    def test_a_player_back_in_time_gets_their_seat_back(self):
        m = Match({"mo": S, "sh": D, "wa": W})
        m.command(ref(1, APART))
        run(m.room.leave(m.s["wa"], disconnected=True))
        m.room.members["wa"].pop("suspended")               # back, still catching up when the match ends
        m.room.phase = "ended"
        run(m.room.p_Rematch(m.s["mo"], {}))
        self.assertEqual((m.room.members["wa"]["name"], m.room.members["wa"].get("bot")), ("wa", None))


class TheMatchIsOver(unittest.TestCase):
    """Nothing late brings an ended match back."""

    def test_calls_sent_as_it_ended(self):
        for call in sorted(M.REPLAY_CALLS):
            with self.subTest(call):
                m = Match({"mo": S, "sh": D})
                m.command(ref(1, APART))
                m.act()
                run(m.room.forfeit("mo", message="x"))
                m.sent.clear()
                late = {"reference_data": ref(2, APART), "payload": {"list": []}, "additional_data": dict(STAGE)}
                run(m.hub.call(m.s["sh"], "match." + call, late))
                self.assertEqual((m.room.phase, m.sent), ("ended", []))

    def test_a_game_that_loads_after_it_ended(self):
        m = Match({"mo": S, "sh": D})
        m.room.phase = "starting"
        run(m.room.p_PrepareMatchData(m.s["mo"], {"additional_data": dict(STAGE)}))
        run(m.room.forfeit("mo", message="x"))
        run(m.hub.call(m.s["sh"], "match.PrepareMatchData", {"additional_data": dict(STAGE)}))
        self.assertEqual(m.room.phase, "ended")

    def back(self):
        """wa dropped out and came back in the middle of a turn's actions; what their game is told goes to "told"."""
        m = Match({"mo": S, "sh": D, "wa": W})
        r, wa, told = m.room, m.s["wa"], []
        self.addCleanup(AiTakesOver.stop_bots, r)
        r.replay_log = {pid: [] for pid in m.s}
        m.command(ref(1, APART))
        run(r.leave(wa, disconnected=True))

        async def signal(sess, on):
            told.append(on)
        r.catch_up_signal = signal
        r.taking_orders = False
        r.members["wa"].pop("suspended")
        wa.replay = {"i": 0, "wait": None, "early": []}
        r.join(wa)
        return m, wa, told

    def test_a_player_waiting_for_their_role_is_let_go(self):
        m, wa, told = self.back()
        run(m.room.replay_run(wa))
        self.assertEqual(told, [True])                  # still fast-forwarding
        run(m.room.forfeit("mo", message="x"))
        self.assertEqual(told, [True, False])

    def test_a_player_who_catches_up_afterwards_is_let_go(self):
        m, wa, told = self.back()
        run(m.room.forfeit("mo", message="x"))
        run(m.room.replay_run(wa))
        self.assertEqual(told, [True, False])

    def catching_up(self, *what):
        """wa comes back once these were sent; "told" gets the order of what their game is sent and the waits."""
        m, wa, _ = self.back()
        m.room.replay_log["wa"] = [("ev", m.room.topic, {"Control": {c: {}}}, None) for c in what]
        told = []
        wa.sub_for = lambda topic: 1

        async def send(msg):
            told.append(next(iter(msg[5]["Control"])))
        wa.send = send

        async def sleep(seconds):
            told.append(seconds)
        return m, wa, told, mock.patch.object(match.asyncio, "sleep", sleep)

    def test_catching_up_plays_the_last_actions_before_the_results(self):
        m, wa, told, no_sleep = self.catching_up("StartActionPhase", "StartResultPhase")
        with no_sleep:
            run(m.room.replay_run(wa))
            self.assertIn("StartActionPhase", told)
            self.assertNotIn("StartResultPhase", told)      # sent now, their game would miss it and wait for ever
            wa.replay["run"] = lambda sess: asyncio.sleep(0)
            run(m.room.replay_call(wa, "SetTurnEnd"))
            run(m.room.replay_run(wa))
        self.assertIn("StartResultPhase", told)

    def test_catching_up_lets_the_accusation_open_before_the_choice(self):
        m, wa, told, no_sleep = self.catching_up("StartSelectionPhase", "SelectionData")
        wa.replay["early"].append("SetSelectionPhase")
        with no_sleep:
            run(m.room.replay_run(wa))
        i = told.index("StartSelectionPhase")
        self.assertEqual(told[i:i + 3], ["StartSelectionPhase", match.SELECTION_OPENS, "SelectionData"])

    def test_a_rematch_waits_for_who_is_still_catching_up(self):
        m, wa, told = self.back()
        run(m.room.forfeit("mo", message="x"))
        run(m.room.p_Rematch(m.s["mo"], {}))
        self.assertEqual(m.room.vars["attendance"], 2)          # of 3: the host can't start yet
        m.sent.clear()
        run(m.room.replay_run(wa))
        self.assertEqual((m.room.vars["attendance"], told[-1]), (3, False))
        self.assertTrue(m.has("ChangeSettings"))

    def test_the_host_leaves_while_someone_catches_up(self):
        m, wa, _ = self.back()
        run(m.room.forfeit("mo", message="x"))
        for pid in ("mo", "sh"):
            run(m.room.leave(m.s[pid]))
        self.assertIn(m.room.id, m.hub.rooms)               # not closed: wa is in it
        self.assertEqual(m.room.owner, "wa")

    def test_the_result_is_saved_before_it_is_sent(self):
        m = Match({"mo": S, "sh": D})
        saved = []

        async def control(cmd, data=None):
            if cmd in ("StartResultPhase", "StartAnswerPhase", "Abandon"):
                saved.append(m.room.recorded)
        m.room.control = control
        run(m.room.finish_answers())
        m.room.phase, m.room.recorded = "command", False
        run(m.room.end_by_kill())
        m.room.phase, m.room.recorded = "command", False
        run(m.room.forfeit("mo"))
        self.assertEqual(saved, [True] * 3)

    def test_the_wait_for_a_returning_player_ends_with_it(self):
        m, wa, _ = self.back()
        run(m.room.replay_run(wa))
        m.room.pending.clear()
        m.sent.clear()

        async def go():
            for pid in ("mo", "sh"):
                await m.room.p_SetCommandPhase(m.s[pid], {"reference_data": ref(2, APART)})
            self.assertTrue(m.room.grace)
            await m.room.forfeit("mo", message="x")
            await asyncio.sleep(0.05)
        with mock.patch.object(M, "HANDOVER_GRACE", 0.01):
            run(go())
        self.assertFalse(m.has("StartCommandPhase"))


class DuringTheCountdown(unittest.TestCase):
    """The match starts with every role, whoever comes or goes during the countdown."""

    def start(self, change):
        m = Match({"ho": D, "mo": S, "sh": W})
        r = m.room
        r.phase = "ended"
        run(r.p_Rematch(m.s["ho"], {}))

        async def go():
            await r.p_StartCountDown(m.s["ho"], {})
            await change(m)
            await r.countdown_task
        with mock.patch.object(M, "COUNTDOWN_SECONDS", 0.05), \
                mock.patch.object(M.matchlog, "MatchLog", lambda *a, **k: None):
            run(go())
        if r.bot_task:
            r.bot_task.cancel()
        self.assertEqual(sorted(x["role"] for x in r.members.values()), sorted([D, S, W]))
        self.assertEqual(r.members["ho"]["role"], D)
        return r

    def test_someone_leaves(self):
        for who in ("mo", "sh"):
            with self.subTest(who):
                r = self.start(lambda m: m.room.leave(m.s.pop(who)))
                self.assertEqual(len(r.bots()), 1)

    def test_everyone_leaves_but_a_spectator(self):
        m = Match({"mo": S})
        r = m.room
        r.phase = "ended"
        run(r.p_Rematch(m.s["mo"], {}))
        r.watchers["x"] = types.SimpleNamespace(replay={})      # still watching the last match: the room stays open

        async def go():
            await r.p_StartCountDown(m.s["mo"], {})
            await r.leave(m.s["mo"])
            await asyncio.sleep(0.05)
        with mock.patch.object(M, "COUNTDOWN_SECONDS", 0.01):
            run(go())
        self.assertEqual(r.phase, "lobby")
        self.assertFalse(r.has_space())             # nobody can get into a room with no host

    def test_nothing_in_the_room_changes(self):
        """An AI's seat freed, or other numbers of players: the match would start without one of the roles."""
        async def change(m):
            r = m.room
            for pid in r.bots():
                await r.p_Kick(m.s["ho"], {"player_id": pid + "#free"})
                await r.p_Kick(m.s["ho"], {"player_id": pid})
            await r.p_ChangeCapacity(m.s["ho"], {"capacity": 4})
            await r.p_ChangeSettings(m.s["ho"], {"watson_count": 0, "irene_count": 1})
            self.assertEqual((r.settings["capacity"], r.settings["watson_count"], r.settings["irene_count"]), (3, 1, 0))

        async def alone(m):
            await m.room.leave(m.s.pop("mo"))
            await m.room.leave(m.s.pop("sh"))
            await change(m)
        for name, what in (("people", change), ("AIs", alone)):
            with self.subTest(name):
                self.start(what)

    def test_starting_twice(self):
        def again(m):
            dealt = m.room.killer, m.room.target, m.room.countdown_task
            m.sent.clear()

            async def go():
                await m.room.p_StartCountDown(m.s["ho"], {})
                self.assertEqual((m.room.killer, m.room.target, m.room.countdown_task), dealt)
                self.assertEqual(m.sent, [])
            return go()
        self.start(again)

    def test_starting_during_the_match(self):
        m = Match({"mo": S, "sh": D})
        m.sent.clear()
        run(m.room.p_StartCountDown(m.s["mo"], {}))
        self.assertEqual((m.room.phase, m.room.counting_down(), m.sent), ("playing", False, []))

    def test_cancelling_too_late(self):
        m = Match({"mo": S, "sh": D})               # the countdown has just ended
        stage = m.room.current_stage
        m.sent.clear()
        run(m.room.p_CancelCountDown(m.s["mo"], {}))
        self.assertEqual((m.room.current_stage, m.sent), (stage, []))

    def test_not_getting_in_keeps_the_seat_in_another_match(self):
        m = Match({"mo": S, "sh": D, "wa": W})
        self.addCleanup(AiTakesOver.stop_bots, m.room)
        run(m.room.leave(m.s["wa"], disconnected=True))
        full = M.Room(m.hub, "000002", session("other"))
        full.join(session("other"))
        m.hub.rooms[full.id] = full
        self.assertIn("full", str(run(m.hub.p_EnterRoom(session("wa"), {"id": full.id}))))
        self.assertTrue(m.room.members["wa"].get("suspended"))

    def test_someone_joins(self):
        async def enter(m):
            await m.room.leave(m.s.pop("mo"))
            m.answer = await m.hub.p_EnterRoom(session("new"), {"id": m.room.id})
            self.assertIn("full", str(m.answer))
        self.assertNotIn("new", self.start(enter).members)      # full until the match starts


if __name__ == "__main__":
    unittest.main()
