"""
CRIMESIGHT Revival - the server's admin page and its update on each release.

Only with --admin-password (or CSR_ADMIN_PASSWORD); without it every /revival/admin path answers 404.

- GET  /revival/admin          the page (admin.html): it asks for the admin password and keeps it in the tab.
- GET  /revival/admin/state    rooms, matches, connected players with the release of their launcher, update waiting.
- POST /revival/admin/close    {"room": id}: closes a stuck room (Room.admin_close: no result for a match in it).
- GET  /revival/admin/log      the end of server.log.
- GET  /revival/admin/matches  the last finished matches (match_logs).
- GET  /revival/admin/mods     what players are sharing (stamps and avatars, 3D models, scenarios) and what was removed;
  /revival/admin/mods/img a stamp or avatar picture; POST /revival/admin/mods/remove takes one out and keeps it out
  (that player's launcher offers it again every time: it is refused, also after a restart; saved in db.json);
  POST /revival/admin/mods/allow lets it back in.
- GET  /revival/admin/catalog  the scenario catalog (catalog.py; only on the server started with --catalog); POST
  /revival/admin/catalog/remove {"id"} takes one out (refused when published again, until "Allow again");
  GET /revival/admin/catalog/backup every scenario in one zip.
- POST /revival/admin/disconnect {"pid"}: closes that player's connection (they can come back, as after a drop).
- POST /revival/admin/ai_player {"on": true|false} lets an outside AI (aiplayer.py) take an AI seat, or not (a match it is
  in goes on with the normal AI); {"take_out": true} only takes it out of its room. Off until it is
  turned on; the choice is kept (db.json "ai_player").
- POST /revival/admin/restart  restarts the server (systemd starts it again).
- POST /revival/admin/announce {"text", "minutes"}: a message that scrolls along the top of every player's game until
  it expires (the launcher gets it with /revival/match and hands it to the plugin); an empty text takes it down.
- GET  /revival/admin/match?id=  one match, going on or finished: its log (matchlog) and the squares of its map.
- POST /revival/admin/update   {"release": "1.5.9"}: sent by the release workflow once the release is out. Once
  nobody has a room or a match going (Hub.busy_rooms), the server pulls its checkout (git pull --ff-only, tags
  too) and exits so systemd (Restart=always) starts it again on the new release. New rooms can still open while
  it waits. {"now": true} does it without waiting (the page's "Update now").
Every call but the page needs the X-CSR-Admin header with the admin password (URL-encoded).
"""
import asyncio, hmac, json, logging, os, signal, subprocess, time
from urllib.parse import unquote

from aiohttp import web

import aiplayer, matchlog, modelpack, stagemap

log = logging.getLogger("crimesight.admin")
HERE = os.path.dirname(os.path.abspath(__file__))
PAGE = os.path.join(HERE, "admin.html")
CHECKED_IN = 20              # seconds since a launcher last checked in (every 3 s) for its game to count as open
AI_PLAYER = "Claude"         # the outside AI's name in the rooms
ROLE_NAMES = {1: "Sherlock", 2: "Moriarty", 3: "Irene", 4: "Watson"}
CHAR_NAMES = dict(zip(modelpack.SLOTS + modelpack.RULERS, ("Agatha", "Berkeley", "Catherine", "Dorothy", "Ellery", "Freeman",
                                                           "Traitor", "Sherlock", "Moriarty")))


