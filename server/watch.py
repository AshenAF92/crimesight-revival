"""CRIMESIGHT Revival - watching a public match (spectators).

A public match in progress (not async) has WATCH_SLOTS spectator slots, offered in the room list (server.py,
match_ListRooms). A spectator has no seat: they are not one of the room's members, the match never waits for their game
and nothing their game sends reaches the match or the players (Hub.call and Hub.publish hand it to call() here).

Their game is given the view of one Sherlock seat (Room.watch_seat, picked when the match starts): every message that
seat got from the countdown on, kept by the room (Room.record_event -> watch_log). It is sent the way a rejoin's
catch-up is: each phase start waits until their game says it is ready (Room.replay_call), fast until it reaches the
present (the plugin's catch-up) and then live. In what they get, the seat's player id is swapped for theirs, so their
game takes the seat as its own. A Sherlock seat never learns the killer or the target, and Moriarty's private channel
never goes to it (Hub.publish). The plugin blocks their input from the start of the match to its results
(CrimeSightRevivalWatch.cs). After the results they go home: a rematch is a new match, listed again for anyone to watch.
"""
import asyncio
import functools
import json
import logging
import re
import types

log = logging.getLogger("crimesight.match")

WATCH_SLOTS = 4                     # spectators per match
WATCH_PREFIX = "csr_watch:"         # room list: a match to watch (the plugin reads the rest of the owner name)
# The match is over: the last thing a spectator gets (forfeit, murder or final deduction)
END = {"Abandon", "StartResultPhase", "StartAnswerPhase"}
IDLE = 0.25                         # seconds between looks at the match while a spectator is up to date
SELECTION_OPENS = 3.0               # seconds the accusation's opening takes before their game takes the choice
HEARTBEAT = 3.0                     # seconds between the players' "ready" signals going to a spectator again
WAIT_TAGS = ("returnInstruct", "endWaitInstruct")
# Caught up while their game still plays these (the actions, the move to the next turn): it stays fast until it has
# played them (the ready call that ends them), or it would stay that far behind the players for the rest of the match
FINISH_FAST = {"StartActionPhase": "SetTurnEnd", "StartTransitionPhase": "SetCommandPhase"}


def watching(room):
    """The spectators still watching this match (those whose match is over may still be on its results screen)."""
    return [s for s in room.watchers.values() if s.replay is not None]


async def tell_count(room, sessions=None):
    """CsrWatchers: how many are watching now (the eye above the player list), to the players and to those watching
    (it counts them too). Only the count, never who; sent outside the recording, to all of them or to those sessions."""
    import match
    now = watching(room)
    data = {"Count": str(len(now))}
    for s in (sessions if sessions is not None else list(room.sessions.values()) + now):
        sid = s.sub_for(room.topic)
        if (s.player_id not in room.members and s not in now) or sid is None or s.ws.closed:
            continue
        room.hub.next_pub += 1
        await s.send([match.EVENT, sid, room.hub.next_pub, {}, [], {"Control": {"CsrWatchers": data}}])


def can_watch(room, pid=None, listing=False):
    """A public match in progress that can be watched (by that player: not one of its own, and with its stage).
    listing: for the room list, a custom stage only needs their launcher to be able to get it (it does when the game
    joins, sessions._join_check); to go in, they must have it."""
    import match
    if room.settings.get("private") or room.is_async or room.recorded \
            or room.phase in ("lobby", "starting", "ended") or not room.watch_seat or not room.watch_log:
        return False
    if pid is not None:
        if pid in room.members:
            return False
        stage = room.current_stage or room.settings.get("stage") or ""
        if stage.startswith(match.CUSTOM_STAGE_PREFIX):
            stages = getattr(room.hub.api, "stages", None)
            if stages is None:
                return False
            if listing:
                return stages.can_get(pid)
            if stages.state(stage, pid, room.people()) != "ok":
                return False
    return True


