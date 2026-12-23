"""What sets the AI's difficulty levels apart (server/ai.py), checked in simulated matches on 2026-12-07."""
import random
import unittest
from unittest import mock

import _paths  # noqa: F401
import ai
from test_ai_orders import SCENE, ref, view


def pawn(r, q):
    return next(p for p in r["pawns"] if p["pawnId"] == q)


def square(p, x, z):
    return next(g for g in p["gridList"] if g["gridId"] == x * 10 + z)


class Evidence(unittest.TestCase):
    def test_an_unlikely_approach_says_more(self):
        # 0 at (5, 5), the possible target 1 at (1, 1): walking, only (3, 3) brings 0 close to her
        far = ref({0: (5, 5), 1: (1, 1), 2: (0, 5), 3: (5, 0), 4: (0, 4), 5: (4, 0)})
        p = pawn(far, 0)
        close = ai.approach_evidence(p, square(p, 3, 3), [1], 0)
        away = ai.approach_evidence(p, square(p, 5, 4), [1], 0)
        self.assertGreater(close, 1)
        self.assertLess(away, 0)
        # three squares from her, most squares it can walk to get close: approaching says little
        near = ref({0: (5, 2), 1: (2, 2), 2: (0, 5), 3: (5, 5), 4: (0, 0), 5: (4, 5)})
        q = pawn(near, 0)
        self.assertLess(ai.approach_evidence(q, square(q, 4, 2), [1], 0), close / 3)

    def test_the_expert_weighs_the_evidence_more(self):
        r = ref(SCENE)
        mem = ai.new_memory()
        mem["evidence"] = {2: 1.0}
        v = view(r, boxes=False)
        self.assertGreater(ai.suspicion_hard(v, mem, 2), ai.suspicion(v, mem, 2))
        self.assertGreater(ai.suspicion_expert(v, mem, 2), ai.suspicion_hard(v, mem, 2))


class Watson(unittest.TestCase):
    def test_hard_watson_probes_a_possible_killer(self):
        # 3 is already ruled out, 4 was caught with Moriarty's hand: neither is worth a probe
        r = ref(SCENE, flags={3: {"isKillerCandidate": 0}})
        mem = ai.new_memory()
        mem["moriarty"].add(4)
        for diff in ("hard", "expert", "nightmare"):
            got = set()
            for seed in range(30):
                orders = ai.plan_watson(view(r, boxes=False), 3, diff, random.Random(seed), memory=mem)
                self.assertEqual(len(orders), 1)
                got.add(orders[0]["pawnId"])
            self.assertTrue(got <= {0, 1, 2, 5}, (diff, got))
            self.assertGreater(len(got), 2, diff)      # a random one, so Moriarty can't foresee it

    def test_watson_still_fixes_the_fuse_box_first(self):
        for diff in ("hard", "expert", "nightmare"):
            orders = ai.plan_watson(view(ref(SCENE, dark=True)), 3, diff, random.Random(1), memory=ai.new_memory())
            self.assertEqual(orders[0]["type"], ai.REPAIR, diff)


class Killer(unittest.TestCase):
    # armed killer 0 two squares from target 1, who has company (2): it can't stand on her square unseen
    def test_normal_sometimes_lets_its_killer_act_alone(self):
        idle = 0
        for seed in range(40):
            orders, _ = ai.plan_moriarty(view(ref(SCENE, armed={0}), boxes=False), 0, 0, 1, 2, "normal",
                                         random.Random(seed), memory=ai.new_memory())
            idle += not any(o["pawnId"] == 0 for o in orders)
        self.assertTrue(5 < idle < 35, idle)

    def test_hard_keeps_its_killer_out_of_a_clash(self):
        real = ai.predict_sherlock
        try:
            for predicted in (True, False):
                ai.predict_sherlock = lambda v, m, rng, p=predicted: {0: v.here(0)} if p else {}
                ordered = 0
                for seed in range(40):
                    # unarmed: it would send the killer for a weapon
                    orders, _ = ai.plan_moriarty(view(ref(SCENE), boxes=False), 0, 0, 1, 2, "hard",
                                                 random.Random(seed), memory=ai.new_memory())
                    ordered += any(o["pawnId"] == 0 for o in orders)
                if predicted:
                    self.assertEqual(ordered, 0)
                else:
                    self.assertGreater(ordered, 20)
        finally:
            ai.predict_sherlock = real