def setup(app, password):
    app["admin_password"] = password or ""
    app["admin_update"] = None          # {"release", "since", "error"} while an update waits
    app["releases"] = {}                # player id -> release their launcher said at its last sync
    app["checked_in"] = {}              # player id -> when their launcher last asked /revival/match (their game is open)
    app["started"] = time.time()
    # removed from the page: refused when offered again, once it is really gone (not while it waits for a match)
    removed = app["api"].s.db.setdefault("removed_mods", {})
    if any(v.pop("waiting", None) for v in removed.values()):   # a restart ended every match: nothing waits now
        app["api"].s.save()
    blocked = lambda key: key in removed and not removed[key].get("waiting")      # noqa: E731
    for k in ("room", "models", "stages"):
        app[k].blocked = blocked
    if "catalog" in app:
        app["catalog"].blocked = lambda fingerprint: f"catalog:{fingerprint}" in removed
        app.router.add_get("/revival/admin/catalog", handle_catalog)
        app.router.add_post("/revival/admin/catalog/remove", handle_catalog_remove)
        app.router.add_get("/revival/admin/catalog/backup", handle_catalog_backup)
    if app["admin_password"] and app["api"].s.db.get("ai_player") and app["hub"].ai_player is None:
        app["hub"].ai_player = _new_ai_player(app)        # left on: it starts with the server
    app["hub"].on_ended = lambda: _apply_removals(app)
    app.router.add_post("/revival/admin/announce", handle_announce)
    app.router.add_get("/revival/admin", handle_page)
    app.router.add_get("/revival/admin/state", handle_state)
    app.router.add_post("/revival/admin/close", handle_close)
    app.router.add_post("/revival/admin/update", handle_update)
    app.router.add_get("/revival/admin/log", handle_log)
    app.router.add_get("/revival/admin/matches", handle_matches)
    app.router.add_get("/revival/admin/match", handle_match)
    app.router.add_get("/revival/admin/mods", handle_mods)
    app.router.add_get("/revival/admin/mods/img", handle_mod_img)
    app.router.add_post("/revival/admin/mods/remove", handle_mod_remove)
    app.router.add_post("/revival/admin/mods/allow", handle_mod_allow)
    app.router.add_post("/revival/admin/disconnect", handle_disconnect)
    app.router.add_post("/revival/admin/ai_player", handle_ai_player)
    app.router.add_post("/revival/admin/restart", handle_restart)


def same_password(header, pw):
    """Whether the password in a header (URL-encoded: a header can't carry every letter) is that one."""
    return hmac.compare_digest(unquote(header).encode("utf-8", "replace"), pw.encode("utf-8", "replace"))


def _allowed(request):
    pw = request.app.get("admin_password") or ""
    if not pw:
        raise web.HTTPNotFound()
    if not same_password(request.headers.get("X-CSR-Admin", ""), pw):
        raise web.HTTPForbidden(text=json.dumps({"error": "password"}), content_type="application/json")


async def handle_page(request):
    if not request.app.get("admin_password"):
        raise web.HTTPNotFound()
    return web.FileResponse(PAGE, headers={"Cache-Control": "no-store"})


def _going(room):
    """Whether the room has a match to look at (in the lobby, the log is the last match's)."""
    return room.mlog is not None and room.phase != "lobby"


def _room(room, now, hub=None):
    members = []
    for pid, m in room.members.items():
        bot = bool(m.get("bot"))
        s = room.sessions.get(pid)
        members.append({"name": m.get("name") or pid, "role": ROLE_NAMES.get(m.get("role"), "?") if room.phase != "lobby" else "",
                        "bot": bot, "here": bot or (s is not None and not s.ws.closed)})
    st = room.settings
    return {"id": room.id, "match": room.match_id if _going(room) else None, "phase": room.phase,
            "private": bool(st.get("private")), "async": room.is_async,
            "turn": room.turn, "max_turn": st.get("max_turn"), "stage": room.current_stage or st.get("stage") or "Random",
            "age": int(now - room.created), "idle": int(now - room.async_since) if room.is_async else None,
            "watchers": len(room.watchers), "members": members, "recorded": room.recorded,
            # async match: whose orders or accusation it waits for, and the seconds before the deadline ends it
            "waiting_for": [room.members[p].get("name") or p for p in room.seated() if room.owes(p)]
            if room.is_async else [],
            "deadline": hub.async_left(room) if hub is not None and room.is_async
            and room.phase not in ("lobby", "starting", "ended") and not room.recorded else None}


async def handle_state(request):
    _allowed(request)
    hub, now = request.app["hub"], time.time()
    names = request.app["api"].s
    # a game only connects when it goes to the rooms: in the menus before that, only its launcher is heard from
    players = {pid: {"pid": pid, "name": names.user(pid).get("name") or pid, "room": "", "watching": False,
                     "release": request.app["releases"].get(pid, "?"), "connected": False}
               for pid, at in request.app["checked_in"].items() if now - at < CHECKED_IN}
    for s in hub.sessions:
        if not s.player_id or s.ws.closed:
            continue
        players[s.player_id] = {"pid": s.player_id,
                                "name": s.name or names.user(s.player_id).get("name") or s.player_id,
                                "release": request.app["releases"].get(s.player_id, "?"),
                                "room": s.room.id if s.room else (s.watching.id if s.watching else ""),
                                "watching": s.watching is not None, "connected": True}
    up = request.app["admin_update"]
    return web.json_response({
        "release": request.app["release"], "uptime": int(now - request.app["started"]),
        "catalog": "catalog" in request.app,
        "announcement": announcement(request.app),
        "ai_player": None if hub.ai_player is None else
        {"name": hub.ai_player.name, "room": hub.ai_player.room.id if hub.ai_player.room else ""},
        "update": None if up is None else dict(up, waiting=[r.id for r in hub.busy_rooms()]),
        "players": sorted(players.values(), key=lambda p: p["name"].lower()),
        "rooms": [_room(r, now, hub) for r in sorted(hub.rooms.values(), key=lambda r: r.created)]})


