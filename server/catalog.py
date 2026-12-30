"""
CRIMESIGHT Revival - the scenario catalog: scenarios players publish from the launcher's Scenario Creator for everyone
to browse and get. Only on the server started with --catalog (the project's public server): every launcher browses that
one, whichever server it plays on.

A published scenario is the creator's layout (a small JSON, nothing from the game), kept as one file in
<data dir>/catalog/<id>.json. Getting one gives the player a copy of their own; rooms share it as any other of theirs.

Nobody signs in. Publishing gives the author's launcher a secret key for that scenario (only its fingerprint is kept
here): updating or removing it needs that key. Whoever loses it asks on Discord and the admin page removes it.

- GET  /revival/catalog                 ?sort=new|popular&q=&page=: one page of scenarios, layouts included.
- GET  /revival/catalog/{id}            one scenario; ?platform_id= counts a download (once per player, never the
                                        author's own).
- POST /revival/catalog/publish         {"platform_id", "player", "layout"[, "id", "key"][, "based_on": {"id"[, "name",
                                        "author"]}]}: without an id it is a new one ({"id", "key"} back); with one, an
                                        update of that one (the key must match).
- POST /revival/catalog/remove          {"id", "key"}: the author takes it out.

Rules: at most MAX_PER_PLAYER scenarios each; a layout already in the catalog (same fingerprint, any author) is refused,
so a copy can only be published once it has been changed, and then it says which scenario it is based on. A scenario
removed from the admin page is refused when it is published again (db.json "removed_mods", "catalog:<fingerprint>")
until "Allow again".
"""
import hashlib, hmac, io, json, logging, os, re, secrets, threading, time, zipfile

from aiohttp import web

import stagemap
import stageroom

log = logging.getLogger("crimesight.catalog")

MAX_PER_PLAYER = 10
MAX_BYTES = 64 * 1024            # one layout, as stored (the game's own scenarios take a few KB)
MAX_DESC = 200                    # characters in a description (the creator's own limit)
PAGE_SIZE = 24
MAX_SEARCH = 60
BASE = re.compile(r"Stage_Yokn(_v\d{4})?")
ID = re.compile(r"[0-9a-f]{10}")
LISTS = ("rooms", "blocked", "byways", "wolves", "gas", "spawns")


def clean_layout(layout):
    """The layout to keep (only the creator's fields and its name), or None if it isn't one."""
    if not isinstance(layout, dict):
        return None
    out = {k: layout[k] for k in stageroom.FIELDS if k in layout}
    if not BASE.fullmatch(str(out.get("base") or "")) or not out.get("rooms"):
        return None
    if any(not isinstance(out.get(k, []), list) for k in LISTS):
        return None
    name = " ".join(str(layout.get("name") or "").split())[:60]
    if not name:
        return None
    out["name"] = name
    desc = _text(layout.get("desc"), MAX_DESC)
    if desc:
        out["desc"] = desc
    if len(json.dumps(out, separators=(",", ":"))) > MAX_BYTES:
        return None
    return out


def _text(s, n):
    return " ".join(str(s or "").split())[:n]


def _key_hash(key):
    return hashlib.sha256(str(key or "").encode()).hexdigest()


class CatalogError(Exception):
    """code: what the launcher shows (bad_layout, duplicate, removed, too_many, not_found, key); extra: details."""

    def __init__(self, code, status=400, **extra):
        super().__init__(code)
        self.code, self.status, self.extra = code, status, extra


