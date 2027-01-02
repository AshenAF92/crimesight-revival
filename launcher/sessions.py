"""
Launcher game sessions (used by the web interface and the simple one).

ctx has to offer:
  ctx.log(text)             message for the log
  ctx.set_address(text)     address to give to friends ("" to clear it)
  ctx.cancelled()           True if the player pressed "End session"
and may have (_tell):
  ctx.mods_locked(why)      your mod changes wait now: "room" (you're in one with other people), "match" or ""
                            (they don't)
  ctx.mods_waiting()        you have changed a mod while they wait
"""
import hashlib, json, logging, threading, time

import core
import discordrpc
import upnp
from i18n import t
import modelpack, modpack  # (server/)

log = logging.getLogger("crimesight")


def _mods(ctx, game_dir, rs):
    """Puts exactly those mods in the game (the files are only rewritten if something changes)."""
    try:
        if core.install_mods(game_dir, rs) and not rs["hash"]:
            ctx.log(t("mods_removed"))
    except Exception as e:  # noqa: BLE001
        if rs["hash"]:
            raise ValueError(t("mods_failed", err=e))
        ctx.log(t("mods_failed", err=e))


def _play(ctx, game_dir, url, steam_id, rs=None, watch=None, server=None):
    if core.game_running():
        # with the game open its files can't be prepared (and it wouldn't connect to this session)
        raise ValueError(t("err_game_open"))
    core.unlock_game_files(game_dir)
    if rs is not None:
        _mods(ctx, game_dir, rs)
        if not core.live_mode(game_dir):
            ctx.log(t("mods_off_bep"))
    try:
        core.update_plugin(game_dir)
    except (OSError, ValueError):
        pass
    try:
        core.install_cursor(game_dir)
    except OSError as e:
        log.warning("Could not copy the cursor: %s", e)
    try:
        core.install_music(game_dir)
    except Exception:  # noqa: BLE001 - the match matters more than the music
        log.exception("Could not prepare the music")
    try:
        core.install_models(game_dir)
    except OSError as e:
        log.warning("Could not save the models: %s", e)
    core.set_rejoin(game_dir, None)        # a kept match only counts on its own server: this session's watcher
                                           # (_rejoin_watcher) writes it again if this server keeps one
    core.set_player(game_dir, steam_id)
    core.set_server_features(game_dir, server)     # what the server allows (async matches): only when joining one
    core.point_game_to(game_dir, url)
    opens = core.opens_it(game_dir)
    if opens:
        ctx.log(t("opening"))
        core.launch_game()
    else:
        opt = core.LINUX_LAUNCH_OPTION.split(" %")[0]
        for line in t("open_it_yourself", path=core.game_exe_path() or game_dir, opt=opt).split("\n"):
            ctx.log(line)
    stop = threading.Event()
    watcher = None
    if watch:
        def loop():
            while not stop.wait(3):
                try:
                    watch()
                except Exception:  # noqa: BLE001
                    log.exception("Failed watching the mods")
        watcher = threading.Thread(target=loop, daemon=True)
        watcher.start()
    try:
        core.wait_game(ctx.log, 180 if opens else float("inf"), stop_flag=ctx.cancelled, game_dir=game_dir)
    finally:
        stop.set()
        if watcher is not None:
            watcher.join(10)                   # a tick in progress would set the Discord Rich Presence again
        discordrpc.PRESENCE.clear()            # the game is closed: no status


def _tell(ctx, what, *args):
    """Something only the launcher's window shows."""
    fn = getattr(ctx, what, None)
    if fn is not None:
        fn(*args)


def _new_characters():
    """The new characters you add in the launcher while the session lasts: each call returns the ones added since the
    last (they start unticked in the Character Selection, as when no room is open: core.save_character)."""
    seen = {c["id"] for c in core.characters()}

    def fresh():
        ids = {c["id"] for c in core.characters()}
        new = ids - seen
        seen.update(ids)
        return new
    return fresh


def _own_choice(disabled):
    """What is kept of a room's Character Selection for the next one: the originals and your new characters. The other
    players' start unticked in each room anyway."""
    mine = {c["id"] for c in core.characters()}
    return [x for x in disabled if x.startswith("orig:") or x in mine]


SHARED = ("stamps", "avatars", "models", "anims", "chars", "stages")


def _log_shared(ctx, cur, info):
    """One line for everything you brought to the room you go into, and one for each other player's once your game has
    it. Again if it changes. cur["told"]: (the room, {(player, yours): fingerprint})."""
    room, players = (info.get("shared") or {}).get("room"), (info.get("shared") or {}).get("players") or []
    if cur.setdefault("told", (None, {}))[0] != room:
        cur["told"] = room, {}
    told = cur["told"][1]
    ready = (info.get("mods") or {}).get("hash", "") == cur["mods"]["hash"] and \
        (info.get("models") or {}).get("hash", "") == cur["models"].get("hash", "") and \
        (info.get("stages") or {}).get("hash", "") == (cur.get("stages") or "")
    for p in players:
        who = p["name"], p["own"]
        if told.get(who) == p["hash"] or not (p["own"] or ready):
            continue
        told[who] = p["hash"]
        what = ", ".join(t("shared_n_" + k, n=p[k]) for k in SHARED if p.get(k))
        ctx.log(t("mods_shared", room=room, what=what) if p["own"] else t("mods_shared_by", player=p["name"], what=what))