async def handle_close(request):
    _allowed(request)
    body = await request.json()
    room = request.app["hub"].rooms.get(str(body.get("room", "")))
    if room is None:
        return web.json_response({"error": "no_room"}, status=404)
    await room.admin_close()
    return web.json_response({"ok": True})


def _data_dir(app):
    return os.path.dirname(os.path.abspath(app["api"].s.path))


async def handle_log(request):
    """The last lines of server.log (at most 300 KB read)."""
    _allowed(request)
    path = os.path.join(_data_dir(request.app), "server.log")
    n = max(50, min(2000, int(request.query.get("lines", "400") or 400)))
    try:
        with open(path, "rb") as f:
            start = max(0, f.seek(0, os.SEEK_END) - 300 * 1024)
            f.seek(start)
            lines = f.read().decode("utf-8", "replace").splitlines()[1 if start else 0:][-n:]     # (a cut first line)
    except OSError:
        lines = []
    return web.json_response({"lines": lines})


def _recent_matches(data_dir, n=30):
    """The last n finished matches, newest first, from the newest monthly files."""
    d = os.path.join(data_dir, "match_logs")
    try:
        names = sorted((x for x in os.listdir(d) if x.endswith(".jsonl")), reverse=True)[:2]
    except OSError:
        return []
    out = []
    for name in names:
        try:
            with open(os.path.join(d, name), encoding="utf-8") as f:
                lines = f.readlines()
        except OSError:
            continue
        for line in reversed(lines):
            try:
                r = json.loads(line)
            except ValueError:
                continue
            out.append({"id": r.get("match_id"), "date": r.get("date"), "ended": r.get("ended"),
                        "stage": r.get("stage"), "turns": r.get("turn_count"), "max_turn": r.get("max_turn"),
                        "winner": r.get("winner"), "end": r.get("end"), "how": _how(r),
                        "players": [{"name": p.get("name"), "role": p.get("role"), "bot": p.get("bot"),
                                     "difficulty": p.get("difficulty")} for p in r.get("players") or []]})
            if len(out) >= n:
                return out
    return out


def _how(r):
    """How a logged match ended, in a sentence, by the players' names (matchlog: end, kill, accusations, the Assail
    order, forfeit)."""
    players = r.get("players") or []

    def who(pid):
        return next((p.get("name") for p in players if p.get("id") == pid and p.get("name")), "A player")
    moriarty = next((p.get("name") for p in players if p.get("role") == "criminal" and p.get("name")), "Moriarty")

    end = r.get("end")
    if end == "kill":
        return f"{moriarty} killed the target" + (" with the Assail order" if (r.get("kill") or {}).get("assault") else "")
    if end == "deduction":
        acc = r.get("accusations") or []
        if acc:
            def said(a):
                k = a.get("accused")
                if not isinstance(k, int) or k < 0:      # -1: the time ran out with nobody chosen
                    return "accused nobody"
                return "accused the villain" if k == r.get("killer") else "accused the wrong character"
            return "; ".join(f"{who(a.get('player'))} {said(a)}" for a in acc)
        if any(t.get("assault") for t in r.get("turns") or []):
            return f"{moriarty}'s Assail order failed: the villain was arrested"
        return "The villain was found out and arrested"
    if end == "abandon":
        f = r.get("forfeit")
        if not f:
            return "Won by forfeit: a player quit"
        why = str(f.get("why") or "quit")       # as the server log words it, in the present: said in the past here
        for now, then in (("surrenders", "surrendered"), ("leaves", "left"), ("has not sent", "didn't send")):
            if why.startswith(now):
                why = then + why[len(now):]
        return f"Won by forfeit: {who(f.get('player'))} {why}"
    return {"expired": "Deadline passed, no result", "closed": "Closed from this page, no result"}.get(end, end or "")


