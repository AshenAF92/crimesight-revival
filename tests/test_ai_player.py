"""The outside AI player (server/aiplayer.py): taking an AI seat, what its board tells, which orders it can give, and
the match waiting for it until the time runs out."""
import asyncio
import json
import os
import shutil
import tempfile
import types
import unittest
from unittest import mock

import _paths  # noqa: F401
import aiplayer
import match as M
from test_match_flow import D, I, S, STAGE, W, FakeStore, ref, run, session


def grid(gid, room, dist, objects=()):
    return {"gridId": gid, "roomId": room, "pawnDistance": dist, "searchObjects": [{"id": o} for o in objects]}


def pawns(**changes):
    """Six characters in a row, each in its own room: they can stay (and search) or step to the next one's square.
    changes: p2={...} for character 2."""
    out = []
    for i in range(6):
        p = {"pawnId": i, "gridId": 11 + i, "roomId": i, "uniqId": 50 + i, "isKillerCandidate": 1, "isTargetCandidate": 1,
             "gridList": [grid(11 + i, i, [abs(i - q) for q in range(6)], [i]),
                          grid(12 + i, i + 1, [abs(i + 1 - q) for q in range(6)])],
             "pawnList": [{"pawnId": q, "distance": abs(i - q)} for q in range(6) if q != i]}
        p.update(changes.get(f"p{i}", {}))
        out.append(p)
    return out


class Outside(unittest.TestCase):
    """A match with one person ("me") and an outside AI in the AI seat. Villain 0, target 1."""

    def begin(self, mine, its, seconds=90):
        self.dir = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.dir, True)
        self.size = 0
        hub = M.Hub(types.SimpleNamespace(s=FakeStore()))
        self.me = session("me")
        r = self.room = M.Room(hub, "000001", self.me)
        hub.rooms[r.id] = r
        r.settings.update({"capacity": 2, "time_limit": seconds, "irene_count": int(I in (mine, its)),
                           "watson_count": int(W in (mine, its))})
        r.members["me"] = {"name": "me", "role": mine, "match_count": 0}
        self.me.room, r.sessions["me"] = r, self.me
        r.fill_bots()
        self.bot = r.bots()[0]
        r.members[self.bot]["role"] = its
        self.sent, self.announced, self.looks = [], [], []

        async def control(cmd, data=None):
            self.sent.append((cmd, data))

        async def control_to(pids, cmd, data=None):
            if cmd == "CsrAiLook":
                self.looks.append((list(pids), data))

        async def quiet(*a, **k):
            pass

        async def announce(delay=None):
            if delay == 0:
                self.announced.append(r.bot_orders.get(self.bot))
        r.control, r.control_to, r.bot_announce, r._bot_heartbeat = control, control_to, announce, quiet
        self.ap = hub.ai_player = aiplayer.AiPlayer(hub, self.dir, "Claude")
        self.addCleanup(run, asyncio.sleep(0))
        self.addCleanup(self.ap.stop)
        self.lobby = self.board()
        self.say({"room": r.id})
        self.assertIn(("CsrAiJoined", {"PlayerName": "Claude"}), self.sent)
        r.killer, r.target = 0, 1
        with mock.patch.object(M, "COUNTDOWN_SECONDS", 0), \
                mock.patch.object(M.matchlog, "MatchLog", lambda *a, **k: None):
            run(r.p_StartCountDown(self.me, {}))
            run(r.countdown_task)
        run(r.p_PrepareMatchData(self.me, {"additional_data": dict(STAGE)}))
        self.assertEqual(r.members[self.bot]["role"], its)

    def say(self, msg):
        self.size += 1                                  # another size each time: read again even within the same tick
        with open(self.ap.path(aiplayer.ORDERS), "w", encoding="utf-8") as f:
            f.write((msg if isinstance(msg, str) else json.dumps(msg)) + " " * (self.size * 200))
        return self.board()

    def board(self):
        run(self.ap.step())
        with open(self.ap.path(aiplayer.BOARD), encoding="utf-8") as f:
            return json.load(f)

    def turn(self, n=1, ps=None, **extra):
        run(self.room.p_SetCommandPhase(self.me, {"reference_data": ref(n, ps or pawns(), **extra)}))
        return self.board()

    def mine(self, orders=()):
        run(self.room.p_SetActionPhase(self.me, {"payload": {"list": list(orders)}}))

    def played(self):
        """The turn's orders as the games got them, or None while they wait."""
        got = [d for c, d in self.sent if c == "StartActionPhase"]
        return {c["pawnId"]: c for c in got[-1]["Data"]["detective"]["commandList"]} if got else None

    def refused(self, msg, why):
        b = self.say(msg)
        self.assertFalse(b["reply"]["ok"], b["reply"])
        self.assertIn(why, b["reply"]["message"])