def _host_offers_watcher(ctx, cfg, srv):
    """Host and Play solo: your own mod and model changes reach your server (they are its own), and the players' stamps,
    avatars and models are taken as soon as they bring them. Needs hot reload: without it, the games of those already in
    a room couldn't change their lists. Your game gets them like a guest's (_room_watcher): only your room's, once it
    lets them change (server/modlock.py)."""
    gd = cfg["game_dir"]
    state = {"mods": srv.room.rs["hash"], "models": srv.models.base.get("hash", ""), "refused": set()}
    added = _new_characters()

    def check():
        live = core.live_mode(gd)
        if live:
            own = core.my_room_set(cfg)
            if own["hash"] != state["mods"]:
                state["mods"] = own["hash"]
                srv.room.set_base(own["mods"])
                _tell(ctx, "mods_waiting")
        new = added()
        if new:
            srv.models.turn_off(new)            # before it reaches the room: never ticked, even for a moment
        if live:
            own = core.my_model_set()
            if own["hash"] != state["models"]:
                state["models"] = own["hash"]
                srv.models.set_base(core.session_models(own))
                _tell(ctx, "mods_waiting")
        for room in (srv.room, srv.models):
            for off in room.pending_list():      # answered offers leave the list: offered again, asked again
                if not live:
                    if off["player"] not in state["refused"]:        # once, whatever they bring
                        state["refused"].add(off["player"])
                        ctx.log(t("mods_offer_need_live", player=off["player"]))
                    room.answer(off["id"], False)
                    continue
                room.answer(off["id"], True)
    return check


def _loaded(cur, gd):
    """What your game has now, for the server (core.server_info's loaded)."""
    return cur["mods"]["hash"], cur["models"].get("hash", ""), core.live_mode(gd)


def _room_watcher(ctx, cfg, url, password, cur, steam_id):
    """On a server's rooms (as a guest, the host or alone): when the mods you see change (you go into a room or leave
    it, someone comes in, is about to or goes, you change yours and the room isn't locked), they are downloaded and
    applied live. Each check also tells the server what your game has: a room waits for its players to have a
    newcomer's before they come in (server._join_ready), and says whether your changes wait. cur: what the game has now
    (shared with _join_check); cur["info"]: the server's answer and cur["new"]: the bytes that were new here, for
    _room_models_watcher."""
    gd = cfg["game_dir"]
    state = {"locked": "", "stages": None}

    def check():
        info = cur["info"] = core.server_info(url, steam_id=steam_id, loaded=_loaded(cur, gd))
        if info.get("locked", "") != state["locked"]:
            state["locked"] = info.get("locked", "")
            _tell(ctx, "mods_locked", state["locked"])
        if cur["busy"]:
            return
        _log_shared(ctx, cur, info)
        if time.time() < cur["hold"]:
            if not info.get("in_room"):              # just let in: the server doesn't see you in the room yet
                return
            cur["hold"] = 0.0
        stages = (info.get("stages") or {}).get("hash", "")
        if stages != state["stages"]:                # _stages gets them right after
            state["stages"] = stages
            if _new_stages(cur, info) and core.live_mode(gd):
                cur["new"] = cur.get("new", 0) + 1
        h = (info.get("mods") or {}).get("hash", "")
        if h == cur["mods"]["hash"]:
            return
        if not core.live_mode(gd):
            return
        if h:
            new = core.download_mods(url, password, h, steam_id=steam_id)
            cur["new"] = cur.get("new", 0) + _new_images(new, cur["mods"], core.my_room_set(cfg))
        else:
            new = modpack.room_set([])
        cur["mods"] = new
        core.write_live(new, gd)
        cur["updated"] = True
        core.server_info(url, steam_id=steam_id, loaded=_loaded(cur, gd))     # someone may be waiting to come in
    return check


JOIN_WAIT = 60      # seconds a join waits for the room's players to load your mods (then it goes ahead anyway)


def _join_check(ctx, cfg, url, password, steam_id, cur, stages_apply):
    """The game asks before joining a room, whichever way (JoinMods in the plugin). If that room has stamps,
    avatars, 3D models or custom stages this PC doesn't have, the question shows in the game; with Yes they are
    downloaded and put on live. Then, the room's players get yours (wait_room) and the game joins: with nothing to
    wait for, at once. Runs on its own thread (the game waits for it) until stop is set; returns the stop event.
    stages_apply: _stages' check.apply."""
    gd = cfg["game_dir"]
    stop = threading.Event()

    def wait_room(rid, room):
        """The room's players get your stamps, avatars and models before your game joins (their launchers load them
        while the server counts you as joining): until the server says they all have them (server._join_ready), or
        JOIN_WAIT goes by. True to join, False if the game gave up joining."""
        end, shown = time.time() + JOIN_WAIT, False
        while True:
            try:
                ready = core.server_info(url, steam_id=steam_id, room=room, join=True).get("ready", True)
            except ValueError:
                return True                                # the server doesn't answer: the join tells
            if ready:
                return True
            if time.time() > end:
                log.warning("Room %s: its players didn't get your mods in %d s: joining anyway", room, JOIN_WAIT)
                return True
            if not shown:
                core.join_reply(gd, rid, "wait", t("join_wait_title"), t("join_wait_room"))
                shown = True
            if stop.wait(1) or core.join_request(gd) is None:
                return False

    def answer(req):
        rid, room = req["id"], str(req["room"])
        go = (lambda: True) if req.get("watch") else (lambda: wait_room(rid, room))   # a spectator brings nothing
        info = core.server_info(url, steam_id=steam_id, room=room)
        mods, models, stages = info.get("mods") or {}, info.get("models") or {}, info.get("stages") or {}
        if mods.get("hash", "") == cur["mods"]["hash"] and models.get("hash", "") == cur["models"].get("hash", "") \
                and stages.get("hash", "") == cur["stages"]:
            if go():
                core.join_reply(gd, rid, "go")
            return
        ms = core.room_model_list(url, password, models["hash"], steam_id, room) if models.get("hash") else None
        missing = sum(ms["files"][s]["size"] for s in core.models_missing(ms)) if ms else 0
        have = {m["uid"] for m in cur["mods"].get("mods", [])}
        lines = ["· %s — %s" % (m["name"], t("mods_count", stamps=m["stamps"], avatars=m["avatars"]))
                 for m in mods.get("mods") or [] if m["uid"] not in have]
        if models.get("hash", "") != cur["models"].get("hash", "") and missing:
            lines.append("· %s — %s" % (t("models_room_entry"), t("models_room_count", models=models.get("models", 0),
                                                                    anims=models.get("anims", 0), mb=_mb(missing))))
        new_stages = _new_stages(cur, info)
        if new_stages:
            lines.append("· %s — %s" % (t("join_stages_entry"), ", ".join(new_stages)))
        if lines and info.get("seat"):                 # back to a match of yours: you already said yes to its mods
            core.join_reply(gd, rid, "wait", t("mods_confirm_title"), t("join_mods_wait"))
        elif lines:
            core.join_reply(gd, rid, "ask", t("mods_confirm_title"), t("join_mods_text") + "\n\n" + "\n".join(lines),
                            t("mods_confirm_yes"), t("mods_confirm_no"))
            while True:
                if stop.wait(0.3):
                    return
                got = core.join_answer(gd, rid)
                if got is not None:
                    break
                if core.join_request(gd) is None:          # the game gave up on it
                    return
            if not got:
                return
            core.join_reply(gd, rid, "wait", t("mods_confirm_title"), t("join_mods_wait"))
        cur["busy"] = True                                  # the watchers don't put back what you see outside a room
        try:
            size = len(new_stages)                          # (a stage is a few KB: it doesn't change the total)
            if mods.get("hash", "") != cur["mods"]["hash"]:
                new = core.download_mods(url, password, mods["hash"], steam_id=steam_id, room=room) \
                    if mods.get("hash") else modpack.room_set([])
                size += _new_images(new, cur["mods"], core.my_room_set(cfg))
                cur["mods"] = new
                core.write_live(new, gd)
            if models.get("hash", "") == cur["models"].get("hash", ""):
                _downloading(ctx, size)
            else:
                new = _room_models(ctx, url, password, models, steam_id, size, ms)
                cur["models"] = new
                core.room_models = new
                core.install_models(gd)
            if stages.get("hash", "") != cur["stages"]:
                stages_apply(room)
            cur["hold"] = time.time() + JOIN_WAIT + 20       # until the server sees you in the room (_room_watcher)
        finally:
            cur["busy"] = False
        if go():
            core.join_reply(gd, rid, "go")
        else:
            cur["hold"] = 0.0                                # not joining: what you see outside a room comes back

    def run():
        done = None
        while not stop.wait(0.3):
            req = core.join_request(gd)
            if req is None or req["id"] == done:
                continue
            done = req["id"]
            try:
                answer(req)
            except Exception as e:  # noqa: BLE001
                log.exception("Could not check the room's mods")
                core.join_reply(gd, req["id"], "fail", t("mods_confirm_title"), t("join_mods_failed", err=e),
                                no=t("mods_confirm_no"))
    core.join_clear(gd)
    core.join_start(gd)
    threading.Thread(target=run, daemon=True).start()
    return stop