def has_slot(room):
    return len(watching(room)) < WATCH_SLOTS


def pick_seat(room):
    """The Sherlock seat spectators see the match from: a person's if there is one (what their game got), else an
    AI's (the room sends it its own role data for this, Room.start_if_prepared)."""
    import match
    seats = [p for p in room.ordered_members() if room.members[p].get("role") == match.ROLE_DETECTIVE]
    seats.sort(key=lambda p: bool(room.members[p].get("bot")))
    return seats[0] if seats else None


def row(room):
    """What the room list's owner name carries for a match to watch: its turn, spectators and players."""
    import match
    players = [{"name": m.get("human_name", m["name"]), "role": match.ROLE_KEY.get(int(m["role"]), ""),
                "ai": bool(m.get("bot"))} for m in (room.members[p] for p in room.ordered_members())]
    more = {"turn": int(room.turn or 0), "max": int(room.settings.get("max_turn", 0) or 0),
            "watching": len(watching(room)), "slots": WATCH_SLOTS, "players": players}
    return WATCH_PREFIX + json.dumps(more, ensure_ascii=False, separators=(",", ":"))


def swap(obj, seat, pid):
    """The seat's player id becomes the spectator's, wherever it is (values and keys like "role_<id>")."""
    if obj is None:
        return None
    txt = json.dumps(obj, ensure_ascii=False)
    txt = re.sub(r"(?<![0-9A-Za-z])" + re.escape(seat) + r"(?![0-9A-Za-z])", pid, txt)
    return json.loads(txt)


def sees(entry, seat):
    """A recorded message (Room.record_event) went to that seat."""
    _, _, _, eligible, excluded = entry
    return (eligible is None or seat in eligible) and excluded != seat


async def enter(room, sess):
    """match.EnterRoom on a match in progress that isn't theirs: a spectator slot, if it can be watched."""
    import match
    pid = sess.player_id
    if not can_watch(room, pid) or not has_slot(room):
        return match.rc({"full": True, "success": False})
    if sess.room is not None and sess.room is not room:
        await sess.room.leave(sess)
    sess.room = sess.watching = room
    room.watchers[pid] = sess
    sid = room.hub.subscribe(sess, room.topic)
    sess.replay = {"i": 0, "wait": None, "early": [], "log": room.watch_log, "seat": room.watch_seat,
                   "run": functools.partial(run, room)}
    log.info("Room %s: %s watches the match (turn %s, seat of %s; %s watching)", room.id, pid, room.turn,
             room.watch_seat, len(watching(room)))
    asyncio.ensure_future(run(room, sess))
    asyncio.ensure_future(heartbeat(room, sess, sess.replay))
    await tell_count(room)
    res = room.settings_result()
    res.update({"success": True, "subscribed": {room.topic: sid}})
    return match.rc(res)


async def drop(room, sess):
    """The spectator leaves (or disconnects): nothing in the match changes."""
    counted = sess.replay is not None
    if room.watchers.get(sess.player_id) is sess:
        room.watchers.pop(sess.player_id)
        log.info("Room %s: %s stops watching", room.id, sess.player_id)
    sess.replay = None
    if counted:
        await tell_count(room)
    sess.watching = None
    room.hub.unsubscribe(sess, room.topic)
    if sess.room is room:
        sess.room = None
    close_if_done(room)


def close_if_done(room):
    """A room its players have left stays open while spectators catch up (Room.leave): the last one done closes it."""
    if not room.humans() and not watching(room) and room.hub.rooms.get(room.id) is room:
        room.close()