async def handle_matches(request):
    _allowed(request)
    got = await asyncio.get_running_loop().run_in_executor(None, _recent_matches, _data_dir(request.app))
    return web.json_response({"matches": got})


def _squares(rec):
    """The squares of a match's map, {square: room}. Empty for matches on a custom scenario from before the log had its
    rooms: they have no map."""
    if rec.get("stage") in stagemap.SQUARES:
        return stagemap.SQUARES[rec["stage"]]
    ids = {str(p[1]): p[2] for t in rec.get("turns") or [] for p in t.get("pawns") or []}
    ids.update(rec.get("room_ids") or {})
    out = {}
    for n, squares in enumerate(rec.get("rooms") or []):
        room = next((ids[str(q)] for q in squares if str(q) in ids), f"r{n}")      # one the game hasn't named yet
        out.update((str(q), room) for q in squares)
    return out


def _saved_match(data_dir, match_id):
    return next((r for r in reversed(matchlog.read_all(data_dir)) if r.get("match_id") == match_id), None)


async def handle_match(request):
    _allowed(request)
    mid = request.query.get("id", "")
    room = next((r for r in request.app["hub"].rooms.values() if mid and _going(r) and r.match_id == mid), None)
    rec = room.mlog.rec if room is not None else await asyncio.get_running_loop().run_in_executor(
        None, _saved_match, _data_dir(request.app), mid)
    if rec is None:
        return web.json_response({"error": "gone"}, status=404)
    live = room is not None and not room.recorded and room.phase != "ended"
    return web.json_response({"match": {k: v for k, v in rec.items() if k not in ("tries", "rooms", "room_ids")},
                              "squares": _squares(rec),
                              "how": _how(rec), "live": live, "phase": room.phase if live else None,
                              "ordering": live and room.taking_orders})


def _mod_offers(app):
    """Every stamps/avatars offer: [(id, entry, accepted)], also the versions only a locked room still uses."""
    live = app["room"].offers()
    seen = {k for k, _, _ in live}
    return live + list({off["oid"]: (off["oid"], off, True) for _, h in app["hub"].mod_locks.held() for off in h.mods
                        if off["oid"] not in seen and off["mods"]}.values())


def _model_offers(app):
    """The same with the 3D models."""
    mr = app["models"]
    with mr.lock:
        live = [(k, e, acc) for acc, entries in ((False, mr.pending), (True, mr.accepted)) for k, e in entries.items()]
    seen = {k for k, _, _ in live}
    return live + list({off["oid"]: (off["oid"], off, True) for _, h in app["hub"].mod_locks.held() for off in h.models
                        if off["oid"] not in seen}.values())


def _stage_offers(app):
    """Every player's scenarios: [(player id, their name, [scenario])], also the versions only a locked room uses."""
    with app["stages"].lock:
        out = {pid: (off["player"], list(off["stages"].values())) for pid, off in app["stages"].offers.items()}
    for pid, h in app["hub"].mod_locks.held():
        if h.stages:
            _, got = out.setdefault(pid, (h.stages["player"], []))
            have = {(s["id"], s["hash"]) for s in got}
            got += [s for s in h.stages["stages"].values() if (s["id"], s["hash"]) not in have]
    return [(pid, player, got) for pid, (player, got) in out.items() if got]


def _names(slots):
    return sorted(CHAR_NAMES.get(s, s) for s in slots)


async def handle_mods(request):
    """What the players share now, by player, and what was removed (it stays out)."""
    _allowed(request)
    app = request.app
    mods = [{"oid": oid, "player": e["player"], "pid": e["pid"], "accepted": acc,
             "mods": [{"uid": m["uid"], "name": m["name"], "author": m.get("author", ""),
                       "stamps": len(m["stamps"]), "avatars": len(m["avatars"])} for m in e["mods"]]}
            for oid, e, acc in _mod_offers(app)]
    models = [{"oid": oid, "player": e["player"], "pid": e["pid"], "accepted": acc,
               "chars": sorted(c.get("name") or k for k, c in e["ms"].get("chars", {}).items()),
               "swaps": _names(e["ms"].get("swaps", {})), "anims": _names(e["ms"].get("anims", {}))}
              for oid, e, acc in _model_offers(app)]
    stages = [{"pid": pid, "player": player,
               "stages": [{"id": s["id"], "name": s["name"], "hash": s["hash"]} for s in got]}
              for pid, player, got in _stage_offers(app)]
    removed = [dict(v, key=k) for k, v in sorted(app["api"].s.db.get("removed_mods", {}).items(),
                                                 key=lambda kv: -kv[1].get("when", 0))]
    return web.json_response({"mods": mods, "models": models, "stages": stages, "removed": removed})