def _stages(ctx, cfg, url, password, steam_id, cur=None):
    """Stage creator stages, like the mods: your active ones go to the server (again whenever you change them), and
    your game gets the ones you see there: outside a room, yours; in a room, its players' ones (the server's too).
    The server is told which ones your game has ready: it only allows playing a custom stage if everyone in the room
    has it. cur: what the game has, shared with _join_check ("stages": the list's key; "stage_have": {id:
    fingerprint}; "stage_own": the ids of yours; "hold"/"busy": the watchers wait). Returns the check that repeats
    during the session; check.apply(room) gets the room the game is about to join ready."""
    gd = cfg["game_dir"]
    cur = cur if cur is not None else {"hold": 0.0, "busy": False}
    cur.setdefault("stages", None)
    cur.setdefault("stage_have", {})
    cur.setdefault("stage_own", set())
    state = {"own": None, "warned": False, "skipped": None}
    player = core.steam_account()[1]

    def offer(live):
        """Your active stages to the server, when they change (none without hot reload: you couldn't play them)."""
        own = core.stage_own(cfg.get("stages_disabled", [])) if live else []
        key = tuple((s["id"], core.stage_hash(s["layout"])) for s in own)
        if key != state["own"] and core.stage_offer(url, password, steam_id, player, own) is not None:
            if state["own"] is not None:
                _tell(ctx, "mods_waiting")
            state["own"], cur["stage_own"] = key, {s["id"] for s in own}

    def apply(room=""):
        """The stages you see (in that room, if given) are put in your game and the server is told."""
        live = core.live_mode(gd)
        key, stages = core.stage_room_fetch(url, password, steam_id, room)
        others = [s for s in stages if s["id"] not in cur["stage_own"]]
        if others and not live and not state["warned"]:
            ctx.log(t("stage_room_need_bep"))
            state["warned"] = True
        have = core.stage_publish(gd, stages) if live else {}
        if not core.stage_report(url, password, steam_id, have, key, live):
            return                                      # the server didn't get it: repeated on the next pass
        broken = sorted(s["name"] for s in stages if s["id"] in cur["stage_own"] and s["id"] not in have)
        if broken and broken != state["skipped"]:       # yours with problems now (e.g. after a game update): left out
            ctx.log(t("stage_skipped", names=", ".join(broken)))
        state["skipped"] = broken
        cur["stages"], cur["stage_have"] = key, have

    def check():
        offer(core.live_mode(gd))
        if time.time() < cur["hold"] or cur["busy"]:
            return
        key = (core.server_info(url, steam_id=steam_id).get("stages") or {}).get("hash", "")
        if key != cur["stages"]:
            apply()
    check.apply = apply
    return check


def _own_stages_back(gd, cfg):
    """After a session: your own stages come back to the game's list (a room's were only for it)."""
    try:
        core.stage_publish(gd, core.stage_own(cfg.get("stages_disabled", [])))
    except Exception:  # noqa: BLE001
        log.exception("Could not restore your stages")