async def signal(room, sess, on, orders=None):
    """CsrWatch to the spectator's plugin: "1" their input is blocked (they watch), with the seat's player name for the
    player list (their game puts its own there) and their own (put back when they stop watching), "0" the match is
    over. Orders "1": the players' orders are in, so their game's command phase ends now (its game moves on to the
    actions only once it has sent its own, empty, orders: otherwise it would wait for its timer every turn); "0": it
    has."""
    sid = sess.sub_for(room.topic)
    if sid is None or sess.ws.closed:
        return
    import match
    data = {"On": "1" if on else "0"}
    if orders is not None:
        data["Orders"] = "1" if orders else "0"
    elif on:
        data.update({"PlayerId": sess.player_id, "PlayerName": room.members.get(room.watch_seat, {}).get("name", ""),
                     "OwnName": sess.name})
    room.hub.next_pub += 1
    await sess.send([match.EVENT, sid, room.hub.next_pub, {}, [], {"Control": {"CsrWatch": data}}])


async def send(room, sess, rp, topic, kw, var):
    import match
    sid = sess.sub_for(topic)
    if sid is None:
        return
    room.hub.next_pub += 1
    var = swap(var, rp["seat"], sess.player_id)
    await sess.send([match.EVENT, sid, room.hub.next_pub, {"var": var} if var is not None else {}, [],
                     swap(kw, rp["seat"], sess.player_id)])


async def heartbeat(room, sess, rp):
    """The players' games keep sending "ready" signals (returnInstruct, endWaitInstruct) every few seconds, and some of
    their waits need everyone's (the scene of two pawns alone, the answer before the results). A spectator gets them
    from the recording, all at once while catching up, and none after the match's end: their game could reach such a
    wait after the last ones came and wait for good. So each player's latest ones go to them again every few seconds,
    as the players' games do, until they leave (after the results too)."""
    def still():
        return not sess.ws.closed and room.watchers.get(sess.player_id) is sess and \
            (sess.replay is rp or (sess.replay is None and rp.get("over")))
    try:
        while still():
            await asyncio.sleep(HEARTBEAT)
            if not still():
                return
            for topic, kw, var in list(rp.get("waits", {}).values()):
                await send(room, sess, rp, topic, kw, var)
    except Exception:
        log.exception("Room %s: the ready signals stopped going to %s", room.id, sess.player_id)


async def run(room, sess):
    """Sends the spectator what the seat got, paced by their game (see the top of the file); then waits for more."""
    try:
        await _run(room, sess)
    except Exception:
        log.exception("Room %s: the match stopped going to %s", room.id, sess.player_id)


