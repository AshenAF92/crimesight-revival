"""The scenario catalog (server/catalog.py) through the server's HTTP: publishing, the secret key, copies of someone
else's scenario, the per-player cap, downloads, and the admin page's Remove and backup."""
import asyncio
import io
import json
import shutil
import tempfile
import unittest
import zipfile
from unittest import mock

import _paths  # noqa: F401
from aiohttp.test_utils import TestClient, TestServer

import catalog
import server

ADMIN = {"X-CSR-Admin": "secret"}
PW = {"X-CSR-Password": "pw"}


def layout(name="Mine", rooms=1, gas=0):
    return {"base": "Stage_Yokn", "name": name, "rooms": [{"src": k, "i": k * 3, "j": 0, "rot": 0} for k in range(rooms)],
            "blocked": [], "byways": [], "wolves": [], "gas": [[1.5, 1.5]] * gas, "spawns": [[0, 0]],
            "junk": "dropped"}


class CatalogServer(unittest.TestCase):
    def setUp(self):
        keys = mock.patch("cscrypto._keys", lambda: None)
        keys.start()
        self.addCleanup(keys.stop)
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)
        self.loop = asyncio.new_event_loop()
        asyncio.set_event_loop(self.loop)
        self.addCleanup(self.loop.close)
        self.client = self.start(catalog=True)

    def start(self, **kw):
        app = server.build_app(password="pw", data_dir=self.tmp, idle_reset=True, release="1.0.0",
                               admin_password="secret", **kw)

        async def go():
            c = TestClient(TestServer(app))
            await c.start_server()
            return c
        c = self.loop.run_until_complete(go())
        self.addCleanup(lambda: self.loop.run_until_complete(c.close()))
        return c

    def call(self, method, path, body=None, headers=PW, client=None):
        async def go():
            r = await (client or self.client).request(method, path, headers=headers,
                                                       data=None if body is None else json.dumps(body))
            return r.status, (await r.json() if r.content_type == "application/json" else await r.read())
        return self.loop.run_until_complete(go())

    def publish(self, who="111", lay=..., **kw):
        return self.call("POST", "/revival/catalog/publish",
                         dict({"platform_id": who, "player": f"P{who}", "layout": layout() if lay is ... else lay}, **kw))

    def test_only_on_the_catalog_server(self):
        self.assertTrue(self.call("GET", "/revival/info")[1].get("catalog"))
        other = self.start()
        self.assertNotIn("catalog", self.call("GET", "/revival/info", client=other)[1])
        self.assertEqual(self.call("GET", "/revival/catalog", client=other)[0], 404)

    def test_password(self):
        self.assertEqual(self.call("GET", "/revival/catalog", headers={})[0], 403)

    def test_publish_get_and_update_with_the_key(self):
        st, got = self.publish()
        self.assertEqual(st, 200)
        cid, key = got["entry"]["id"], got["key"]
        st, page = self.call("GET", "/revival/catalog")
        self.assertEqual([e["name"] for e in page["entries"]], ["Mine"])
        self.assertNotIn("junk", page["entries"][0]["layout"])          # only the creator's fields are kept
        self.assertNotIn("key", json.dumps(page))
        # someone else gets it (counted once), the author doesn't count
        for who in ("222", "222", "111"):
            self.call("GET", f"/revival/catalog/{cid}?platform_id={who}")
        self.assertEqual(self.call("GET", f"/revival/catalog/{cid}")[1]["downloads"], 1)
        # an update needs the key
        st, err = self.publish(lay=layout("Mine 2", rooms=2), id=cid, key="wrong")
        self.assertEqual((st, err["error"]), (403, "key"))
        st, up = self.publish(lay=layout("Mine 2", rooms=2), id=cid, key=key)
        self.assertEqual((st, up["entry"]["name"], up["entry"]["downloads"]), (200, "Mine 2", 1))
        self.assertNotIn("key", up)
        # and so does taking it out
        self.assertEqual(self.call("POST", "/revival/catalog/remove", {"id": cid, "key": "nope"})[0], 403)
        self.assertEqual(self.call("POST", "/revival/catalog/remove", {"id": cid, "key": key})[0], 200)
        self.assertEqual(self.call("GET", "/revival/catalog")[1]["total"], 0)

    def test_a_copy_must_be_changed_and_says_where_it_comes_from(self):
        st, got = self.publish()
        orig = got["entry"]
        st, err = self.publish("222", layout("Copy"), based_on={"id": orig["id"]})
        self.assertEqual((st, err["error"], err["name"], err["author"]), (409, "duplicate", "Mine", "P111"))
        st, got = self.publish("222", layout("Copy", gas=1), based_on={"id": orig["id"], "name": "fake", "author": "x"})
        self.assertEqual(got["entry"]["based_on"], {"id": orig["id"], "name": "Mine", "author": "P111"})

    def test_cap_per_player(self):
        for n in range(catalog.MAX_PER_PLAYER):
            self.assertEqual(self.publish(lay=layout(f"S{n}", gas=n))[0], 200)
        st, err = self.publish(lay=layout("one more", gas=99))
        self.assertEqual((st, err["error"], err["n"]), (403, "too_many", catalog.MAX_PER_PLAYER))
        self.assertEqual(self.publish("222", lay=layout("other player", gas=99))[0], 200)

    def test_bad_layouts(self):
        for bad in (None, {"base": "Stage_Other", "rooms": [1], "name": "x"}, dict(layout(), rooms=[]),
                    dict(layout(), name="  "), dict(layout(), gas="no")):
            st, err = self.publish(lay=bad)
            self.assertEqual((st, err["error"]), (400, "bad_layout"), bad)

    def test_search_sort_and_pages(self):
        self.publish("1", layout("Alpha"))
        self.publish("2", layout("Beta", gas=1))
        _, b = self.call("GET", "/revival/catalog?sort=new")
        self.assertEqual(sorted(e["name"] for e in b["entries"]), ["Alpha", "Beta"])
        alpha = next(e for e in b["entries"] if e["name"] == "Alpha")
        self.call("GET", f"/revival/catalog/{alpha['id']}?platform_id=9")
        self.assertEqual(self.call("GET", "/revival/catalog?sort=popular")[1]["entries"][0]["name"], "Alpha")
        self.assertEqual([e["name"] for e in self.call("GET", "/revival/catalog?q=p2")[1]["entries"]], ["Beta"])
        with mock.patch.object(catalog, "PAGE_SIZE", 1):
            p = self.call("GET", "/revival/catalog?page=1")[1]
        self.assertEqual((p["page"], p["pages"], len(p["entries"])), (1, 2, 1))

    def test_description_is_kept_searched_and_not_part_of_the_fingerprint(self):
        self.start()
        lay = dict(layout("Quiet"), desc="  Tight   corridors,\nlots of gas  ")
        e = self.publish("111", lay)[1]["entry"]
        self.assertEqual(e["layout"]["desc"], "Tight corridors, lots of gas")
        self.assertEqual([x["name"] for x in self.call("GET", "/revival/catalog?q=corridors")[1]["entries"]], ["Quiet"])
        # only the description changed: still the same scenario
        self.assertEqual(self.publish("222", dict(lay, name="Other", desc="Mine now"))[1]["error"], "duplicate")
        long = self.publish("111", dict(layout("Long", rooms=2), desc="x" * 500))[1]["entry"]
        self.assertEqual(len(long["layout"]["desc"]), catalog.MAX_DESC)

    def test_kept_after_a_restart(self):
        cid = self.publish()[1]["entry"]["id"]
        again = self.start(catalog=True)
        self.assertEqual(self.call("GET", f"/revival/catalog/{cid}", client=again)[1]["name"], "Mine")

    def test_admin_remove_keeps_it_out_until_allowed_and_backup(self):
        cid = self.publish()[1]["entry"]["id"]
        st, data = self.call("GET", "/revival/admin/catalog", headers=ADMIN)
        self.assertEqual([e["id"] for e in data["entries"]], [cid])
        self.assertEqual(data["entries"][0]["rooms"], [[0, 1, 10, 11, 20, 21]])
        st, zipped = self.call("GET", "/revival/admin/catalog/backup", headers=ADMIN)
        self.assertEqual(zipfile.ZipFile(io.BytesIO(zipped)).namelist(), [f"catalog/{cid}.json"])
        self.assertEqual(self.call("POST", "/revival/admin/catalog/remove", {"id": cid}, headers=ADMIN)[0], 200)
        self.assertEqual(self.call("GET", "/revival/catalog")[1]["total"], 0)
        st, err = self.publish("333", layout("Same layout, new name"))
        self.assertEqual((st, err["error"]), (403, "removed"))
        removed = self.call("GET", "/revival/admin/mods", headers=ADMIN)[1]["removed"]
        self.assertEqual(len(removed), 1)
        self.call("POST", "/revival/admin/mods/allow", {"key": removed[0]["key"]}, headers=ADMIN)
        self.assertEqual(self.publish("333", layout("Same layout, new name"))[0], 200)

    def test_admin_map_only_has_numbers(self):
        """The page draws what players published: nothing but numbers may reach it as a map."""
        self.publish(lay=dict(layout("Marks"), gas=[[1.5, 16.5], ["<b>", 1], 7, None], spawns=[[0, 1], ["nan", 0]],
                              blocked=["3,0", "<script>", {"a": 1}], byways=["1e999,0"], wolves=["-3,6"]))
        e = self.call("GET", "/revival/admin/catalog", headers=ADMIN)[1]["entries"][0]
        self.assertEqual(e["marks"], {"gas": [[0.25, 2.75]], "spawns": [[0, 1]], "blocked": [[0.5, 0]], "byways": [],
                                      "wolves": [[-0.5, 1]]})
        # rooms this server can't read: listed all the same, without a map
        self.publish("222", dict(layout("Odd"), rooms=["x"]))
        e = next(x for x in self.call("GET", "/revival/admin/catalog", headers=ADMIN)[1]["entries"] if x["name"] == "Odd")
        self.assertEqual((e["rooms"], e["room_count"]), (None, 1))

    def test_admin_state_says_whether_there_is_a_catalog(self):
        self.assertTrue(self.call("GET", "/revival/admin/state", headers=ADMIN)[1]["catalog"])