class Seat(Outside):
    def test_it_picks_a_room_and_shows_its_name(self):
        self.begin(D, S)
        self.assertEqual([r["room"] for r in self.lobby["rooms"]], ["000001"])
        self.assertEqual(self.room.members[self.bot]["name"], "Claude (AI)")

    def test_it_sees_a_rematch_and_people_leaving(self):
        self.begin(D, S)
        r, bob = self.room, session("bob")
        r.members["bob"], r.sessions["bob"] = {"name": "Bob", "role": D, "match_count": 0}, bob
        self.assertEqual(self.board()["people"], ["me", "Bob"])
        r.members.pop("bob")
        self.assertEqual(self.board()["people"], ["me"])
        self.turn()
        r.phase = "ended"
        self.assertEqual(self.board()["phase"], "ended")
        run(r.p_Rematch(self.me, {}))
        self.assertEqual(self.board()["phase"], "waiting for the match")
        r.members.pop("me")
        r.close()
        self.assertEqual(self.board()["phase"], "no room")

    def test_people_only_take_its_seat_if_there_is_no_other_ai(self):
        self.begin(D, S)
        r = self.room
        r.settings["capacity"] = 4
        r.fill_bots()
        self.assertNotEqual(r.spare_bot(), self.bot)
        r.settings["capacity"] = 2
        r.fill_bots()
        self.assertEqual(r.bots(), [self.bot])
        r.members.pop(self.bot)
        self.assertEqual(self.board()["phase"], "no room")

    def test_nothing_without_developer_mode(self):
        r = M.Room(M.Hub(types.SimpleNamespace(s=FakeStore())), "000002", session("x"))
        self.assertIsNone(r.outside_ai())

    def test_old_files_are_not_played(self):
        self.begin(D, S)
        self.ap.stop()
        self.assertEqual(os.listdir(os.path.join(self.dir, aiplayer.FOLDER)), [])

    def test_a_file_being_read_only_delays_it(self):
        self.begin(D, S)
        real, busy = {n: getattr(os, n) for n in ("remove", "replace")}, []

        def once(name):
            def call(*a):
                if name not in busy:
                    busy.append(name)
                    raise PermissionError(13, "being read")
                return real[name](*a)
            return call
        with mock.patch("os.replace", once("replace")), mock.patch("os.remove", once("remove")):
            self.turn()
            run(self.ap.turn_off())
        self.assertEqual(sorted(busy), ["remove", "replace"])
        self.assertEqual(os.listdir(os.path.join(self.dir, aiplayer.FOLDER)), [])


class Look(Outside):
    """Its own look for the role it plays."""

    def test_everyone_gets_the_look_of_its_role(self):
        for mine, theirs, key in ((D, S, "moriarty"), (S, D, "sherlock")):
            self.begin(mine, theirs)
            self.assertEqual({p for ps, _ in self.looks for p in ps} - {self.bot}, {"me"})
            self.assertEqual([d for _, d in self.looks], [{"Role": key}])

    def test_only_sherlock_and_moriarty_have_one(self):
        self.begin(S, I)
        self.assertEqual(self.looks, [])

    def test_a_shared_role_keeps_the_games_look(self):
        self.begin(S, D)
        r = self.room
        r.members["other"] = {"name": "other", "role": D}
        self.looks.clear()
        run(r.send_ai_look(["me", "other"]))
        self.assertEqual(self.looks, [])


