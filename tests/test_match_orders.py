"""Who wins a character several players ordered (Room.build_action_data in server/match.py)."""
import random
import unittest

import _paths  # noqa: F401
import match

M = match


def room(**roles):
    """A room with just its people (player id -> role); everything but the order merging is stubbed out."""
    r = object.__new__(M.Room)          # no server needed
    r.members = {pid: {"role": role} for pid, role in roles.items()}
    r.id, r.turn, r.killer, r.target = "test", 1, 0, 1
    r.bot_orders = {}
    r.moriarty_mem = None
    r.item_types, r.box_finder, r.broken_boxes = [1, 7], {}, set()      # item 1 is a fuse box plan
    r.ghost_moriarty = lambda: []
    r.resolve_item = dict
    r.npc_orders = lambda by_pawn: []
    r.score_actions = lambda commands, owner: None
    r.remember = lambda commands, by_sherlock, mem=None: None
    r.log_call = lambda *a: None
    r.roll_hazard = lambda kind: -1
    return r


def order(pawn, grid):
    return {"payload": {"list": [{"pawnId": pawn, "type": 1, "grid": grid, "targetId": -1}]}}


def result(r, payloads, pawn=3):
    """The order that runs on the character, as Sherlock sees it."""
    cmds = r.build_action_data(payloads)[M.ROLE_KEY[M.ROLE_DETECTIVE]]["commandList"]
    return next(c for c in cmds if c["pawnId"] == pawn)


class OrderPriority(unittest.TestCase):
    def setUp(self):
        random.seed(1)

    def test_irene_and_sherlock_are_drawn(self):
        r = room(irene=M.ROLE_IRENE, sherlock=M.ROLE_DETECTIVE)
        wins = {"irene": 0, "sherlock": 0}
        for _ in range(200):
            c = result(r, {"irene": order(3, 11), "sherlock": order(3, 22)})
            wins["irene" if c["grid"] == 11 else "sherlock"] += 1
            self.assertFalse(c["isBatting"])        # Irene's win never shows; Sherlock's own order isn't a clash
        self.assertGreater(wins["irene"], 50)
        self.assertGreater(wins["sherlock"], 50)

    def test_irene_and_watson_are_drawn(self):
        r = room(irene=M.ROLE_IRENE, watson=M.ROLE_WATSON)
        grids = {result(r, {"irene": order(3, 11), "watson": order(3, 22)})["grid"] for _ in range(100)}
        self.assertEqual(grids, {11, 22})

    def test_moriarty_beats_everyone_and_shows_against_sherlock(self):
        r = room(moriarty=M.ROLE_CRIMINAL, irene=M.ROLE_IRENE, sherlock=M.ROLE_DETECTIVE)
        for _ in range(50):
            c = result(r, {"moriarty": order(3, 33), "irene": order(3, 11), "sherlock": order(3, 22)})
            self.assertEqual(c["grid"], 33)
            self.assertTrue(c["isBatting"])

    def test_moriarty_over_irene_alone_does_not_show(self):
        r = room(moriarty=M.ROLE_CRIMINAL, irene=M.ROLE_IRENE)
        c = result(r, {"moriarty": order(3, 33), "irene": order(3, 11)})
        self.assertEqual(c["grid"], 33)
        self.assertFalse(c["isBatting"])

    def test_same_order_as_sherlock_does_not_show(self):
        r = room(moriarty=M.ROLE_CRIMINAL, sherlock=M.ROLE_DETECTIVE)
        self.assertFalse(result(r, {"moriarty": order(3, 22), "sherlock": order(3, 22)})["isBatting"])


class ProtectedFuseBoxes(unittest.TestCase):
    """The game's rule: a fuse box is protected unless an order from Moriarty or Irene found it."""
    SEARCH = {"pawnId": 3, "type": M.INSTRUCT_SEARCH, "grid": 11, "targetId": 20, "itemId": 1}
    ROLES = dict(moriarty=M.ROLE_CRIMINAL, irene=M.ROLE_IRENE, sherlock=M.ROLE_DETECTIVE, watson=M.ROLE_WATSON)

    def found_by(self, *who, item=1, alone=False):
        """What each role's game gets for that search."""
        r = room(**self.ROLES)
        search = dict(self.SEARCH, itemId=item)
        if alone:
            r.npc_orders = lambda by_pawn: [dict(search)]
        payloads = {p: {"payload": {"list": [dict(search, pawnId=3 + i)]}} for i, p in enumerate(who)}
        data = r.build_action_data(payloads)
        return {role: [c.get("isProtect") for c in data[M.ROLE_KEY[self.ROLES[role]]]["commandList"]] for role in self.ROLES}

    def test_moriartys_side_leaves_it_breakable(self):
        for who in ("moriarty", "irene"):
            got = self.found_by(who)
            self.assertEqual((got["moriarty"], got["irene"]), ([False], [False]), who)

    def test_anyone_else_protects_it(self):
        for who in ("sherlock", "watson"):
            got = self.found_by(who)
            self.assertEqual((got["moriarty"], got["irene"]), ([True], [True]), who)
        self.assertEqual(self.found_by(alone=True)["moriarty"], [True])

    def test_both_sides_in_the_same_turn_protect_it(self):
        self.assertEqual(self.found_by("moriarty", "sherlock")["moriarty"], [True, True])

    def test_sherlocks_side_is_never_told(self):
        for who in self.ROLES:
            got = self.found_by(who)
            self.assertEqual((got["sherlock"], got["watson"]), ([None], [None]), who)

    def test_a_search_without_its_furniture_does_not_stop_the_turn(self):
        r = room(**self.ROLES)
        bad = {k: v for k, v in self.SEARCH.items() if k != "targetId"}
        self.assertEqual(len(r.build_action_data({"sherlock": {"payload": {"list": [bad]}}})["detective"]["commandList"]), 1)

    def test_other_finds_say_nothing(self):
        self.assertEqual(self.found_by("sherlock", item=0)["moriarty"], [None])


class Memories(unittest.TestCase):
    def test_moriarty_side_only_counts_its_own_orders(self):
        # Sherlock's memory skips what Sherlock ordered; Moriarty's skips everything it didn't order
        # (it can't tell Sherlock's orders from wandering) and the clash it was told about
        r = room(moriarty=M.ROLE_CRIMINAL, irene=M.ROLE_IRENE, sherlock=M.ROLE_DETECTIVE)
        calls = []
        r.remember = lambda commands, by_sherlock, mem=None: calls.append((set(by_sherlock), mem))
        two = {"payload": {"list": [{"pawnId": p, "type": 1, "grid": g, "targetId": -1} for p, g in ((4, 11), (5, 12))]}}
        r.build_action_data({"moriarty": order(3, 33), "irene": order(2, 10), "sherlock": two})
        r.build_action_data({"moriarty": order(4, 33), "sherlock": two})
        self.assertEqual(calls[0], ({4, 5}, None))
        self.assertEqual(calls[1], ({4, 5}, r.moriarty_mem))       # 2 and 3 are Moriarty's own
        self.assertEqual(calls[3], ({4, 5}, r.moriarty_mem))       # 4 was a clash: Sherlock's, and Moriarty knows


if __name__ == "__main__":
    unittest.main()