def final(**k):
    r = ref(SCENE, armed={0}, **k)
    r["isLastTurn"] = 1
    return r


class Strike(unittest.TestCase):
    # killer 0 armed, two squares from target 1, who has company (2)
    def test_kill_chances(self):
        v = view(ref(SCENE, armed={0}), boxes=False)
        here = {q: v.here(q) for q in v.ids()}
        self.assertEqual(ai.kill_chances(v, 0, 1, here, {}), {})                    # 2 sees it
        far = max(v.grids(2), key=lambda g: v.dist(g, 1))
        alone = {**here, 2: far}
        self.assertEqual(ai.kill_chances(v, 0, 1, alone, {}), {v.pawns[1]["gridId"]: 1.0})
        v.dark = True                                                               # in the dark, 2 isn't on her square
        self.assertEqual(ai.kill_chances(v, 0, 1, here, {}), {v.pawns[1]["gridId"]: 1.0})
        free = ai.kill_chances(view(ref(SCENE, armed={0}), boxes=False), 0, 1, {}, {})
        self.assertTrue(0 < sum(free.values()) < 1)

    def test_where_someone_may_end_adds_up(self):
        v = view(ref(SCENE, armed={0}))
        pred = ai.forecast(v, ai.new_memory(), random.Random(1), ai.FORECASTS)
        self.assertTrue(pred)
        for q in v.ids():
            self.assertAlmostEqual(sum(c for c, _ in ai.ends(v, q, {}, pred).values()), 1)
            self.assertAlmostEqual(sum(c for c, _ in ai.ends(v, q, {}, {}).values()), 1)

    def test_a_tired_villain_still_reaches_three_squares(self):
        # seen in a real match (2026-12-22): the villain had run the turn before and its Assail still went 3 squares
        pos = {0: (0, 3), 1: (0, 0), 2: (5, 5), 3: (5, 4), 4: (5, 3), 5: (4, 5)}
        r = ref(pos, armed={0}, flags={0: {"isTired": 1}})
        me = pawn(r, 0)
        me["gridList"] = [g for g in me["gridList"] if g["pawnDistance"][0] <= 2]
        v = view(r, boxes=False)
        stay = {q: v.here(q) for q in v.ids()}
        self.assertEqual(ai.kill_chances(v, 0, 1, stay, {}), {0: 1.0})
        me["hungryCount"] = 1                                                       # hunger does shorten it
        self.assertEqual(ai.kill_chances(view(r, boxes=False), 0, 1, stay, {}), {})

    def test_after_a_failed_assail_it_strikes_again(self):
        # the final command phase: no other turn after it, however many the match had left
        for diff in ("easy", "normal", "hard", "expert", "nightmare"):
            for seed in range(20):
                orders, kill = ai.plan_moriarty(view(final(turn=3), boxes=False), 0, 0, 1, 2, diff,
                                                random.Random(seed), memory=ai.new_memory())
                self.assertTrue(kill, (diff, seed))
                self.assertEqual([o["pawnId"] for o in orders if o["type"] == ai.TARGET], [0], diff)

    def test_hides_for_a_draw_when_the_kill_is_unlikely(self):
        needs = []
        with mock.patch.object(ai, "best_kill", lambda *a: needs.append(a[-1])):
            for scene in (ref(SCENE, turn=10, armed={0}), final(turn=3)):
                for needed in (ai.STRIKE_HARD, ai.STRIKE_EXPERT):
                    ai.strike(view(scene, boxes=False), 0, 0, 1, ai.new_memory(), 2, random.Random(1), (), needed, 1)
        self.assertEqual(needs, [0.1, 0.1, 0, 0])       # last turn: a real chance or hiding; once revealed, anything

    def test_hard_goes_for_her_at_the_end(self):
        pos = {0: (5, 5), 1: (0, 0), 2: (0, 1), 3: (1, 0), 4: (1, 1), 5: (2, 2)}    # too far, and never alone
        for turn, closer in ((9, True), (3, False)):
            moves = 0
            for seed in range(20):
                v = view(ref(pos, armed={0}, turn=turn), boxes=False)
                with mock.patch.object(ai, "predict_sherlock", lambda *a: {}):
                    orders, _ = ai.plan_moriarty(v, 0, 0, 1, 2, "hard", random.Random(seed), memory=ai.new_memory())
                moves += any(o["pawnId"] == 0 and o["isRun"] for o in orders)
            self.assertEqual(moves == 20, closer, turn)