async def handle_mod_img(request):
    """One stamp or avatar picture of a shared mod: ?oid=&uid=&kind=stamps|avatars&n=0."""
    _allowed(request)
    q = request.query
    for oid, e, _ in _mod_offers(request.app):
        if oid != q.get("oid"):
            continue
        for m in e["mods"]:
            if m["uid"] == q.get("uid") and q.get("kind") in ("stamps", "avatars"):
                items = m[q["kind"]]
                try:
                    return web.Response(body=items[int(q.get("n", "0"))]["png"], content_type="image/png")
                except (ValueError, IndexError, KeyError):
                    break
    raise web.HTTPNotFound()


def _in_match(app, pid):
    """Whether this player has a seat in a match that isn't over: the others there use what they share (stamps on the
    wheel, characters, the scenario being played), so it isn't taken away until it ends (as when a player leaves,
    server._mods_kept)."""
    return any(pid in r.members and not r.members[pid].get("bot") and not r.recorded
               and r.phase not in ("lobby", "ended") for r in app["hub"].rooms.values())


def _take_out(app, item):
    """Takes one removed thing out of every room now (if it is still there)."""
    kind, pid = item["kind"], item["pid"]
    app["hub"].mod_locks.take_out(item)
    if kind == "mod":
        for oid, e, _ in app["room"].offers():
            if e["pid"] == pid and item["uid"] in e["uids"]:
                app["room"].remove_mod(oid, item["uid"])
    elif kind == "models":
        mr = app["models"]
        with mr.lock:
            there = item["oid"] in mr.pending or item["oid"] in mr.accepted
        if there:
            mr.drop_players({pid})
    elif kind == "stage":
        with app["stages"].lock:
            st = (app["stages"].offers.get(pid) or {}).get("stages", {}).get(item["id"])
        if st and st["hash"] == item["hash"]:
            app["stages"].remove_stage(pid, item["id"])


def _apply_removals(app):
    """The removals waiting for a match: the ones whose player has no seat in a match going any more are done."""
    removed = app["api"].s.db.get("removed_mods", {})
    done = [v for v in removed.values() if v.get("waiting") and not _in_match(app, v["pid"])]
    for v in done:
        try:
            _take_out(app, v)
        except Exception:  # noqa: BLE001
            log.exception("Could not remove %s", v.get("what"))
        v.pop("waiting", None)
        log.info("Admin page: %s (from %s) removed, its match is over", v.get("what"), v.get("player"))
    if done:
        app["api"].s.save()


async def handle_mod_remove(request):
    """{"kind": "mod", "oid", "uid"} one stamps/avatars mod; {"kind": "models", "oid"} a player's 3D models;
    {"kind": "stage", "pid", "id", "hash"} one scenario. It goes from every room now, or, if a match that isn't
    over uses it, once that match ends; from then on it is refused when that player offers it again (until "Allow again")."""
    _allowed(request)
    app, body = request.app, await request.json()
    kind = body.get("kind")
    if kind == "mod":
        oid, uid = str(body.get("oid", "")), str(body.get("uid", ""))
        found = [(e, m) for k, e, _ in _mod_offers(app) if k == oid for m in e["mods"] if m["uid"] == uid]
        if not found:
            return web.json_response({"error": "gone"}, status=404)
        e, m = found[0]
        key, item = f"mod:{e['pid']}:{uid}", {"kind": kind, "pid": e["pid"], "uid": uid,
                                             "what": f"Stamps/avatars: {m['name']}", "player": e["player"]}
    elif kind == "models":
        oid = str(body.get("oid", ""))
        e = next((e for k, e, _ in _model_offers(app) if k == oid), None)
        if e is None:
            return web.json_response({"error": "gone"}, status=404)
        names = ", ".join(sorted(c.get("name") or k for k, c in e["ms"].get("chars", {}).items())) or "models"
        key, item = f"models:{e['pid']}:{oid}", {"kind": kind, "pid": e["pid"], "oid": oid,
                                                 "what": f"3D models: {names}", "player": e["player"]}
    elif kind == "stage":
        pid, sid = str(body.get("pid", "")), str(body.get("id", ""))
        player, st = next(((player, s) for p, player, got in _stage_offers(app) if p == pid for s in got
                           if s["id"] == sid and s["hash"] == body.get("hash", s["hash"])), ("", None))
        if st is None:
            return web.json_response({"error": "gone"}, status=404)
        key, item = f"stage:{pid}:{sid}:{st['hash']}", {"kind": kind, "pid": pid, "id": sid, "hash": st["hash"],
                                                        "what": f"Scenario: {st['name']}", "player": player}
    else:
        return web.json_response({"error": "kind"}, status=400)
    item["when"] = int(time.time())
    waiting = _in_match(app, item["pid"])
    if waiting:
        item["waiting"] = True
    else:
        _take_out(app, item)
    app["api"].s.db.setdefault("removed_mods", {})[key] = item
    app["api"].s.save()
    log.info("Admin page: removing %s from %s%s", item["what"], item["player"],
             " once their match is over" if waiting else "")
    return web.json_response({"ok": True, "waiting": waiting})