class Knows(Outside):
    def test_sherlocks_side_gets_no_secrets(self):
        for role in (D, W):
            self.begin(S, role)
            b = self.turn()
            self.assertNotIn("villain", b)
            self.assertNotIn("target", b)
            self.assertEqual(b["secret_passages"], [])      # only the ones someone found
            self.assertEqual(b["known_weapon_furniture"], [])
            self.assertLessEqual(len(b["known_food_furniture"]), M.FOOD_OPEN_COUNT + 1)

    def test_moriarty_knows_and_irene_has_no_weapons(self):
        self.begin(D, S)
        b = self.turn()
        self.assertEqual((b["villain"], b["target"], b["orders_allowed"]), (0, 1, 2))
        self.assertEqual(len(b["known_weapon_furniture"]), 15)

    def test_history_does_not_say_who_ordered(self):
        self.begin(S, D)
        self.turn()
        self.say({"turn": 1, "orders": [{"character": 3, "option": "move:14"}], "final": True})
        self.mine([{"pawnId": 2, "playerId": 0, "type": 2, "grid": 13, "targetId": -1},
                   {"pawnId": 3, "playerId": 0, "type": 2, "grid": 15, "targetId": -1}])
        acts = {a["character"]: a for a in self.turn(2)["history"][0]["actions"]}
        self.assertEqual(set(acts[2]), {"character", "did", "square"})
        self.assertTrue(acts[3]["you_ordered_it"] and acts[3]["moriarty_overrode_sherlock"])