def _host_gone_watcher(ctx, url, steam_id, password=""):
    """In someone else's room: if the host disappears mid-match (closes the launcher, loses
    connection...), their server can no longer record the result. Then it counts as a win for you,
    as long as you have internet (not if you are the one who dropped).
    When a match ends, its result comes to your profile right away (not only when your game closes: by then the
    host may have closed their server)."""
    state = {"match": None, "fails": 0}

    def check():
        try:
            now = core.match_state(url, steam_id) or None
            ended, state["match"], state["fails"] = state["match"] and not now, now, 0
            if ended:
                try:
                    ctx.log(t("record", **core.sync_profile(url, steam_id, password)))
                except ValueError:
                    log.exception("Could not fetch the match result (it will be fetched when the session ends)")
            return
        except ValueError:
            state["fails"] += 1
        if state["match"] and state["fails"] >= 4 and core.internet_ok():
            m, state["match"] = state["match"], None
            pts = core.record_host_left(steam_id, m)
            ctx.log(t("host_left_win", points=pts))
    return check


def _while_kept(ctx, srv, steam_id, play_again):
    """Host / Play solo: your game closed. If it was mid-match, this server keeps your seat (an AI plays for you if
    others are playing; alone, the match waits), so the session doesn't end: the launcher says so and shows
    "Reopen game". It ends when the match stops waiting for you (it ended, the time ran out) or with "End session".
    play_again() opens the game again (the rejoin window shows when you press Play)."""
    offer = getattr(ctx, "offer_reopen", None)
    if offer is None:
        return                                          # an interface without the button: as before
    while not ctx.cancelled():
        kept = None
        for _ in range(8):                              # the server notices the drop a moment after the game closes
            kept = srv.kept(steam_id)
            if kept or ctx.cancelled():
                break
            time.sleep(1)
        if not kept:
            return
        _room, left, covered = kept
        ctx.log(t("kept_host" if covered else "kept_solo", min=max(1, round(left / 60))))
        offer(True)
        try:
            while not ctx.cancelled() and not ctx.reopen_requested():
                if not srv.kept(steam_id):
                    ctx.log(t("kept_over"))
                    return
                time.sleep(1)
        finally:
            offer(False)
        if ctx.cancelled():
            return
        play_again()


def _rejoin_watcher(game_dir, url, steam_id):
    """A match you dropped out of on this server: the plugin asks you whether to go back when you press Play
    (csr_live/rejoin.json). It goes away once you go back, start something else or the match ends."""
    state = {"room": None}

    def check():
        try:
            room = core.kept_match(url, steam_id)
        except ValueError:
            return
        # also when the file is gone: opening the game again (Host / Play solo "Reopen game") clears it
        if room != state["room"] or (room and not core.rejoin_pending(game_dir)):
            core.set_rejoin(game_dir, room)
            state["room"] = room
            log.info("Match kept on the server: %s", room or "none")
    return check


def _announce_watcher(game_dir, url, steam_id):
    """The server's announcement (sent from its admin page): the plugin scrolls it along the top of the screen."""
    state = {"key": ()}          # nothing written yet: the first check also clears one left from an earlier session

    def check():
        try:
            a = core.announcement(url, steam_id)
        except ValueError:
            return
        key = (a["id"], a["text"]) if a else None
        if key != state["key"]:
            core.set_announce(game_dir, a)
            state["key"] = key
            log.info("Server announcement: %s", a["text"] if a else "none")
    return check


def presence_activity(mode, room, since, addresses=(), password="", name=""):
    """Your Discord Rich Presence. mode: "solo", "host" or "join"; room: the server's Room.presence (None: not in a room);
    since: when you entered the room or the match (Discord counts the time from it); addresses: where friends can
    reach the server, best first (never shown: they tell parties apart and go in the join code with the password
    and your name)."""
    act = {"details": t("presence_" + mode), "timestamps": {"start": int(since)}}
    if not room:
        act["state"] = t("presence_menu")
        return act
    if not room.get("playing"):
        act["state"] = t("presence_room")
    elif room.get("async"):
        act["state"] = t("presence_async")
    elif room.get("turn") and room.get("max_turn"):
        act["state"] = t("presence_turn", turn=room["turn"], max=room["max_turn"])
    else:
        act["state"] = t("presence_match")
    cap = int(room.get("capacity") or 0)
    if mode != "solo" and cap > 1:
        players = max(1, min(int(room.get("players") or 1), cap))
        first = addresses[0] if addresses else ""
        act["party"] = {"id": hashlib.sha1(f"{first}/{room.get('id')}".encode()).hexdigest()[:24],
                        "size": [players, cap]}
        # waiting for players: Discord offers "Invite to CRIMESIGHT Revival" in its chats (discordrpc.py)
        secret = discordrpc.join_secret(addresses, room.get("id"), password, name)
        if not room.get("playing") and players < cap and secret:
            act["secrets"] = {"join": secret}
            act["instance"] = False
    return act


def _presence_watcher(cfg, url, steam_id, mode, addresses=(), password=""):
    """Your Discord Rich Presence while the game is open from this session (Mods > Settings > Discord Rich Presence).
    addresses: where friends can reach the server, best first (none for Play solo)."""
    state = {"key": None, "since": time.time()}
    name = core.steam_account()[1]

    def check():
        if not cfg.get("discord_presence", True):
            discordrpc.PRESENCE.clear()
            return
        try:
            room = core.room_presence(url, steam_id)
        except ValueError:
            return
        key = (room or {}).get("id"), (room or {}).get("playing")
        if key != state["key"]:
            state["key"], state["since"] = key, time.time()
        discordrpc.PRESENCE.set(presence_activity(mode, room, state["since"], addresses, password, name))
    return check


def _both(*checks):
    def run():
        for c in checks:
            try:
                c()
            except Exception:  # noqa: BLE001
                log.exception("Failed watching the room")
    return run


def _first(ctx, check):
    """First stage pass, before opening the game (if it fails, play goes on without them)."""
    try:
        check()
    except Exception as e:  # noqa: BLE001
        log.exception("Could not prepare the stages")
        ctx.log(t("stage_room_failed", err=e))