async def handle_mod_allow(request):
    """{"key"}: something removed may be shared again (the player's launcher offers it the next time)."""
    _allowed(request)
    key = str((await request.json()).get("key", ""))
    if request.app["api"].s.db.get("removed_mods", {}).pop(key, None) is not None:
        request.app["api"].s.save()
    return web.json_response({"ok": True})


async def handle_catalog(request):
    """The scenario catalog (only on the server that keeps it), newest first."""
    _allowed(request)
    return web.json_response({"entries": request.app["catalog"].admin_list()})


async def handle_catalog_remove(request):
    """{"id"}: takes a scenario out of the catalog. Copies players already got stay theirs; the same layout is refused
    when anyone publishes it again (until "Allow again")."""
    _allowed(request)
    e = request.app["catalog"].admin_remove(str((await request.json()).get("id", "")))
    if e is None:
        return web.json_response({"error": "gone"}, status=404)
    request.app["api"].s.db.setdefault("removed_mods", {})[f"catalog:{e['hash']}"] = {
        "kind": "catalog", "pid": e["pid"], "what": f"Catalog scenario: {e['name']}", "player": e["author"],
        "when": int(time.time())}
    request.app["api"].s.save()
    log.info("Admin page: %s (by %s) taken out of the catalog", e["name"], e["author"])
    return web.json_response({"ok": True})


async def handle_catalog_backup(request):
    """Every catalog scenario in one zip, to keep somewhere safe (they are the only thing players made that the server
    can't get back)."""
    _allowed(request)
    data = await asyncio.get_running_loop().run_in_executor(None, request.app["catalog"].backup)
    name = time.strftime("csr-catalog-%Y%m%d-%H%M.zip", time.gmtime())
    return web.Response(body=data, content_type="application/zip",
                        headers={"Content-Disposition": f'attachment; filename="{name}"'})


async def handle_disconnect(request):
    """{"pid"}: closes that player's connections. Their game shows the connection was lost; a match keeps their seat
    as after any drop (rejoin)."""
    _allowed(request)
    pid = str((await request.json()).get("pid", ""))
    found = [s for s in list(request.app["hub"].sessions) if s.player_id == pid and not s.ws.closed]
    for s in found:
        await s.ws.close()
    log.info("Admin page: disconnected %s (%d connection(s))", pid, len(found))
    return web.json_response({"ok": True, "closed": len(found)})


def _new_ai_player(app):
    return aiplayer.AiPlayer(app["hub"], _data_dir(app), AI_PLAYER)


async def handle_ai_player(request):
    _allowed(request)
    hub, store, body = request.app["hub"], request.app["api"].s, await request.json()
    player = hub.ai_player
    if body.get("take_out"):
        if player is not None:
            await player.take_out()
    elif body.get("on") and player is None:
        hub.ai_player = _new_ai_player(request.app)
        hub.ai_player.start()
        store.db["ai_player"] = True
        store.save()
        log.info("Admin page: AI player on")
    elif not body.get("on") and player is not None:
        await player.turn_off()
        hub.ai_player = None
        store.db.pop("ai_player", None)
        store.save()
        log.info("Admin page: AI player off")
    return web.json_response({"ok": True})