async def _run(room, sess):
    import match
    rp = sess.replay
    if rp is None:
        return
    await asyncio.sleep(0.3)        # after the RESULT of the call that let it go on
    entries = rp["log"]
    if not rp.get("entered"):
        # "Enter" first, with the room as it was when the match started, as a rejoin does (Room.replay_run)
        rp["entered"] = True
        await room.catch_up_signal(sess, True)
        await signal(room, sess, True)
        # the room's vars (entry: topic, kw, var, eligible, excluded): their game takes the stage layout's seed from
        # them; without it, the characters start on other tiles and searches go to other furniture
        var = next((e[2] for e in entries if sees(e, rp["seat"]) and e[2] is not None), None)
        name = room.members.get(rp["seat"], {}).get("name", "")     # the seat's player, not the spectator
        await send(room, sess, rp, room.topic, {"Control": {"Enter": {"PlayerId": rp["seat"], "PlayerName": name,
                                                                      "RandomSeed": "random_seed"}}}, var)
    while sess.replay is rp and rp["wait"] is None:
        if sess.ws.closed:
            await drop(room, sess)
            return
        if rp["i"] >= len(entries):
            if not rp.get("live"):
                rp["live"] = True
                log.info("Room %s: %s is watching live (%s messages)", room.id, sess.player_id, rp["i"])
                rp["fast"] = FINISH_FAST.get(rp.get("phase"))
                if not rp["fast"]:
                    await room.catch_up_signal(sess, False)
            await asyncio.sleep(IDLE)
            continue
        topic, kw, var = entries[rp["i"]][:3]
        if not sees(entries[rp["i"]], rp["seat"]):
            rp["i"] += 1
            continue
        what = list(kw["Control"])[0] if isinstance(kw.get("Control"), dict) else kw.get("tag")
        need = match.REPLAY_PACE.get(what)
        if what == "StartResultPhase":
            # the results come at a turn's end (a murder, or the final turn after the killer was found out), as soon
            # as the players' games have played its actions: theirs is still playing them and would miss it
            need = "SetTurnEnd"
        if need and rp.get("cleared") != rp["i"]:
            if need in rp["early"]:
                rp["early"].remove(need)
            else:
                rp["wait"] = need                       # held until their game is ready (Room.replay_call)
                return
        if what == "StartActionPhase" and rp.get("cleared") != rp["i"]:
            if not rp.pop("acted", False):
                rp["wait"] = "SetActionPhase"           # held until their game has sent its orders (see signal)
                await signal(room, sess, True, orders=True)
                return
        elif what in match.REPLAY_INPUT:
            await asyncio.sleep(1.0)    # the game is in that phase (accusation) before what follows arrives
        elif what == "SelectionData":
            # the suspect chosen: sent at once after the accusation starts (catching up), their game takes it before
            # it is in that phase, plays the answer and then waits for good. Live it comes a few seconds later.
            await asyncio.sleep(SELECTION_OPENS)
        if what == "StartActionPhase":
            await signal(room, sess, True, orders=False)
        if what == "StartCommandPhase":
            rp["acted"] = False                         # orders their game gave before this were for an earlier turn
        if what in match.REPLAY_PACE or what in match.REPLAY_INPUT:
            rp["phase"] = what
        await send(room, sess, rp, topic, kw, var)
        if isinstance(kw, dict) and kw.get("tag") in WAIT_TAGS:
            rp.setdefault("waits", {})[(kw["tag"], kw.get("id"))] = (topic, kw, var)     # for heartbeat
        rp["i"] += 1
        if what in END:
            # over: their game shows the results and they get their input back. They stay a spectator until it
            # leaves the room (call), and get nothing more from it.
            log.info("Room %s: the match %s watches is over", room.id, sess.player_id)
            if not rp.get("live") or rp.pop("fast", None):
                await room.catch_up_signal(sess, False)
            await signal(room, sess, False)
            rp["over"] = True                           # its ready signals still go (heartbeat)
            sess.replay = None
            await tell_count(room)
            close_if_done(room)
            return


async def call(room, sess, name, p):
    """A spectator's game calls a match.* procedure: answered without touching the match."""
    import match
    if name in match.REPLAY_CALLS:
        if sess.replay is None:
            return match.rc({})
        if name == "SetActionPhase" and sess.replay["wait"] != name:
            sess.replay["acted"] = True                 # its timer ran out before the players' orders were in
        if name == sess.replay.get("fast"):
            sess.replay["fast"] = None                  # it has played what it was finishing (FINISH_FAST): live now
            await room.catch_up_signal(sess, False)
        return await room.replay_call(sess, name, p)
    if name == "GetRole":
        seat = room.watch_seat
        res = await room.p_GetRole(types.SimpleNamespace(player_id=seat), p)
        res["result"].update({"killer": -1, "target": -1})      # a Sherlock seat: never, but never by mistake either
        return swap(res, seat, sess.player_id)
    if name in ("LeaveRoom", "Abandon", "Rematch"):
        # leaving, or past the results: home ("Breakup", only to them; the plugin skips the game's error window)
        topic, sid = room.topic, sess.sub_for(room.topic)
        if name != "LeaveRoom":
            await room.send_only(sess, "Breakup", None)
        await drop(room, sess)
        return match.rc({"unsubscribed": {topic: sid}} if name == "LeaveRoom" and sid is not None else {})
    log.info("Room %s: spectator %s called %s: ignored", room.id, sess.player_id, name)
    return match.rc({})