def solo(ctx, cfg):
    gd = cfg["game_dir"]
    port = int(cfg.get("port", core.DEFAULT_PORT))
    rs = core.my_room_set(cfg)
    # the server also has your mods: the AIs check which game stamp each one is equivalent to
    srv = core.LocalServer(public=False, port=port, mods=rs["mods"]).start()
    ctx.log(t("srv_local_on"))
    roster = None
    try:
        _models_room_start(gd, srv)                         # your models and new characters, as in your room
        url = f"http://127.0.0.1:{port}"
        steam_id = core.steam_account()[0]
        # as when you host: your game gets the mods and models your room has (a match keeps the ones it started with)
        cur = {"mods": rs, "models": core.room_models, "hold": 0.0, "busy": False}
        stages = _stages(ctx, cfg, url, "", steam_id, cur)
        _first(ctx, stages)
        roster = _roster_watcher(ctx, cfg, url, steam_id, srv)
        watch = _both(_host_offers_watcher(ctx, cfg, srv), _room_watcher(ctx, cfg, url, "", cur, steam_id),
                      _room_models_watcher(ctx, cfg, url, "", cur, steam_id), roster, stages,
                      _rejoin_watcher(gd, url, steam_id), _presence_watcher(cfg, url, steam_id, "solo"))
        _play(ctx, gd, url, steam_id, rs, watch=watch)
        _while_kept(ctx, srv, steam_id, lambda: _play(ctx, gd, url, steam_id, watch=watch))   # mods already in the game
    finally:
        if roster is not None:
            roster.stop()
        core.set_rejoin(gd, None)
        _session_mods_end(ctx, cfg)
        srv.stop()
        ctx.log(t("srv_stopped"))


def host(ctx, cfg, port):
    gd = cfg["game_dir"]
    try:
        port = int(port)
    except (TypeError, ValueError):
        raise ValueError(t("port") + ": 18080")
    cfg["port"] = port
    core.save_config(cfg)
    rs = core.my_room_set(cfg)
    srv = core.LocalServer(public=True, port=port, mods=rs["mods"], player_mods="ask").start()
    mapping = upnp.PortMapping(port)
    roster = joining = None
    try:
        _models_room_start(gd, srv)                         # your models and characters are the room's
        ctx.log(t("host_upnp"))
        if mapping.open():
            ctx.log(t("port_opened", port=port))
        else:
            ctx.log(t("port_failed", port=port))
        ip = mapping.external_ip or core.public_ip()
        lan = upnp.local_ip()
        addr = f"{ip}:{port}" if ip else f"{lan}:{port}"
        ctx.set_address(addr)
        ctx.log(t("give_address", addr=addr, lan=f"{lan}:{port}"))
        url = f"http://127.0.0.1:{port}"
        steam_id = core.steam_account()[0]
        # your game gets the mods and models of the room you're in, as a guest's does (from your own server)
        cur = {"mods": rs, "models": core.room_models, "hold": 0.0, "busy": False}
        stages = _stages(ctx, cfg, url, "", steam_id, cur)
        _first(ctx, stages)
        roster = _roster_watcher(ctx, cfg, url, steam_id, srv)
        joining = _join_check(ctx, cfg, url, "", steam_id, cur, stages.apply)
        reach = [addr] + core.own_addresses(port, ip)          # where friends reach you (Discord invites)
        watch = _both(_host_offers_watcher(ctx, cfg, srv), _room_watcher(ctx, cfg, url, "", cur, steam_id),
                      _room_models_watcher(ctx, cfg, url, "", cur, steam_id), roster, stages,
                      _rejoin_watcher(gd, url, steam_id), _presence_watcher(cfg, url, steam_id, "host", reach))
        _play(ctx, gd, url, steam_id, rs, watch=watch)
        # mid-match the guests keep playing (an AI plays for you) and you can come back: the server stays up
        _while_kept(ctx, srv, steam_id, lambda: _play(ctx, gd, url, steam_id, watch=watch))   # mods already in the game
    finally:
        if roster is not None:
            roster.stop()
        if joining is not None:
            joining.set()
            core.join_clear(gd)
        core.set_rejoin(gd, None)
        mapping.close()
        _session_mods_end(ctx, cfg)                    # the players' ones were only for their rooms
        srv.stop()
        ctx.set_address("")
        ctx.log(t("host_closed"))


def join(ctx, cfg, steam_id, address, password=""):
    gd = cfg["game_dir"]
    url = core.normalize_address(address)
    if not password:
        cfg["last_friend"] = address.strip()
        core.save_config(cfg)
    ctx.log(t("checking", url=url))
    info = core.server_info(url, steam_id=steam_id)
    if not core.same_release(core.VERSION, info.get("release", "")):     # only the same release plays together
        raise ValueError(core.release_error(info.get("release", "")))
    if info.get("password") and not password:
        raise ValueError(t("need_password"))
    # where friends can reach this server for a Discord invite: a server on this PC (joined with 127.0.0.1) has to be
    # reached at one of the PC's addresses
    reach = [address.strip()]
    if discordrpc.local_only(address):
        reach = core.own_addresses(url.rsplit(":", 1)[-1], core.public_ip())
    mods, models = core.my_room_set(cfg), _own_models(gd)
    sent = mods["hash"], models["hash"]            # what you bring now (_own_changes_watcher)
    size = _own_size(mods, models, core.stage_own(cfg.get("stages_disabled", [])) if core.live_mode(gd) else [])
    if size:                                       # one line for every kind; _log_shared says when a room has them
        ctx.log(t("mods_sending", mb=_mb(size)))
    # outside a room the server only gives you your own: a room's mods come when the game joins it (_join_check)
    info = _offer_changed_first(cfg, url, password, info)
    rs = _room_mods(ctx, cfg, url, password, info.get("mods"), steam_id)
    rm = _room_models(ctx, url, password, info.get("models"), steam_id, _new_images(rs, mods)) \
        if core.live_mode(gd) else modelpack.empty()
    rs = _offer_own(ctx, cfg, url, password, rs)
    offer = _offer_own_models(ctx, gd, url, password)
    cur = {"mods": rs, "models": rm, "hold": 0.0, "busy": False, "offer": offer}
    ctx.log(t("record", **core.sync_profile(url, steam_id, password)))
    stages = _stages(ctx, cfg, url, password, steam_id, cur)
    _first(ctx, stages)
    core.room_models = rm                          # from here on, the end of the session puts yours back
    roster = _roster_watcher(ctx, cfg, url, steam_id, None, password)
    joining = _join_check(ctx, cfg, url, password, steam_id, cur, stages.apply)
    try:
        # every 3 s: stages (the room doesn't allow starting until it has them), mods and models (_room_watcher)
        watch = _both(_own_changes_watcher(ctx, cfg, url, password, cur, steam_id, sent, info),
                      _room_watcher(ctx, cfg, url, password, cur, steam_id),
                      _room_models_watcher(ctx, cfg, url, password, cur, steam_id),
                      roster, stages, _host_gone_watcher(ctx, url, steam_id, password),
                      _rejoin_watcher(gd, url, steam_id), _announce_watcher(gd, url, steam_id),
                      _presence_watcher(cfg, url, steam_id, "join", reach, password))
        _play(ctx, gd, url, steam_id, rs, watch=watch, server=info)
    finally:
        roster.stop()
        joining.set()
        core.join_clear(gd)
        core.set_rejoin(gd, None)
        core.set_invite(gd, None)
        core.set_announce(gd, None)
        core.set_server_features(gd, None)
        _session_mods_end(ctx, cfg)
        try:
            ctx.log(t("record", **core.sync_profile(url, steam_id, password)))
        except ValueError as e:
            ctx.log(t("sync_later", err=e))