class Orders(Outside):
    def test_the_turn_waits_for_it_and_ends_when_it_is_final(self):
        self.begin(D, S)
        self.turn()
        self.mine()
        self.say({"turn": 1, "orders": [{"character": 2, "option": "move:13"}]})
        self.assertIsNone(self.played())
        self.assertEqual(self.announced, [])
        b = self.say({"turn": 1, "orders": [{"character": 2, "option": "search:13:2"}], "final": True})
        self.assertTrue(b["reply"]["ok"])
        self.assertEqual((self.played()[2]["type"], self.played()[2]["targetId"]), (3, 2))

    def test_out_of_time_its_last_orders_are_played(self):
        self.begin(D, S, seconds=1)
        self.room.npc_orders = lambda by: []
        self.turn()
        self.say({"turn": 1, "orders": [{"character": 2, "option": "move:14"}]})
        self.mine()
        self.assertIsNone(self.played())
        run(asyncio.sleep(1.2))
        self.assertEqual({q: c["grid"] for q, c in self.played().items()}, {2: 14})

    def test_the_normal_ai_plays_if_nothing_came(self):
        self.begin(D, S, seconds=1)
        self.turn()
        with mock.patch.object(M.ai, "plan_moriarty", wraps=M.ai.plan_moriarty) as plan:
            self.mine()
            plan.assert_not_called()
            run(asyncio.sleep(1.2))
        self.assertEqual(plan.call_count, 1)
        self.assertIsNotNone(self.played())

    def test_giving_no_orders_is_a_choice(self):
        self.begin(D, S)
        self.turn()
        self.say({"turn": 1, "orders": [], "final": True})
        with mock.patch.object(M.ai, "plan_moriarty") as plan:
            self.mine()
        plan.assert_not_called()
        self.assertIsNotNone(self.played())

    def test_refused_orders_leave_the_good_ones(self):
        self.begin(D, S)
        self.turn()
        good = {"turn": 1, "orders": [{"character": 2, "option": "move:13"}]}
        self.say(good)
        one = lambda c, o: {"turn": 1, "orders": [{"character": c, "option": o}]}     # noqa: E731
        self.refused(one(1, "move:12"), "cannot do")                 # the target
        self.refused(one(2, "move:99"), "cannot do")
        self.refused(one(0, "assail"), "cannot do")                  # unarmed
        self.refused(one(9, "move:13"), "cannot do")
        self.refused(one("2", "move:13"), "cannot do")
        self.refused({**good, "turn": 2}, "this is turn 1")
        self.refused({"turn": 1, "orders": [{"character": c, "option": f"move:{11 + c}"} for c in (0, 2, 3)]}, "too many")
        self.refused({"turn": 1, "orders": good["orders"] * 2}, "two orders")
        self.refused({"turn": 1, "orders": "move"}, "must be a list")
        self.refused({"turn": 1, "accuse": 0}, "only Sherlock")
        self.refused("{half a fi", "")
        self.refused("[1]", "JSON object")
        self.assertEqual([o["grid"] for o in self.ap.orders(self.room)], [13])

    def test_assail(self):
        self.begin(D, S)
        b = self.turn(ps=pawns(p0={"isHaveWeapon": 1}))
        self.assertIn("assail", b["characters"]["0"]["options"])
        self.say({"turn": 1, "orders": [{"character": 0, "option": "assail"}], "final": True})
        self.mine()
        self.assertEqual((self.played()[0]["type"], self.played()[0]["targetId"]), (5, 51))
        self.assertTrue(self.room.assault)

    def test_moriarty_can_make_a_tired_character_run(self):
        self.begin(D, S)
        b = self.turn(ps=pawns(p2={"isTired": 1}))
        far = [i for k, i in b["characters"]["2"]["options"].items() if k.startswith("move:") and i["distance"][2] > 1]
        self.assertTrue(far)
        self.assertTrue(all(i["tired_shows_your_hand"] for i in far))

    def test_irene_gives_one_order_and_never_assails(self):
        self.begin(D, I)
        b = self.turn(ps=pawns(p0={"isHaveWeapon": 1}))
        self.assertEqual((b["role"], b["orders_allowed"]), ("irene", 1))
        self.assertNotIn("assail", b["characters"]["0"]["options"])
        self.assertEqual(b["characters"]["1"]["options"], {})

    def test_a_teammates_order_wins(self):
        self.begin(W, D)
        self.turn()
        self.say({"turn": 1, "orders": [{"character": 2, "option": "move:14"}], "final": True})
        self.mine([{"pawnId": 2, "playerId": 0, "type": 2, "grid": 13, "targetId": -1}])
        self.assertEqual(self.played()[2]["grid"], 13)


