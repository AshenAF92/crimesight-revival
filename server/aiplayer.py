"""
CRIMESIGHT Revival - outside AI player.

Lets another program (Claude, any other AI, a script) play one AI seat of a match on this server. It works with two
files in <data folder>/ai_player:
- board.json, written here: the rooms it can join and, in a match, what its role knows and every order it can give.
- orders.json, written by the outside AI: the room to join, its orders or its accusation.
The last valid orders it sent are the ones played when the time runs out; the turn only starts earlier if it says
they are final. If none arrived, the normal AI plays that turn for it.
The format is explained in the wiki (For developers). Off by default: the launcher's own server has one in developer
mode (build_app), and a dedicated server while it is on in its admin page (admin.handle_ai_player).
"""
import asyncio, json, logging, os, time

import ai
import match
import savefile

log = logging.getLogger("crimesight")

FOLDER, BOARD, ORDERS = "ai_player", "board.json", "orders.json"
POLL_SECONDS = 1             # the outside AI writes a file: there is no event to wait for
MAX_NAME = 16
MORIARTY, IRENE = "moriarty", "irene"
ITEMS = {ai.ITEM_FOOD: "food", ai.ITEM_WEAPON: "weapon", ai.ITEM_POTION: "medicine", ai.ITEM_SPRAY: "spray",
         7: "fuse box plan", 9: "note"}
KINDS = {ai.MOVE: "move", ai.SEARCH: "search", ai.ATTACK: "attack", ai.TARGET: "assail", ai.POTION: "heal",
         ai.PICK: "pick", ai.FEED: "feed", ai.SPRAY: "spray", ai.BOARD: "break_fusebox", ai.REPAIR: "fix_light",
         ai.GASPIPE: "fix_gas", ai.BYWAY: "open_passage"}


def clean_name(name):
    return "".join(c for c in str(name or "") if c.isprintable() and c not in "<>").strip()[:MAX_NAME].strip()


def _item(kind):
    return ITEMS.get(kind, "other")


def _dump(x, depth=4, pad=""):
    """JSON with a line per entry down to each option, and compact below."""
    if depth and x and isinstance(x, (dict, list)):
        inner = pad + " "
        if isinstance(x, dict):
            rows = [json.dumps(str(k)) + ": " + _dump(v, depth - 1, inner) for k, v in x.items()]
        else:
            rows = [_dump(v, depth - 1, inner) for v in x]
        a, b = "{}" if isinstance(x, dict) else "[]"
        return a + "\n" + ",\n".join(inner + r for r in rows) + "\n" + pad + b
    return json.dumps(x, ensure_ascii=False)


def options(view, idx, pid, role, killer, target):
    """Every order that role can give that character this turn: {option: (what it says on the board, the order)}."""
    evil = role in (MORIARTY, IRENE)
    if evil and pid == target:
        return {}               # Moriarty's side never orders the target
    out, me = {}, view.pawns[pid]
    grids = {int(g["gridId"]): g for g in view.grids(pid)}
    if role == MORIARTY:        # he can make a tired character run (ai.moriarty_reach): the turn's data leaves it out
        for q in view.ids():
            for g in view.grids(q):
                if view.dist(g, pid) <= ai.moriarty_reach(view, pid):
                    grids.setdefault(int(g["gridId"]), g)
    own = {int(g["gridId"]) for g in view.grids(pid)}

    def add(kind, square, target_id=-1, extra=None, **info):
        g = grids[square]
        o = ai.order(view, idx, pid, ai.MOVE, g, target_id)     # as MOVE: a SEARCH would mark the furniture as taken
        o["type"] = kind
        o.update(extra or {})
        ends = [str(x) for x in (KINDS[kind], square, info.pop("at", None)) if x is not None]
        out[":".join(ends)] = (info, o)

    # the game's rule: only Moriarty breaks fuse boxes, and only with the light on
    if view.dark:
        boxes = {} if evil else view.fuseboxes
    else:
        boxes = view.breakable if role == MORIARTY else {}
    potions, foods = ai.carried(view, pid, ai.ITEM_POTION), ai.carried(view, pid, ai.ITEM_FOOD)
    sprays = ai.carried(view, pid, ai.ITEM_SPRAY)
    for sq, g in grids.items():
        room = g.get("roomId")
        add(ai.MOVE, sq, room=room, run=view.self_dist(pid, g) > ai.WALK_RANGE, distance=g.get("pawnDistance") or [],
            **({} if sq in own else {"tired_shows_your_hand": True}))
        for obj in view.searchable(g):
            add(ai.SEARCH, sq, obj, at=obj)
        for box, at in boxes.items():
            if at == sq or any(o.get("id") == box for o in g.get("searchObjects") or []):
                add(ai.BOARD if evil else ai.REPAIR, sq, box, at=box)
        for leak, at in view.leaks:
            if at == sq:
                add(ai.GASPIPE, sq, leak, at=leak)
        for item, at, kind in view.drops:
            if at == sq and ai.can_pick(view, pid, ai.item_type(view, kind)):
                add(ai.PICK, sq, item, at=item, item=_item(ai.item_type(view, kind)))
        for dog, at in view.dogs:       # the game asks for no weapon
            if at == sq:
                add(ai.ATTACK, sq, dog, at=dog)
        for way, at in view.byways:     # either side can open a passage that was found
            if at == sq:
                add(ai.BYWAY, sq, way, at=way)
        for q in ai.on_square(view, sq):
            uniq = view.pawns[q].get("uniqId", -1)
            if potions and ai.injured(view, q):
                add(ai.POTION, sq, uniq, {"itemId": potions[0]}, at=q)
            if foods and q != pid and ai.hungry(view, q):
                add(ai.FEED, sq, uniq, {"itemId": foods[0]}, at=q)
        if sprays:
            for to, r in view.squares.items():
                if r == room and ai.next_to(sq, to):
                    add(ai.SPRAY, sq, -1, {"itemId": sprays[0], "target": to}, at=to)
    if role == MORIARTY and pid == killer and target in view.pawns and me.get("isHaveWeapon") \
            and view.pair_distance(killer, target) <= ai.moriarty_reach(view, killer):
        out["assail"] = ({}, ai.assault_order(view, idx, killer, target))
    return out