class Sherlock(unittest.TestCase):
    def test_safer_orders(self):
        # suspect 0 is armed and close to 1: moving the plain orders never leaves anyone more in danger
        v = view(ref(SCENE, armed={0}), boxes=False)
        sus = dict.fromkeys(v.ids(), 0)
        better = 0
        for seed in range(20):
            rng = random.Random(seed)
            before = [ai.order(v, 0, q, ai.MOVE, rng.choice(v.grids(q))) for q in (1, 2, 3)]
            after = ai.safer(v, 0, list(before), sus, rng, 6)
            self.assertEqual([o["pawnId"] for o in after], [1, 2, 3])
            a, b = ai.danger_of_plan(v, before, sus), ai.danger_of_plan(v, after, sus)
            self.assertLessEqual(b, a)
            better += b < a
        self.assertGreater(better, 15)

    def test_nothing_to_fear_from_someone_unarmed(self):
        v = view(ref(SCENE), boxes=False)
        self.assertEqual(ai.danger_of_plan(v, [], dict.fromkeys(v.ids(), 0)), 0)


class Irene(unittest.TestCase):
    def test_she_gets_in_sherlocks_way(self):
        # unarmed killer: nothing to clear for a murder yet, so her order goes to a character Sherlock would order
        for diff in ("hard", "expert", "nightmare"):
            for seed in range(20):
                v = view(ref(SCENE), boxes=False)
                with mock.patch.object(ai, "predict_sherlock", lambda *a: {1: v.here(1), 3: v.here(3)}):
                    orders = ai.plan_irene(v, 1, 0, 1, diff, random.Random(seed), memory=ai.new_memory())
                self.assertEqual([o["pawnId"] for o in orders], [3], diff)          # never the target (1)
                self.assertNotEqual(orders[0]["grid"], v.pawns[3]["gridId"], diff)  # not what Sherlock wanted

    def test_never_the_target_nor_an_assail(self):
        for diff in ("easy", "normal", "hard", "expert", "nightmare"):
            for armed in ((), {0}):
                for seed in range(20):
                    orders = ai.plan_irene(view(ref(SCENE, armed=armed)), 1, 0, 1, diff, random.Random(seed),
                                           memory=ai.new_memory())
                    self.assertLessEqual(len(orders), 1)
                    self.assertFalse([o for o in orders if o["pawnId"] == 1 or o["type"] == ai.TARGET], diff)


class WatsonSupport(unittest.TestCase):
    def test_he_sends_someone_for_the_food_he_knows(self):
        r = ref(SCENE, furniture={11: 7}, flags={3: {"isHungry": 1, "hungryCount": 1}})
        food = {"itemList": [{"itemType": ai.ITEM_FOOD, "itemId": 1}]}
        for diff in ("normal", "hard", "expert", "nightmare"):
            v = view(r, boxes=False)
            v.food_objects = {7}
            orders = ai.plan_watson(v, 3, diff, random.Random(1), memory=ai.new_memory())
            self.assertEqual([(o["type"], o["targetId"]) for o in orders], [(ai.SEARCH, 7)], diff)
        full = view(ref(SCENE, furniture={11: 7}, flags={q: food for q in range(6)}), boxes=False)
        full.food_objects = {7}
        self.assertEqual(ai.fetch_food(full, 3, full.ids(), lambda q: True, random.Random(1)), [])


if __name__ == "__main__":
    unittest.main()