class Special(Outside):
    def test_who_can_use_a_fuse_box(self):
        # the game's order menu: only Moriarty breaks one, with the light on; in the dark Sherlock's side fixes the light
        for its, dark, want in ((S, 0, "break_fusebox"), (S, 1, None), (I, 0, None), (I, 1, None),
                                (D, 0, None), (D, 1, "fix_light"), (W, 0, None), (W, 1, "fix_light")):
            self.begin(D if its in (S, I) else S, its)
            with mock.patch.object(self.room, "found_fuseboxes", lambda: {30: 13}), \
                    mock.patch.object(self.room, "breakable_fuseboxes", lambda: {30: 13}):
                got = self.turn(isBlack=dark)["characters"]["2"]["options"]
            self.assertEqual({k.split(":")[0] for k in got} & {"break_fusebox", "fix_light"}, {want} - {None}, (its, dark))

    def test_only_moriartys_side_sees_which_boxes_are_protected(self):
        for its in (S, I, D, W):
            self.begin(D if its in (S, I) else S, its)
            with mock.patch.object(self.room, "found_fuseboxes", lambda: {30: 13, 31: 14}), \
                    mock.patch.object(self.room, "breakable_fuseboxes", lambda: {30: 13}):
                got = self.turn()["fuse_boxes"]
            self.assertEqual([b.get("protected") for b in got], [False, True] if its in (S, I) else [None, None], its)

    def test_items_and_house_objects(self):
        self.begin(S, D)
        items = [{"itemType": 4, "itemId": 7}, {"itemType": 5, "itemId": 8}, {"itemType": 1, "itemId": 9}]
        ps = pawns(p2={"itemList": items, "isInjure": 1, "isHaveWeapon": 1}, p3={"isHungry": 1})
        b = self.turn(ps=ps, itemTypes=[4, 1, 2], roomList=[{"roomId": 2, "gridList": [{"gridId": 12}, {"gridId": 13}]}],
                      csrObjects={"gas": [[70, 13, 1, 1]], "dogs": [[71, 14, 0]], "drops": [[72, 13, 1], [75, 13, 0], [76, 13, 2]],
                                  "byways": [[73, 13, 0, 0], [74, 13, -1, 0]]})
        got = b["characters"]["2"]["options"]
        for o in ("fix_gas:13:70", "attack:14:71", "pick:13:72", "heal:13:2", "feed:14:3", "open_passage:13:73"):
            self.assertIn(o, got)
        self.assertIn("attack:14:71", b["characters"]["3"]["options"])      # no weapon needed
        self.assertNotIn("open_passage:13:74", got)         # nobody has found it
        for o in ("pick:13:75", "pick:13:76"):              # it already carries a medicine and a weapon
            self.assertNotIn(o, got)
            self.assertIn(o, b["characters"]["1"]["options"])
        order = self.ap.options(self.room)[2]
        self.assertEqual((order["heal:13:2"][1]["itemId"], order["heal:13:2"][1]["targetId"]), (7, 52))
        spray = [o for k, (_, o) in order.items() if k.startswith("spray:")]
        self.assertTrue(spray and all(o["target"] != o["grid"] and o["itemId"] == 8 for o in spray))

    def test_it_sees_injuries_and_which_threat_it_is(self):
        self.begin(S, D)
        ps = pawns(p2={"isInjure": 1, "injureCount": 1}, p3={"isInjure": 1, "injureCount": 2, "isBlind": 1})
        for witness, kind in ((1, "traitor"), (0, "dog")):
            b = self.turn(ps=ps, csrObjects={"dogs": [[71, 14, 0]]},
                          threatList=[{"uniqId": 71, "gridId": 14, "roomId": 2, "isDie": 0, "isWitness": witness}])
            self.assertEqual(b["dogs_or_traitor"], [{"id": 71, "kind": kind, "square": 14}])
            self.assertEqual([b["characters"][q]["injury"] for q in "123"], [0, 1, 2])


class Deduction(Outside):
    def reach(self):
        self.begin(S, D)
        self.turn()

    def answers(self):
        got = [d for c, d in self.sent if c == "StartAnswerPhase"]
        return got[-1]["Data"]["selections"] if got else None

    def test_it_accuses(self):
        self.reach()
        run(self.room.p_SetSelectionPhase(self.me, {}))
        self.assertEqual(self.board()["phase"], "deduction")
        self.assertIsNone(self.answers())
        b = self.say({"turn": 1, "accuse": 4})
        self.assertEqual(self.answers(), [{"player_id": self.bot, "killer": 4}])
        self.assertEqual((b["phase"], b["villain"], b["winner"]), ("ended", 0, "draw"))     # a wrong accusation

    def test_out_of_time_its_suspect_is_accused(self):
        self.reach()
        self.say({"turn": 1, "accuse": 0})
        with mock.patch.object(M, "SELECTION_SECONDS", -4.95):
            run(self.room.p_SetSelectionPhase(self.me, {}))
            self.assertIsNone(self.answers())
            run(asyncio.sleep(0.2))
        self.assertEqual(self.answers(), [{"player_id": self.bot, "killer": 0}])
        self.assertEqual(self.room.winner, "sherlock")

    def test_a_suspect_ruled_out_since_is_not_accused(self):
        self.reach()
        self.say({"turn": 1, "accuse": 4})
        self.turn(2, pawns(**{f"p{i}": {"isKillerCandidate": 0} for i in range(1, 6)}))
        with mock.patch.object(M, "SELECTION_SECONDS", -4.95):
            run(self.room.p_SetSelectionPhase(self.me, {}))
            run(asyncio.sleep(0.2))
        self.assertEqual(self.answers(), [{"player_id": self.bot, "killer": 0}])       # the normal AI's guess