async def handle_restart(request):
    _allowed(request)
    log.warning("Restart asked from the admin page, rooms going: %s",
                [r.id for r in request.app["hub"].busy_rooms()])
    asyncio.get_running_loop().call_later(0.5, _restart, request.app)
    return web.json_response({"ok": True})


ANNOUNCE_MAX = 300           # characters
ANNOUNCE_MAX_MINUTES = 7 * 24 * 60


def announcement(app):
    """The live announcement for the players ({"id", "text", "left": seconds}) or None (none, or it expired)."""
    a = app["api"].s.db.get("announcement")
    if not a:
        return None
    left = int(a["until"] - time.time())
    return {"id": a["id"], "text": a["text"], "left": left} if left > 0 else None


async def handle_announce(request):
    _allowed(request)
    body = await request.json()
    db = request.app["api"].s.db
    text = " ".join(str(body.get("text", "")).split())[:ANNOUNCE_MAX]      # one line
    if not text:
        db.pop("announcement", None)
        log.info("Admin page: announcement taken down")
    else:
        try:
            minutes = max(1, min(ANNOUNCE_MAX_MINUTES, int(body.get("minutes", 60))))
        except (TypeError, ValueError):
            return web.json_response({"error": "minutes"}, status=400)
        now = time.time()
        db["announcement"] = {"id": f"{int(now)}", "text": text, "until": now + minutes * 60}
        log.info("Admin page: announcement for %d min: %s", minutes, text)
    request.app["api"].s.save()
    return web.json_response({"ok": True, "announcement": announcement(request.app)})


def _git(*args):
    r = subprocess.run(["git", *args], cwd=HERE, capture_output=True, text=True, timeout=120)
    if r.returncode:
        raise RuntimeError(f"git {' '.join(args)}: {(r.stderr or r.stdout).strip()}")
    return r.stdout.strip()


def _pull():
    """Brings the checkout up to origin/main (fast-forward only) with its tags. Returns the checkout's release."""
    _git("fetch", "--tags", "--force", "origin")
    _git("pull", "--ff-only", "origin", "main")
    tag = _git("describe", "--tags", "--abbrev=0", "--match", "v*")
    return tag[1:] if tag.startswith("v") else tag


async def handle_update(request):
    _allowed(request)
    app = request.app
    body = await request.json()
    hub = app["hub"]
    if body.get("now"):
        if app["admin_update"] is None:
            return web.json_response({"error": "no_update"}, status=409)
        log.warning("Update asked now from the admin page, rooms going: %s", [r.id for r in hub.busy_rooms()])
        asyncio.ensure_future(_apply(app))
        return web.json_response({"ok": True})
    release = str(body.get("release", "")).strip()
    if not release or release == app["release"]:
        return web.json_response({"ok": True, "already": True})
    app["admin_update"] = {"release": release, "since": int(time.time()), "error": None}
    log.info("Release %s is out: updating once no room is going", release)
    hub.on_idle = lambda: asyncio.ensure_future(_apply(app))
    hub.idle_check()
    return web.json_response({"ok": True, "waiting": [r.id for r in hub.busy_rooms()]})


async def _apply(app):
    """Pulls the release (only now, so the running server never mixes old and new files) and restarts on it."""
    up = app["admin_update"]
    if up is None or up.get("applying"):
        return
    up["applying"] = True
    app["hub"].on_idle = None
    try:
        got = await asyncio.get_running_loop().run_in_executor(None, _pull)
    except (RuntimeError, OSError, subprocess.SubprocessError) as e:
        log.error("Update to %s failed: %s", up["release"], e)
        up.update(applying=False, error=str(e))
        return
    if got != up["release"]:
        log.error("Update to %s: the checkout is on %s after pulling; not restarting", up["release"], got)
        up.update(applying=False, error=f"the checkout is on {got} after pulling")
        return
    _restart(app)


def _restart(app):
    """Stops the server the way systemd does (SIGTERM: aiohttp shuts down cleanly); systemd (Restart=always) starts it
    again on the code just pulled, and it reads the new release then."""
    app["hub"].on_idle = None
    log.info("Restarting%s", f" for release {app['admin_update']['release']}" if app["admin_update"] else "")
    app["api"].s.save()
    if hasattr(signal, "SIGTERM") and os.name != "nt":
        os.kill(os.getpid(), signal.SIGTERM)
    else:
        os._exit(0)
