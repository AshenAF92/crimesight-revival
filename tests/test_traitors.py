"""New traitors: they join the draw for the traitor (modelpack.draw), are listed after the characters in the Character
Selection (modelpack.fill_enabled, ModelRoom.pool) and keep no lines when saved (core.save_character). The game's unused
Survivor ("Victim" in the game) is only a model for the traitor (core.model_swaps, modelpack.clean)."""
import random
import unittest
from unittest import mock

import _paths  # noqa: F401
import core
import modelpack

CHAR = {"role": "pawn", "model": "file:a", "anim_from": "PawnTypeData_A", "anims": {}, "talk": {}}
TRAITOR = {"role": "traitor", "model": "file:b", "anim_from": "PawnTypeData_A", "anims": {}, "talk": {}}


class TraitorDraw(unittest.TestCase):
    def test_no_new_traitors_is_the_original(self):
        r = modelpack.draw({"chars": {"aaaaaaaaaa": CHAR}}, set(), random.Random(1))
        self.assertIsNone(r["traitor"])

    def test_new_traitor_comes_out_as_often_as_the_original(self):
        ms = {"chars": {"tttttttttt": TRAITOR}}
        rng = random.Random(7)
        got = [modelpack.draw(ms, set(), rng)["traitor"] for _ in range(2000)]
        new = got.count("tttttttttt")
        self.assertEqual(new + got.count(None), 2000)
        self.assertTrue(850 < new < 1150, new)

    def test_unticked_original_leaves_the_new_one(self):
        ms = {"chars": {"tttttttttt": TRAITOR}}
        for seed in range(20):
            r = modelpack.draw(ms, {modelpack.ORIG_TRAITOR}, random.Random(seed))
            self.assertEqual(r["traitor"], "tttttttttt")

    def test_all_unticked_is_the_original(self):
        ms = {"chars": {"tttttttttt": TRAITOR}}
        r = modelpack.draw(ms, {modelpack.ORIG_TRAITOR, "tttttttttt"}, random.Random(3))
        self.assertIsNone(r["traitor"])

    def test_a_traitor_never_takes_a_seat(self):
        ms = {"chars": {"tttttttttt": TRAITOR}}
        for seed in range(50):
            r = modelpack.draw(ms, set(), random.Random(seed))
            self.assertNotIn("tttttttttt", r["positions"].values())


class TraitorSelection(unittest.TestCase):
    def items(self, off=()):
        out = [{"id": "orig:" + k, "key": k, "role": "pawn", "enabled": "orig:" + k not in off} for k in modelpack.PAWNS]
        out.append({"id": modelpack.ORIG_TRAITOR, "key": modelpack.TRAITOR, "role": "traitor",
                    "enabled": modelpack.ORIG_TRAITOR not in off})
        out.append({"id": "tttttttttt", "role": "traitor", "enabled": "tttttttttt" not in off})
        return out

    def test_traitors_dont_count_as_characters(self):
        # one original character unticked: 5 characters + 2 traitors ticked, so the original comes back
        items = modelpack.fill_enabled(self.items({"orig:PawnTypeData_C"}))
        self.assertTrue(next(i for i in items if i["id"] == "orig:PawnTypeData_C")["enabled"])

    def test_no_traitor_ticked_shows_the_original(self):
        items = modelpack.fill_enabled(self.items({modelpack.ORIG_TRAITOR, "tttttttttt"}))
        self.assertTrue(next(i for i in items if i["id"] == modelpack.ORIG_TRAITOR)["enabled"])
        self.assertFalse(next(i for i in items if i["id"] == "tttttttttt")["enabled"])


class TraitorSaved(unittest.TestCase):
    def test_a_traitor_keeps_no_lines(self):
        cfg = {}
        with mock.patch.object(core, "load_config", lambda: cfg), \
                mock.patch.object(core, "write_config", lambda c: cfg.update(c)):
            cid = core.save_character({"name": "Shade", "role": "traitor", "model": "m.glb", "anim_from": "PawnTypeData_C",
                                       "talk": {"getFood": "Mine!"}, "talk_img": {"@worried": "x"}})
            c = next(x for x in cfg["characters"] if x["id"] == cid)
        self.assertEqual(c["role"], "traitor")
        self.assertEqual((c["talk"], c["talk_img"], c["anim_from"]), ({}, {}, "PawnTypeData_A"))

    def test_unknown_role_is_a_character(self):
        cfg = {}
        with mock.patch.object(core, "load_config", lambda: cfg), \
                mock.patch.object(core, "write_config", lambda c: cfg.update(c)):
            cid = core.save_character({"name": "X", "role": "boss", "model": "m.glb"})
        self.assertEqual(next(x for x in cfg["characters"] if x["id"] == cid)["role"], "pawn")