class TakenOut(Outside):
    """The admin page takes it out in the middle of a match (admin.handle_ai_player)."""

    def test_the_normal_ai_plays_on(self):
        self.begin(D, S)
        self.turn()
        self.mine()
        self.assertIsNone(self.played())                # waiting for its orders
        run(self.ap.take_out())
        self.assertTrue(self.played())
        self.assertEqual(self.room.members[self.bot]["name"], "Claude (AI)")    # until the match is over
        self.assertEqual(self.board()["phase"], "no room")
        self.room.phase = "ended"
        run(self.room.p_Rematch(self.me, {}))
        self.assertNotIn("Claude", self.room.members[self.bot]["name"])

    def test_orders_already_sent_are_kept(self):
        self.begin(D, S)
        self.room.npc_orders = lambda by: []
        self.turn()
        self.say({"turn": 1, "orders": [{"character": 2, "option": "move:14"}]})
        run(self.ap.take_out())
        self.mine()
        self.assertEqual({q: c["grid"] for q, c in self.played().items()}, {2: 14})

    def test_in_the_deduction_the_normal_ai_accuses(self):
        self.begin(S, D)
        self.turn()
        run(self.room.p_SetSelectionPhase(self.me, {}))
        self.assertEqual(self.room.phase, "selection")
        run(self.ap.take_out())
        self.assertEqual(self.room.phase, "ended")
        self.assertEqual([d["Data"]["selections"][0]["player_id"] for c, d in self.sent if c == "StartAnswerPhase"], [self.bot])

    def test_turned_off_it_leaves_nothing_behind(self):
        self.begin(D, S, seconds=1)
        self.turn()
        self.say({"turn": 1, "orders": [], "final": False})

        async def go():
            self.ap.start()
            await asyncio.sleep(0.1)
            await self.ap.turn_off()
        run(go())
        run(asyncio.sleep(1.2))
        self.assertTrue(self.ap.loop.done() and self.ap.task.done())
        self.assertEqual(os.listdir(os.path.join(self.dir, aiplayer.FOLDER)), [])


class Switch(unittest.TestCase):
    def test_developer_mode_is_a_setting(self):
        import core
        import webapp
        home = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, home, True)
        with mock.patch.object(core, "app_dir", lambda: home):
            api = webapp.Api()
            self.assertEqual(api.dev_roles_state(), {"dev": False, "can": True})
            self.assertTrue(api.dev_set(True)["dev"])
            api.dev_ai_set(True, "Bot")
            self.assertEqual(core.dev_ai_player(), "Bot")
            self.assertEqual(api.dev_set(False), {"dev": False, "can": True})
            self.assertEqual(core.dev_ai_player(), "")          # off: what was picked doesn't count, and stays for next time
            self.assertEqual(api.dev_set(True)["ai_name"], "Bot")

    def test_released_launchers_have_none(self):
        import core
        import webapp
        home = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, home, True)
        with mock.patch.object(core, "app_dir", lambda: home):
            cfg = core.load_config()            # turned on before, or by hand in the file
            cfg.update(dev=True, dev_ai=True, dev_ai_name="Bot", dev_killer="orig:" + core.MODEL_SLOTS[0][0])
            core.save_config(cfg)
            api = webapp.Api()
            self.assertEqual((core.dev_ai_player(), bool(core.dev_forced_roles())), ("Bot", True))
            with mock.patch.object(core, "VERSION", "1.6.5"):
                off = {"dev": False, "can": False}
                self.assertEqual((core.dev_ai_player(), core.dev_forced_roles()), ("", None))
                self.assertEqual([api.dev_roles_state(), api.dev_set(True), api.dev_ai_set(True, "X"),
                                  api.dev_roles_set("", "")], [off] * 4)


if __name__ == "__main__":
    unittest.main()