class AiPlayer:
    """The outside AI: at most one seat, in one room at a time."""

    def __init__(self, hub, data_dir, name):
        self.hub, self.name = hub, clean_name(name) or "AI"
        self.folder = os.path.join(data_dir, FOLDER)
        self.room = None
        self.turn = None            # what it did this turn: {"key", "orders", "final", "over", "until"}
        self.suspect = None         # who it accuses, unless it changes its mind before the deduction
        self.accused = False        # it has answered the final deduction
        self.reply = None           # what became of the last orders.json
        self.seen = self.written = self.task = self.loop = None
        self.off = False
        os.makedirs(self.folder, exist_ok=True)
        self.clear()

    def path(self, name):
        return os.path.join(self.folder, name)

    def clear(self):
        """No files from another session: old orders must not be played."""
        for name in (BOARD, ORDERS):
            try:
                savefile.patient(os.remove, self.path(name))
            except FileNotFoundError:
                pass

    def start(self):
        self.loop = asyncio.ensure_future(self.run())

    def stop(self):
        """The server is closing."""
        self.off = True
        for task in (self.loop, self.task):
            if task:
                task.cancel()
        self.clear()

    async def turn_off(self):
        """While the server goes on. Its tasks end on their own: cancelled, they could be halfway through a match's step."""
        await self.take_out()
        self.off = True
        self.clear()

    # ---- its seat
    def seat(self, room):
        """Its player id in that room, or None."""
        return next((pid for pid, m in room.members.items() if m.get("outside") and m.get("bot")), None)

    def role(self, room):
        return match.ROLE_KEY.get(room.members[self.seat(room)]["role"], "")

    async def join(self, rid):
        room = self.hub.rooms.get(rid)
        if room is None:
            raise ValueError("there is no such room")
        if self.room is room:
            return "already in that room"
        if self.room is not None and self.room.phase != "lobby":
            raise ValueError("in a match: it can change rooms once it is over")
        if room.is_async or room.phase != "lobby" or room.counting_down():
            raise ValueError("only a room that is not async and has not started")
        if not room.bots():
            raise ValueError("that room has no AI seat")
        await self.leave()
        self.room, self.turn, self.suspect, self.accused = room, None, None, False
        room.members[room.bots()[0]]["outside"] = self.name
        log.info("Room %s: outside AI player %s takes an AI seat", room.id, self.name)
        await self.renamed(room)
        await room.control("CsrAiJoined", {"PlayerName": self.name})       # the plugin shows it, with a sound
        return "joined"

    async def leave(self):
        room, self.room = self.room, None
        pid = room and self.seat(room)
        if pid:
            room.members[pid].pop("outside")
            await self.renamed(room)

    async def take_out(self):
        """Out of its room, also in the middle of a match: the normal AI goes on in its seat, with the orders already sent
        this turn. The name and the look stay until the match is over (Room.restore_support)."""
        room = self.room
        pid = room and self.seat(room)
        if not pid or room.phase in ("lobby", "ended"):
            await self.leave()
            return
        unsent = room.taking_orders and self.orders(room) is None
        self.room = None
        room.members[pid].pop("outside")
        log.info("Room %s: outside AI player %s taken out: the normal AI plays on", room.id, self.name)
        if unsent:
            room.plan_bots(room.turn_ref, only=pid)
        await room.check_phase_complete()

    @staticmethod
    async def renamed(room):
        for pid in room.bots():
            m = room.members[pid]
            if m.get("slot") is not None:
                m["name"] = room.bot_title(m)
        room.refresh_vars()
        await room.control("ChangeSettings", None)

    # ---- a turn, as the room asks (match.py)
    def current(self, room):
        t = self.turn
        return t if t and self.room is room and t["key"] == (room.match_id, room.turn) else None

    def start_turn(self, room):
        seconds = int(room.settings.get("time_limit") or 90)
        key = (room.match_id, room.turn)
        self.accused = False
        if room.turn <= 1:
            self.suspect = None
        self.turn = {"key": key, "orders": None, "final": False, "over": False, "until": time.time() + seconds}
        if self.task and self.task is not asyncio.current_task():
            self.task.cancel()
        self.task = asyncio.ensure_future(self._time_up(room, key, seconds))

    async def _time_up(self, room, key, seconds):
        await asyncio.sleep(seconds)
        if self.off:
            return
        await self.read()                       # orders written in the last moment
        t = self.current(room)
        if t and t["key"] == key and not t["over"]:
            t["over"] = True
            await room.check_phase_complete()

    def orders(self, room):
        """Its orders for this turn, or None if it has not sent any."""
        t = self.current(room)
        return None if t is None or t["orders"] is None else [dict(o) for o in t["orders"]]

    def decided(self, room):
        t = self.current(room)
        return bool(t and t["final"])

    def thinking(self, room):
        """The room has to wait for its orders."""
        t = self.current(room)
        return bool(t and room.taking_orders and self.seat(room) and not t["final"] and not t["over"])

    # ---- the final deduction
    def accuses(self, room):
        return self.room is room and self.seat(room) is not None and self.role(room) in ("detective", "watson")

    @staticmethod
    def possible_villain(room, who):
        pawn = ai.View(room.turn_ref or {}, set()).pawns.get(who)
        return bool(pawn and pawn.get("isKillerCandidate", 1))

    def accusation(self, room):
        """Who it accuses, or None: it named nobody, or someone ruled out since."""
        return self.suspect if self.suspect is not None and self.possible_villain(room, self.suspect) else None

    def deducing(self, room):
        return room.phase == "selection" and self.accuses(room) and not self.accused

    # ---- board.json
    def limit(self, room):
        pid, role = self.seat(room), self.role(room)
        if role == "criminal":
            return room.criminal_orders()
        return room.detective_orders(pid) if role == "detective" else 1

    def view(self, room):
        ref = room.turn_ref or {}
        v = ai.View(ref, set(room.searched) | room.disabled_objects)
        v.fuseboxes, v.breakable = room.found_fuseboxes(), room.breakable_fuseboxes()
        v.squares = {}
        for r in ref.get("roomList") or []:
            for g in r.get("gridList") or []:
                v.squares[int(g["gridId"])] = r.get("roomId")
        for p in v.pawns.values():
            for g in p.get("gridList") or []:
                v.squares.setdefault(int(g["gridId"]), g.get("roomId"))
        return v

    def options(self, room, view=None):
        view = view or self.view(room)
        role = MORIARTY if self.role(room) == "criminal" else self.role(room)
        idx = room.member_index(self.seat(room))
        return {q: options(view, idx, q, role, room.killer, room.target) for q in view.ids() if q < room.pawn_count}

    def history(self, room, me):
        """What everyone saw in the turns already played. Only its own orders are marked as given by someone."""
        out = []
        for n, t in enumerate(room.replay_turns, 1):
            mine = {int(o["pawnId"]) for i in t["instruction"] if i["playerId"] == me for o in i["list"]}
            rows = []
            for c in t["command"]:
                kind, q = int(c.get("type", 0)), int(c["pawnId"])
                row = {"character": q, "did": KINDS.get(kind, str(kind)), "square": c.get("grid")}
                if int(c.get("targetId", -1)) >= 0:
                    row["on"] = c["targetId"]
                if int(c.get("isRun", 0) or 0):
                    row["ran"] = True
                if q in mine:
                    row["you_ordered_it"] = True
                if c.get("isBatting"):
                    row["moriarty_overrode_sherlock"] = True
                if "memoTargetId" in c:
                    row["note_points_at"] = c["memoTargetId"]
                rows.append(row)
            out.append({"turn": n, "actions": rows})
        return out

    def board(self):
        room = self.room
        out = {"name": self.name, "reply": self.reply}
        if room is None:
            out["phase"] = "no room"
            out["rooms"] = [{"room": r.id, "players": [r.members[p]["name"] for p in r.humans()],
                             "ai_seats": len(r.bots()), "time_limit": r.settings.get("time_limit"),
                             "max_turn": r.settings.get("max_turn")}
                            for r in self.hub.rooms.values()
                            if r.phase == "lobby" and not r.is_async and r.bots() and not r.counting_down()]
            return out
        out.update(room=room.id, players=[m["name"] for m in room.members.values()],
                   people=[room.members[p]["name"] for p in room.humans()])        # it can tell when someone leaves
        if room.phase in ("lobby", "starting") or room.turn < 1:
            out["phase"] = "waiting for the match"
            return out
        pid, role = self.seat(room), self.role(room)
        evil = role in ("criminal", IRENE)
        out["role"] = MORIARTY if role == "criminal" else "sherlock" if role == "detective" else role
        if evil or room.phase == "ended":
            out.update(villain=room.killer, target=room.target)
        if room.phase == "ended":
            out.update(phase="ended", winner=room.winner, history=self.history(room, room.member_index(pid)))
            return out
        t = self.current(room)
        v = self.view(room)
        if room.phase == "selection":
            out["phase"] = "deduction" if self.deducing(room) else "wait"
        else:
            out["phase"] = "orders" if t and room.taking_orders and not t["over"] else "wait"
        out.update(turn=room.turn, max_turn=room.settings.get("max_turn"))
        if out["phase"] == "orders":
            out.update(answer_before=time.strftime("%H:%M:%S", time.localtime(t["until"])),
                       orders_allowed=self.limit(room), final=t["final"],
                       your_orders=[{"character": o["pawnId"], "did": KINDS[o["type"]], "square": o["grid"]}
                                    for o in t["orders"] or []])
        weapons, foods = room.bot_knowledge(pid)
        # a match has dogs or the traitor, never both, and only the traitor is a witness
        threat = "traitor" if any(t.get("isWitness") for t in v.threats) else "dog"
        out.update(dark=v.dark, suspect=self.suspect, last_turn=bool(int(room.turn_ref.get("isLastTurn", 0) or 0)),
                   known_weapon_furniture=sorted(weapons), known_food_furniture=sorted(foods),
                   searched_furniture=sorted(room.searched),
                   # only Moriarty's side is told which ones are protected (it says who ordered the search)
                   fuse_boxes=[dict({"furniture": o, "square": s}, **({"protected": o not in v.breakable} if evil else {}))
                               for o, s in v.fuseboxes.items()],
                   # a leak hurts everyone in its room, not only on its square
                   gas_leaks=[{"id": i, "square": s, "hurts_room": v.squares.get(s)} for i, s in v.leaks],
                   tear_gas_squares=v.gassed,
                   dogs_or_traitor=[{"id": i, "kind": threat, "square": s} for i, s in v.dogs],
                   items_on_floor=[{"id": i, "square": s, "item": _item(ai.item_type(v, k))} for i, s, k in v.drops],
                   characters_your_teammates_claimed=sorted(room.claims["moriarty" if evil else "sherlock"]),
                   secret_passages=[{"id": i, "square": s} for i, s in v.byways])
        if role == "criminal" and room.irene_cmds:
            out["irene_asks_for"] = [c["pawn"] for c in room.irene_cmds]
        if role == "detective" and room.watson_suspect is not None:
            out["watson_suspects"] = room.watson_suspect
        rooms = {}
        for s, r in sorted(v.squares.items()):
            rooms.setdefault(r, []).append(s)
        out["rooms"] = {r: rooms[r] for r in sorted(rooms, key=lambda r: (r is None, r))}
        opts = self.options(room, v) if out["phase"] == "orders" else {}
        out["characters"] = {}
        for q in v.ids():
            p = v.pawns[q]
            out["characters"][q] = {
                "square": p.get("gridId"), "room": p.get("roomId"), "armed": bool(p.get("isHaveWeapon")),
                "carries": [_item(int(i.get("itemType", -1))) for i in p.get("itemList") or []],
                "hunger": ai.hungry(v, q), "injury": int(p.get("injureCount", 0) or 0), "critical": bool(p.get("isBlind")),
                "can_be_villain": bool(p.get("isKillerCandidate", 1)), "can_be_target": bool(p.get("isTargetCandidate", 1)),
                "options": {k: info for k, (info, _) in opts.get(q, {}).items()}}
        out["history"] = self.history(room, room.member_index(pid))
        return out

    def write(self):
        text = _dump(self.board())
        if text != self.written:
            tmp = self.path(BOARD + ".tmp")
            with open(tmp, "w", encoding="utf-8") as f:
                f.write(text)
            savefile.swap_in(tmp, self.path(BOARD))
            self.written = text

    # ---- orders.json
    async def read(self):
        try:
            st = os.stat(self.path(ORDERS))
            if (st.st_mtime_ns, st.st_size) == self.seen:
                return
            with open(self.path(ORDERS), encoding="utf-8-sig") as f:
                text = f.read()
        except OSError:                         # not there, or being written: the next look gets it
            return
        self.seen = (st.st_mtime_ns, st.st_size)
        try:
            msg = json.loads(text)
            if not isinstance(msg, dict):
                raise ValueError("it must be a JSON object")
            done = await self.take(msg)
            self.reply = {"ok": True, "message": done}
        except (ValueError, TypeError, KeyError) as e:
            self.reply = {"ok": False, "message": str(e)}
        self.reply["at"] = time.strftime("%H:%M:%S")

    async def take(self, msg):
        if msg.get("leave"):
            if self.room is not None and self.room.phase not in ("lobby", "ended"):
                raise ValueError("in a match: it can leave once it is over")
            await self.leave()
            return "left the room"
        if "room" in msg and "orders" not in msg and "accuse" not in msg:
            return await self.join(str(msg["room"]))
        room = self.room
        if room is None:
            raise ValueError("not in a room: join one first")
        if "orders" not in msg and "accuse" not in msg:
            raise ValueError("nothing to do: it needs room, orders, accuse or leave")
        if msg.get("turn") != room.turn:
            raise ValueError(f"this is turn {room.turn}: turn must say so")
        # both are checked before either is taken
        suspect = self.check_suspect(room, msg["accuse"]) if "accuse" in msg else None
        orders = self.check_orders(room, msg["orders"]) if "orders" in msg else None
        done = []
        if suspect is not None:
            self.suspect = suspect
            done.append(f"accuses {suspect}")
        if orders is not None:
            t = self.current(room)
            t["orders"], t["final"] = orders, bool(msg.get("final"))
            log.info("Room %s turn %s: %s (outside AI) -> %s%s", room.id, room.turn, self.name,
                     [(o["pawnId"], o["type"], o["grid"], o["targetId"]) for o in orders],
                     " (final)" if t["final"] else "")
            done.append(f"{len(orders)} orders" + (" (final)" if t["final"] else ""))
            room.plan_bots(room.turn_ref)       # the AIs on its side leave it those characters
            if t["final"]:
                asyncio.ensure_future(room.bot_announce(0))
                await room.check_phase_complete()
        elif self.deducing(room):
            self.accused = True
            await room.check_phase_complete()
        return ", ".join(done)

    def check_suspect(self, room, who):
        if not self.accuses(room):
            raise ValueError("only Sherlock's side accuses")
        if room.phase == "ended" or self.accused:
            raise ValueError("too late to accuse")
        if type(who) is not int or not self.possible_villain(room, who):
            raise ValueError("accuse must be the number of a character who can still be the villain")
        return who

    def check_orders(self, room, orders):
        t = self.current(room)
        if t is None or not room.taking_orders or t["over"]:
            raise ValueError("too late: this turn's orders are closed")
        if t["final"]:
            raise ValueError("this turn's orders were already final")
        if not isinstance(orders, list) or not all(isinstance(o, dict) for o in orders):
            raise ValueError("orders must be a list of {character, option}")
        n = self.limit(room)
        if len(orders) > n:
            raise ValueError(f"too many orders: this role gives {n}")
        opts, out = self.options(room), {}
        for o in orders:
            who, opt = o.get("character"), str(o.get("option"))
            if type(who) is not int or opt not in opts.get(who, {}):
                raise ValueError(f"character {who} cannot do {opt}")
            if who in out:
                raise ValueError(f"two orders for character {who}")
            out[who] = opts[who][opt][1]
        return list(out.values())

    # ---- the loop
    async def step(self):
        if self.room is not None and (self.hub.rooms.get(self.room.id) is not self.room or not self.seat(self.room)):
            self.room = None                    # the room closed, or the host gave the seat to someone else
        await self.read()
        if not self.off:                        # turned off meanwhile
            self.write()

    async def run(self):
        while not self.off:
            try:
                await self.step()
            except Exception:  # noqa: BLE001 - it must never stop the match
                log.exception("Outside AI player")
            await asyncio.sleep(POLL_SECONDS)