class SurvivorModel(unittest.TestCase):
    def swaps(self, sw):
        with mock.patch.object(core, "load_config", lambda: {"model_swaps": sw}), \
                mock.patch.object(core, "custom_models", lambda: []):
            return core.model_swaps()

    def test_the_traitor_can_wear_it(self):
        self.assertEqual(self.swaps({modelpack.TRAITOR: modelpack.SURVIVOR}), {modelpack.TRAITOR: modelpack.SURVIVOR})

    def test_it_is_not_a_row_any_more(self):
        self.assertNotIn(modelpack.SURVIVOR, dict(core.MODEL_SLOTS))
        self.assertEqual(self.swaps({modelpack.SURVIVOR: "PawnTypeData_A"}), {})

    def test_models_that_dont_fit_are_dropped(self):
        self.assertEqual(self.swaps({"PawnTypeData_A": modelpack.SURVIVOR, "PawnTypeData_B": modelpack.TRAITOR,
                                     modelpack.TRAITOR: "PawnTypeData_C", "PawnTypeData_D": "PawnTypeData_E"}),
                         {"PawnTypeData_D": "PawnTypeData_E"})

    def test_the_server_takes_it_on_the_traitor_only(self):
        meta = modelpack.empty()
        meta["swaps"] = {modelpack.TRAITOR: modelpack.SURVIVOR}
        self.assertEqual(modelpack.clean(meta)["swaps"], {modelpack.TRAITOR: modelpack.SURVIVOR})
        meta["swaps"] = {modelpack.SURVIVOR: modelpack.TRAITOR}
        with self.assertRaises(modelpack.ModelError):
            modelpack.clean(meta)


class MurderSceneModels(unittest.TestCase):
    """Sherlock and Moriarty: models for everyone (not only developer mode), on the characters, shared in rooms;
    and they can have another model themselves."""
    def swaps(self, sw):
        with mock.patch.object(core, "load_config", lambda: {"model_swaps": sw}), \
                mock.patch.object(core, "custom_models", lambda: []):
            return core.model_swaps()

    def test_offered_outside_developer_mode(self):
        with mock.patch.object(core, "custom_models", lambda: []), mock.patch.object(core, "dev_mode", lambda: False):
            targets = dict(core.model_targets())
        self.assertIn("sherlock", targets)
        self.assertIn("moriarty", targets)

    def test_on_the_characters_not_the_traitor(self):
        self.assertEqual(self.swaps({"PawnTypeData_A": "sherlock", "PawnTypeData_F": "moriarty", modelpack.TRAITOR: "sherlock"}),
                         {"PawnTypeData_A": "sherlock", "PawnTypeData_F": "moriarty"})

    def test_the_server_takes_them(self):
        meta = modelpack.empty()
        meta["swaps"] = {"PawnTypeData_A": "sherlock", "PawnTypeData_B": "moriarty"}
        self.assertEqual(modelpack.clean(meta)["swaps"], {"PawnTypeData_A": "sherlock", "PawnTypeData_B": "moriarty"})

    def test_they_can_have_another_model(self):
        swaps = {"sherlock": "PawnTypeData_A", "moriarty": "sherlock"}
        self.assertEqual(self.swaps(dict(swaps)), swaps)
        self.assertEqual(self.swaps({"sherlock": modelpack.SURVIVOR, "moriarty": "moriarty"}), {})
        meta = dict(modelpack.empty(), swaps=dict(swaps))
        self.assertEqual(modelpack.clean(meta)["swaps"], swaps)

    def test_your_own_model_reaches_the_room_and_the_game(self):
        sha = "ab" * 32
        meta = dict(modelpack.empty(), swaps={"sherlock": modelpack.FILE_PREFIX + sha},
                    files={sha: {"kind": "model", "size": 10, "name": "Detective"}})
        room = modelpack.clean(meta)
        room["files"][sha]["path"] = "x.glb"
        self.assertEqual(core._room_install_set(room)[0], {"sherlock": "custom:rm_" + sha[:16]})

    def test_they_have_no_animations(self):
        sha = "ab" * 32
        meta = dict(modelpack.empty(), anims={"sherlock": {"idle": modelpack.FILE_PREFIX + sha}},
                    files={sha: {"kind": "anim", "size": 10, "name": "Wave"}})
        with self.assertRaises(modelpack.ModelError):
            modelpack.clean(meta)


if __name__ == "__main__":
    unittest.main()