class Catalog:
    def __init__(self, folder):
        self.folder = folder
        self.lock = threading.Lock()
        self.blocked = lambda fingerprint: False      # removed from the admin page (admin.py)
        self.entries = {}
        os.makedirs(folder, exist_ok=True)
        for fn in os.listdir(folder):
            if not (fn.endswith(".json") and ID.fullmatch(fn[:-5])):
                continue
            try:
                with open(os.path.join(folder, fn), encoding="utf-8") as f:
                    e = json.load(f)
                e.pop("base", None)          # (kept apart up to 1.6.16: the layout has it)
                self.entries[e["id"]] = e
            except (OSError, ValueError, KeyError, TypeError):
                log.warning("Unreadable catalog entry %s, left out", fn)
        log.info("Scenario catalog: %d scenarios", len(self.entries))

    # ------------------------------------------------------------ storage
    def _path(self, cid):
        return os.path.join(self.folder, cid + ".json")

    def _save(self, e):
        tmp = self._path(e["id"]) + ".tmp"
        with open(tmp, "w", encoding="utf-8") as f:
            json.dump(e, f, ensure_ascii=False, separators=(",", ":"))
        os.replace(tmp, self._path(e["id"]))

    def _drop(self, cid):
        e = self.entries.pop(cid, None)
        if e is not None:
            try:
                os.remove(self._path(cid))
            except OSError:
                log.warning("Could not delete %s", self._path(cid))
        return e

    # ------------------------------------------------------------ what the launchers see
    @staticmethod
    def public(e, layout=True):
        out = {"id": e["id"], "name": e["name"], "author": e["author"], "hash": e["hash"],
               "base": e["layout"]["base"],         # (launchers up to 1.6.16 show it, and fail without it)
               "published": e["published"], "updated": e["updated"], "downloads": len(e.get("got") or ())}
        if e.get("based_on"):
            out["based_on"] = e["based_on"]
        if layout:
            out["layout"] = e["layout"]
        return out

    def page(self, sort="new", q="", page=0):
        q = _text(q, MAX_SEARCH).casefold()
        with self.lock:
            found = [e for e in self.entries.values()
                     if not q or q in e["name"].casefold() or q in e["author"].casefold()
                     or q in e["layout"].get("desc", "").casefold()]
            if sort == "popular":
                found.sort(key=lambda e: (-len(e.get("got") or ()), -e["updated"]))
            else:
                found.sort(key=lambda e: -e["published"])
            pages = max(1, -(-len(found) // PAGE_SIZE))
            page = max(0, min(int(page or 0), pages - 1))
            return {"entries": [self.public(e) for e in found[page * PAGE_SIZE:(page + 1) * PAGE_SIZE]],
                    "total": len(found), "page": page, "pages": pages}

    def get(self, cid, pid=""):
        with self.lock:
            e = self.entries.get(str(cid))
            if e is None:
                raise CatalogError("not_found", 404)
            if pid and pid != e["pid"] and pid not in e.setdefault("got", []):
                e["got"].append(pid)
                self._save(e)
            return self.public(e)

    # ------------------------------------------------------------ the authors
    def publish(self, pid, player, layout, cid="", key="", based_on=None, now=None):
        """A new scenario (no cid): returns (its public entry, its key). An update (cid and its key): (entry, None)."""
        lay = clean_layout(layout)
        if lay is None:
            raise CatalogError("bad_layout")
        fingerprint = stageroom.layout_hash(lay)
        if self.blocked(fingerprint):
            raise CatalogError("removed", 403)
        now = int(now or time.time())
        with self.lock:
            same = next((e for e in self.entries.values() if e["hash"] == fingerprint and e["id"] != cid), None)
            if same is not None:
                raise CatalogError("duplicate", 409, name=same["name"], author=same["author"])
            if cid:
                e = self.entries.get(str(cid))
                if e is None:
                    raise CatalogError("not_found", 404)
                if not hmac.compare_digest(e["key"], _key_hash(key)):
                    raise CatalogError("key", 403)
                e.update(name=lay["name"], author=_text(player, 40) or e["author"], layout=lay, hash=fingerprint,
                         updated=now)
                self._save(e)
                log.info("Catalog: %s updated %s (%s)", e["author"], e["name"], e["id"])
                return self.public(e), None
            if sum(1 for e in self.entries.values() if e["pid"] == pid) >= MAX_PER_PLAYER:
                raise CatalogError("too_many", 403, n=MAX_PER_PLAYER)
            cid = secrets.token_hex(5)
            while cid in self.entries:
                cid = secrets.token_hex(5)
            key = secrets.token_urlsafe(24)
            e = {"id": cid, "pid": pid, "key": _key_hash(key), "name": lay["name"], "author": _text(player, 40) or "?",
                 "hash": fingerprint, "layout": lay, "published": now, "updated": now, "got": []}
            src = based_on if isinstance(based_on, dict) else None
            if src:
                orig = self.entries.get(str(src.get("id") or ""))
                if orig is not None:
                    e["based_on"] = {"id": orig["id"], "name": orig["name"], "author": orig["author"]}
                elif _text(src.get("name"), 60):            # the original is gone: what the copy remembers of it
                    e["based_on"] = {"id": "", "name": _text(src.get("name"), 60), "author": _text(src.get("author"), 40)}
            self.entries[cid] = e
            self._save(e)
            log.info("Catalog: %s published %s (%s)", e["author"], e["name"], cid)
            return self.public(e), key

    def remove(self, cid, key):
        with self.lock:
            e = self.entries.get(str(cid))
            if e is None:
                raise CatalogError("not_found", 404)
            if not hmac.compare_digest(e["key"], _key_hash(key)):
                raise CatalogError("key", 403)
            self._drop(e["id"])
            log.info("Catalog: %s removed %s (%s)", e["author"], e["name"], e["id"])

    # ------------------------------------------------------------ admin page
    def admin_list(self):
        """Every scenario, newest first, with its map: the squares of each room and what is on them."""
        with self.lock:
            return [dict(self.public(e, layout=False), pid=e["pid"], desc=e["layout"].get("desc", ""),
                         rooms=stagemap.rooms_of(e["layout"]), room_count=len(e["layout"]["rooms"]),
                         marks=stagemap.marks_of(e["layout"]))
                    for e in sorted(self.entries.values(), key=lambda e: -e["published"])]

    def admin_remove(self, cid):
        with self.lock:
            return self._drop(str(cid))

    def backup(self):
        """Every scenario file in one zip (the admin page's Download backup)."""
        buf = io.BytesIO()
        with self.lock, zipfile.ZipFile(buf, "w", zipfile.ZIP_DEFLATED) as z:
            for cid in sorted(self.entries):
                z.write(self._path(cid), f"catalog/{cid}.json")
        return buf.getvalue()


# ---------------------------------------------------------------- HTTP
def setup(app, folder, check_password, player_id):
    """check_password(request), player_id(platform_id) -> player id or None: server.py's own (no import loop)."""
    app["catalog"] = Catalog(folder)
    app["catalog_check"], app["catalog_pid"] = check_password, player_id
    app.router.add_get("/revival/catalog", handle_page)
    app.router.add_post("/revival/catalog/publish", handle_publish)
    app.router.add_post("/revival/catalog/remove", handle_remove)
    app.router.add_get("/revival/catalog/{id:[0-9a-f]{10}}", handle_get)


def _error(e):
    return web.json_response(dict(e.extra, error=e.code), status=e.status)


async def handle_page(request):
    request.app["catalog_check"](request)
    q = request.query
    try:
        page = int(q.get("page", "0") or 0)
    except ValueError:
        page = 0
    return web.json_response(request.app["catalog"].page(q.get("sort", "new"), q.get("q", ""), page))


async def handle_get(request):
    request.app["catalog_check"](request)
    pid = request.app["catalog_pid"](request.query.get("platform_id", "")) or ""
    try:
        return web.json_response(request.app["catalog"].get(request.match_info["id"], pid))
    except CatalogError as e:
        return _error(e)


async def _body(request):
    if (request.content_length or 0) > MAX_BYTES * 2:
        raise CatalogError("bad_layout", 413)
    try:
        body = await request.json()
    except ValueError:
        body = None
    if not isinstance(body, dict):
        raise CatalogError("bad_request")
    return body


async def handle_publish(request):
    request.app["catalog_check"](request)
    try:
        body = await _body(request)
        pid = request.app["catalog_pid"](body.get("platform_id", ""))
        if pid is None:
            raise CatalogError("bad_request")
        entry, key = request.app["catalog"].publish(
            pid, body.get("player"), body.get("layout"),
            str(body.get("id") or ""), str(body.get("key") or ""), body.get("based_on"))
    except CatalogError as e:
        return _error(e)
    out = {"entry": entry}
    if key:
        out["key"] = key
    return web.json_response(out)


async def handle_remove(request):
    request.app["catalog_check"](request)
    try:
        body = await _body(request)
        request.app["catalog"].remove(str(body.get("id") or ""), str(body.get("key") or ""))
    except CatalogError as e:
        return _error(e)
    return web.json_response({"ok": True})