if __name__ == "__main__":
    unittest.main()


class LauncherFlow(unittest.TestCase):
    """Two players' launchers (webapp.Api) against a real catalog server: publish, get, a changed copy, an update."""

    def setUp(self):
        import socket
        import core
        import webapp
        from test_stage_creator import CAT
        self.core, self.webapp = core, webapp
        keys = mock.patch("cscrypto._keys", lambda: None)
        keys.start()
        self.addCleanup(keys.stop)
        self.tmp = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.tmp, True)
        with socket.socket() as s:
            s.bind(("127.0.0.1", 0))
            port = s.getsockname()[1]
        self.srv = server.BackgroundServer(port=port, password="pw", data_dir=self.tmp + "/server", release="1.0.0",
                                           catalog=True).start()
        self.addCleanup(self.srv.stop)
        # the made-up game catalogue of the creator tests, with a real base scenario name
        cat = json.loads(json.dumps(CAT).replace('"S"', '"Stage_Yokn"'))
        env = mock.patch.dict("os.environ", {"CSR_CATALOG_URL": f"127.0.0.1:{port}", "CSR_CATALOG_PASSWORD": "pw"})
        env.start()
        self.addCleanup(env.stop)
        self.cat = cat
        self.who = None
        for name, fn in (("app_dir", lambda: self.home("app")), ("stages_dir", lambda: self.home("stages")),
                         ("stage_catalog", lambda *a, **k: cat)):
            p = mock.patch.object(core, name, fn)
            p.start()
            self.addCleanup(p.stop)

    def home(self, kind):
        import os
        d = os.path.join(self.tmp, self.who, kind)
        os.makedirs(d, exist_ok=True)
        return d

    def player(self, who, steam):
        self.who = who
        api = self.webapp.Api()
        api._steam = (steam, who)
        return api

    def save(self, api, name, gas=None):
        import stagelayout
        lay = stagelayout.default_layout(self.cat, "Stage_Yokn")
        lay["name"] = name
        lay["gas"] = gas if gas is not None else [[-1.5, 1.5]]     # not the original (that can't be published)
        return api.stage_save(lay)["id"]

    def entries(self, api):
        r = api.catalog_browse()
        self.assertNotIn("error", r)
        return {e["name"]: e for e in r["entries"]}

    def test_an_unchanged_original_is_refused(self):
        import stagelayout
        ann = self.player("ann", "111")
        lay = stagelayout.default_layout(self.cat, "Stage_Yokn")
        lay.update(name="Just renamed", desc="Only the name and this line are new.")
        r = ann.catalog_publish(ann.stage_save(lay)["id"])
        self.assertIn("error", r)
        self.assertIn("01", r["error"])                     # names the original it matches
        self.assertEqual(self.entries(ann), {})

    def test_whole_flow(self):
        ann = self.player("ann", "111")
        sid = self.save(ann, "Manor")
        self.assertIn("ok", ann.catalog_publish(sid))
        e = self.entries(ann)["Manor"]
        self.assertTrue(e["mine"])
        self.assertEqual(e["state"], "have")
        self.assertTrue(e["map"]["rooms"])
        self.assertEqual([x.get("catalog") for x in ann._stage_layouts()], ["own"])

        bob = self.player("bob", "222")
        e = self.entries(bob)["Manor"]
        self.assertEqual((e["mine"], e["state"]), (False, "get"))
        got = bob.catalog_get(e["id"])
        self.assertEqual(got["entry"]["state"], "have")
        mine = got["id"]
        self.assertEqual(self.core.stage_load(mine)["name"], "Manor")
        # the same layout can't go up again; a changed one can, and says whose it was
        self.assertIn("Manor", bob.catalog_publish(mine)["error"])
        self.save_over(bob, mine, gas=[])
        self.assertIn("ok", bob.catalog_publish(mine))
        self.assertEqual([x.get("catalog") for x in bob._stage_layouts()], ["own"])
        listed = bob.catalog_browse()["entries"]
        self.assertEqual(len(listed), 2)                           # two "Manor"s: the author tells them apart
        copy = next(x for x in listed if x["mine"])
        self.assertEqual(copy["based_on"]["author"], "ann")

        # Ann's update reaches a copy nobody changed
        carl = self.player("carl", "333")
        carl.catalog_get(next(x for x in carl.catalog_browse()["entries"] if x["author"] == "ann")["id"])
        self.who = "ann"
        self.save_over(ann, sid, gas=[[1.5, 1.5], [7.5, 1.5]])
        self.assertIn("ok", ann.catalog_publish(sid))
        self.who = "carl"
        e = next(x for x in carl.catalog_browse()["entries"] if x["author"] == "ann")
        self.assertEqual(e["state"], "update")
        self.assertEqual(carl.catalog_get(e["id"])["entry"]["state"], "have")
        self.assertEqual(len(self.core.stage_list()), 1)          # updated in place, not a second copy

        # Bob takes his version out: his copy is Ann's again (edited, so it doesn't get her updates)
        self.who = "bob"
        self.assertIn("ok", bob.catalog_remove(copy["id"]))
        self.assertEqual([x.get("catalog") for x in bob._stage_layouts()], ["got"])
        self.assertEqual([x["state"] for x in bob.catalog_browse()["entries"]], ["edited"])

        # only Ann can take hers out; her own copy stays
        self.who = "carl"
        self.assertIn("error", carl.catalog_remove(e["id"]))
        self.who = "ann"
        self.assertIn("ok", ann.catalog_remove(e["id"]))
        self.assertEqual(len(self.core.stage_list()), 1)
        self.assertEqual(ann.catalog_browse()["entries"], [])

    def test_description_and_save_as_copy(self):
        ann = self.player("ann", "111")
        import stagelayout
        lay = dict(stagelayout.default_layout(self.cat, "Stage_Yokn"), name="Manor", desc="A quiet manor", gas=[[-1.5, 1.5]])
        sid = ann.stage_save(lay)["id"]
        self.assertEqual(self.core.stage_load(sid)["desc"], "A quiet manor")
        self.assertIn("ok", ann.catalog_publish(sid))
        self.assertEqual(self.entries(ann)["Manor"]["desc"], "A quiet manor")

        # Bob gets it and saves a copy: the copy is new, the original stays his linked copy
        bob = self.player("bob", "222")
        mine = bob.catalog_get(self.entries(bob)["Manor"]["id"])["id"]
        c = bob.stage_copy(dict(self.core.stage_load(mine), gas=[]), mine)
        self.assertEqual(c["name"], "Manor (copy)")
        self.assertEqual(self.core.stage_load(mine)["gas"], [[-1.5, 1.5]])
        self.assertEqual(bob.stage_copy(self.core.stage_load(c["id"]), c["id"])["name"], "Manor (copy) 2")
        badges = {x["name"]: x.get("catalog") for x in bob._stage_layouts()}
        self.assertEqual(badges, {"Manor": "got", "Manor (copy)": None, "Manor (copy) 2": None})
        self.assertEqual(self.entries(bob)["Manor"]["local"], mine)     # Browse still points at the one he got
        # published, the changed copy still says where it came from
        self.assertIn("ok", bob.catalog_publish(c["id"]))
        copy = next(x for x in bob.catalog_browse()["entries"] if x["mine"])
        self.assertEqual(copy["based_on"]["author"], "ann")

    def save_over(self, api, sid, gas):
        lay = self.core.stage_load(sid)
        lay["gas"] = gas
        api.stage_save(lay, sid)