def _session_mods_end(ctx, cfg):
    """A session ends: your models, stages, stamps and avatars, as you have them now, come back to the game."""
    gd = cfg["game_dir"]
    _tell(ctx, "mods_locked", "")
    _models_room_end(gd)
    core.clear_temp_models()
    _own_stages_back(gd, cfg)
    core.clear_temp_mods()
    try:
        _mods(ctx, gd, core.my_room_set(cfg))
    except ValueError as e:
        ctx.log(f"✗ {e}")


def _room_mods(ctx, cfg, url, password, info, steam_id):
    """Your mods as the server has them when you join it (outside a room it only gives you yours, if you brought them
    before; the game opens with them, a room's come when joining it)."""
    mine = core.my_room_set(cfg)
    if not info or not info.get("hash") or not core.live_mode(cfg["game_dir"]):      # (couldn't be put in the game)
        return modpack.room_set([])
    if info["hash"] == mine["hash"]:                   # exactly yours: there is nothing to download
        return mine
    return core.download_mods(url, password, info["hash"], steam_id=steam_id)


def _mb(n):
    """Those bytes in MB, never "0.0"."""
    return "%.1f" % max(n / 1e6, 0.1)


def _downloading(ctx, size):
    """The one line for whatever mods are being downloaded, of any kind."""
    if size:
        ctx.log(t("mods_downloading", mb=_mb(size)))


def _new_images(rs, *have):
    """Bytes of the stamps and avatars in rs that aren't in any of those other sets."""
    have = {it["png"] for s in have for kind in modpack.KINDS for it in s[kind]}
    return sum(len(it["png"]) for kind in modpack.KINDS for it in rs[kind] if it["png"] not in have)


def _new_stages(cur, info):
    """The names of the stages the server has for you that are new here: neither yours nor in your game."""
    return [st["name"] for st in (info.get("stages") or {}).get("list") or []
            if st["id"] not in cur.get("stage_own", ()) and cur.get("stage_have", {}).get(st["id"]) != st["hash"]]


def _room_models(ctx, url, password, info, steam_id, other=0, ms=None):
    """3D models and animations the server has for you (info: its summary of them; ms: their list, if you have it; only
    the files you don't have are downloaded). other: the bytes the other kinds took (they are small and come first), for
    the log's line."""
    if not info or not info.get("hash"):
        _downloading(ctx, other)
        return modelpack.empty()
    return core.download_models(url, password, info["hash"], ms=ms, steam_id=steam_id,
                                progress=lambda n: _downloading(ctx, n + other))


def _own_models(gd):
    """Your models, animations and new characters as shared with a room: none without BepInEx, like every mod."""
    return core.my_model_set() if core.live_mode(gd) else modelpack.empty()


def _own_size(mods, models, stages):
    """Bytes of everything you bring to a server: stamps, avatars, 3D models, animations, characters and stages."""
    return sum(len(it["png"]) for m in mods["mods"] for kind in modpack.KINDS for it in m[kind]) + \
        sum(f["size"] for f in models["files"].values()) + \
        (len(json.dumps([models["swaps"], models["anims"], models["chars"]])) if models["hash"] else 0) + \
        (len(json.dumps([s["layout"] for s in stages])) if stages else 0)


def _offer_own_models(ctx, gd, url, password):
    """Offers your models to the server (only the list) without waiting for the answer: the game opens and, once the
    server takes them, _room_models_watcher uploads the files it is missing; they go with you into the rooms you
    join. Returns the offer, or None."""
    own = _own_models(gd)
    if not own["hash"]:
        return None
    steam_id, name = core.steam_account()
    try:
        status, oid, _ = core.offer_models(url, password, own, name, steam_id)
    except ValueError as e:
        ctx.log(f"✗ {e}")
        return None
    if status not in ("pending", "accepted"):
        if status == "ignored":
            ctx.log(t("models_offer_failed"))
        return None
    return oid, own


def _own_changes_watcher(ctx, cfg, url, password, cur, steam_id, sent, info):
    """On someone else's server: the stamps, avatars and models you change while you're there go to it (your stages do in
    _stages). It keeps them for you: they show once your room lets them (server/modlock.py). Without hot reload you have
    none: the ones the server still has from before are taken back. sent: the hashes of the ones you brought (mods,
    models); info: the server's answer when you joined; cur["offer"]: the models offer whose files are still to be
    uploaded (_room_models_watcher)."""
    gd = cfg["game_dir"]
    name = core.steam_account()[1]
    # you have none now, but the server still kept some from before: taken back
    state = {"mods": sent[0] or (None if (info.get("mods") or {}).get("hash") else ""), "retry": 0.0, "failed": None,
             "models": sent[1] or (None if (info.get("models") or {}).get("hash") else "")}

    def check():
        if time.time() < state["retry"]:
            return
        mods, models = core.my_room_set(cfg), _own_models(gd)
        try:
            if mods["hash"] != state["mods"]:
                core.offer_mods(url, password, mods, name, steam_id)
                state["mods"] = mods["hash"]
                _tell(ctx, "mods_waiting")
            if models["hash"] != state["models"] and not cur.get("uploading"):
                status, oid, _ = core.offer_models(url, password, models, name, steam_id)
                cur["offer"] = (oid, models) if status in ("pending", "accepted") else None
                state["models"] = models["hash"]
                _tell(ctx, "mods_waiting")
        except ValueError as e:
            state["retry"] = time.time() + 30
            if state["failed"] != (mods["hash"], models["hash"]):          # said once for each change
                state["failed"] = mods["hash"], models["hash"]
                ctx.log(f"✗ {e}")
    return check


def _room_models_watcher(ctx, cfg, url, password, cur, steam_id):
    """On a server's rooms: when the models you see change (as the mods: _room_watcher, which runs first and gets the
    server's answer), the new ones are downloaded and applied live. Once the server takes your offer (cur["offer"]), the
    files it is missing are uploaded (again, if the connection fails)."""
    gd = cfg["game_dir"]
    state = {"retry": 0.0, "failed": None}

    def upload_late(oid, own, need):
        try:
            core.upload_models(url, password, oid, own, need)
        except ValueError as e:
            ctx.log(f"✗ {e}")
        except ConnectionError as e:
            cur["offer"], state["retry"] = (oid, own), time.time() + 30
            if state["failed"] != oid:                                     # said once for each offer
                state["failed"] = oid
                ctx.log(f"✗ {e}")
        finally:
            cur["uploading"] = False

    def say_updated():
        """One line for whatever changed in your game (in a room, _log_shared already says whose)."""
        if cur.pop("updated", False) and not cur["info"].get("in_room"):
            ctx.log(t("mods_live_updated"))

    def check():
        # your open offer (checking it tells the host you're still here), then the room's models
        if cur.get("offer") and not cur.get("uploading") and time.time() >= state["retry"]:
            oid, own = cur["offer"]
            st, need = core.offer_models_state(url, password, oid, steam_id)
            if st == "accepted":
                cur["offer"] = None
                if need:
                    cur["uploading"] = True
                    threading.Thread(target=upload_late, args=(oid, own, need), daemon=True).start()
            elif st == "rejected":
                cur["offer"] = None
                ctx.log(t("models_offer_failed"))
        if time.time() < cur["hold"] or cur["busy"] or not cur.get("info"):
            return
        h = (cur["info"].get("models") or {}).get("hash", "")
        if h == cur["models"].get("hash", ""):
            _downloading(ctx, cur.pop("new", 0))
            say_updated()
            return
        if not core.live_mode(gd):
            return
        new = _room_models(ctx, url, password, cur["info"].get("models"), steam_id, cur.pop("new", 0))
        cur["models"] = new
        core.room_models = new
        core.install_models(gd)
        cur["updated"] = True
        say_updated()
        core.server_info(url, steam_id=steam_id, loaded=_loaded(cur, gd))     # someone may be waiting to come in
    return check


def _models_room_start(gd, srv):
    """Host or solo: your models and new characters are the room's, and you decide the Selector."""
    srv.models.set_base(core.session_models(_own_models(gd)))
    core.room_disabled = srv.models.set_disabled(core.load_config().get("roster_disabled") or [])
    core.room_disabled_fn = lambda: sorted(srv.models.disabled)
    core.room_host = True
    core.room_roster = None
    core.room_models = srv.models.local()


def _models_room_end(gd):
    core.room_models = None
    core.room_roster = None
    core.room_disabled = []
    core.room_disabled_fn = None
    core.room_host = False
    try:
        core.install_models(gd)
    except OSError as e:
        log.warning("Could not switch back to your models: %s", e)


def _roster_watcher(ctx, cfg, url, steam_id, srv, password=""):
    """Character cast of each match (the server draws it when the countdown starts): it is passed to the game.
    The host, also, collects what they tick in the game's Character Selection (srv: their server).
    On someone else's server, whoever created the room decides its Character Selection: their launcher sends it
    (check.stop() ends the quick check of the Selector)."""
    gd = cfg["game_dir"]
    last = (core.roster_answer(gd) or (None,))[0]
    # "answer"/"seen" start at the Selector answer already on disk: it was saved in an earlier session (and is already
    # in the settings). Taking it as new re-applied an old choice over the current one when the session started
    # (e.g. an original unticked long ago came back unticked after the match).
    state = {"id": None, "disabled": None, "answer": last, "owner": False, "room": None, "pushed": None,
             "seen": last, "new": set()}
    lock = threading.Lock()
    checking = threading.Lock()
    stop = threading.Event()
    added = _new_characters()

    def keep(disabled):
        """Your Character Selection, kept for the next room you create."""
        c2 = core.load_config()
        cfg["roster_disabled"] = c2["roster_disabled"] = _own_choice(disabled)
        core.write_config(c2)

    def pick_up():
        """What the host ticked in the Character Selection, for the server."""
        with lock:
            a = core.roster_answer(gd)
            if not a or a[0] == state["answer"]:
                return
            state["answer"] = a[0]
            seen = (core.room_models or {}).get("chars", {})
            core.room_disabled = srv.models.set_disabled(set(a[1]) | srv.models.unseen_off(srv.models.disabled, seen))
            keep(core.room_disabled)
        core.install_models(gd)
        ctx.log(t("roster_saved"))

    if srv is not None:
        # The server also picks it up right before drawing a match's characters: checking every few seconds alone,
        # a match started just after closing the Selector still used the old choice (e.g. a character you had just
        # turned off was still in it).
        srv.models.before_draw = pick_up

    def send(ids, save, start=False):
        """Room creator on someone else's server: the room's Character Selection goes to the server."""
        done = core.roster_select(url, password, steam_id, ids, start)
        if done is None:
            return None
        with lock:
            core.room_disabled = done
            state["disabled"] = done
            if save:
                keep(done)
        if core.room_models is not None and core.live_mode(gd):
            core.install_models(gd)
        if save:
            ctx.log(t("roster_saved"))
        return done

    def quick():
        """Checks the Selector 4 times a second, so a match started right after saving uses the new choice.
        Asks the server about the room every second, so the room's creator can change the Selector right away."""
        ticks = 0
        while not stop.wait(0.25):
            ticks += 1
            try:
                if ticks % 4 == 0:
                    check()
                a = core.roster_answer(gd)
                if not a or a[0] == state["seen"]:
                    continue
                state["seen"] = a[0]
                if state["owner"]:
                    send(a[1], True)
            except Exception:  # noqa: BLE001
                log.exception("Failed sending the Character Selection")

    def check():
        if not checking.acquire(blocking=False):     # already being checked (every second and with the others)
            return
        try:
            _check()
        finally:
            checking.release()

    def _check():
        if srv is not None:
            pick_up()
        roster, disabled, room, owner = core.roster_state(url, steam_id)
        if roster == "error":
            return
        if srv is None:
            if room == state["pushed"] and not owner:
                state["pushed"] = None                  # it passed to another player: sent again if it comes back
            if owner and room is not None and room != state["pushed"]:
                # a room you just created starts with your last Character Selection
                state["pushed"] = room
                done = send(core.load_config().get("roster_disabled") or [], False, start=True)     # the file: it has every change
                if done is not None:
                    disabled = done
            if owner != state["owner"] or room != state["room"]:
                state["owner"], state["room"] = owner, room
                core.room_host = owner                  # the Selector can be changed only by the room's creator
                state["disabled"] = None                # rewrite the Selector's list below
            state["new"] |= added()
            if not (owner and room is not None):
                state["new"].clear()                    # your settings have them unticked for the next room you create
            elif state["new"]:
                # a character you add while in a room you created starts unticked there too: only it changes
                done = send(sorted(set(disabled or []) | state["new"]), False)
                if done is not None:
                    disabled = done
                    state["new"].clear()
        rid = (roster or {}).get("id")
        if rid != state["id"] or disabled != state["disabled"]:
            state["id"], state["disabled"] = rid, disabled
            core.room_roster = roster
            if srv is None:
                core.room_disabled = disabled
            if core.room_models is not None and core.live_mode(gd):
                core.install_models(gd)

    def host_quick():
        """Host: what you save in the Selector reaches the room (and the Selector's list) within half a second."""
        while not stop.wait(0.5):
            try:
                pick_up()
            except Exception:  # noqa: BLE001
                log.exception("Failed reading the Character Selection")

    threading.Thread(target=quick if srv is None else host_quick, daemon=True).start()
    check.stop = stop.set
    return check


def _own_changed(own, room_digests):
    """Your mods the room doesn't have as you have them now: missing, or changed since you brought them (an edited
    message or image keeps the mod's id). room_digests: {uid: digest} (modpack.mod_digests, or the room's summary,
    where a mod the room has none of the images of, all cut at the room's limit, has "": it counts as unchanged)."""
    mine = modpack.mod_digests(own)
    return [uid for uid, d in mine.items() if uid not in room_digests or room_digests[uid] not in ("", d)]


def _offer_changed_first(cfg, url, password, info):
    """Your mods changed since you last brought them to this room (the server keeps a player's mods 2 minutes after
    they leave): they are offered before looking at the room's mods, so you aren't asked to download your own old
    version. Returns the server's info again if the room took them right away, else the same info."""
    room = {m["uid"]: m.get("hash", "") for m in (info.get("mods") or {}).get("mods") or []}
    own = core.my_room_set(cfg)
    if not own["hash"] or not [uid for uid in _own_changed(own, room) if uid in room]:
        return info
    steam_id, name = core.steam_account()
    try:
        if core.offer_mods(url, password, own, name, steam_id) == "accepted":
            return core.server_info(url, steam_id=steam_id)
    except ValueError:
        pass
    return info


def _offer_own(ctx, cfg, url, password, room, wait=15):
    """Sends your stamps and avatars to the server (on someone's own server, their launcher takes them by itself if it
    has hot reload on), so they go with you into the rooms you join. Returns your mods as the server gives them.

    It waits for them to be in the room BEFORE opening the game: if the game started with the room's mods
    without yours, not finding your stamps it would remove them from your wheel (and save that), and
    when they arrived later they would no longer be set: you would only see the host's."""
    own = core.my_room_set(cfg)
    if not own["hash"] or not _own_changed(own, modpack.mod_digests(room)):
        return room
    steam_id, name = core.steam_account()
    refused = []
    try:
        status = core.offer_mods(url, password, own, name, steam_id, refused=refused)
    except ValueError as e:
        ctx.log(f"✗ {e}")
        return room
    if status not in ("pending", "accepted"):
        if status == "ignored":
            ctx.log(t("mods_offer_timeout"))
        return room
    # the ones the server refuses (removed from its admin page) never come: not waited for
    mine = {m["uid"] for m in own["mods"]} - set(refused)
    if not set(_own_changed(own, modpack.mod_digests(room))) - set(refused):
        return room
    if core.server_info(url, steam_id=steam_id).get("locked"):       # a match keeps your seat, with the ones you had
        return room
    deadline = time.time() + (wait if status == "pending" else 10)
    while time.time() < deadline:
        h = (core.server_info(url, steam_id=steam_id).get("mods") or {}).get("hash", "")
        if h and h != room.get("hash"):
            try:
                new = core.download_mods(url, password, h, steam_id=steam_id)
            except ValueError as e:
                ctx.log(f"✗ {e}")
                return room
            if mine <= {m["uid"] for m in new.get("mods", [])}:
                return new
            room = new                    # the host changed something else: still waiting
        time.sleep(2)
    ctx.log(t("mods_offer_timeout"))
    return room
