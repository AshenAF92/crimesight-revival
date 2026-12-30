"""
CRIMESIGHT Revival - stage creator stages in a room, shared like the mods.

Each player's launcher sends their active stages to the server (POST /revival/stages/offer) when its session starts
and whenever they change. A room has the stages of the players in it, the first to come in first, plus the server's
own (--stages-dir): _view(). A room that is locked uses its own copy of them (modlock.py). Outside a room a player
only sees their own (and the server's). On joining a room, its stages come with the rest of its mods (the game asks
first, sessions._join_check); players already inside get a newcomer's at once. A standalone server drops a player's
stages once they are gone, like their mods.

Each launcher gets its room's stages ready in its game and reports which it has (POST /revival/stages/have). A custom
stage is only played if ALL the players in the room have it exactly the same: if someone is missing it (or doesn't
have the plugin), the server picks a normal stage instead, just like it does with "Random". That way nobody is left
with a black screen. While someone is missing the chosen stage, the room doesn't allow starting: the player is marked
("loading scenario..." while their launcher downloads it, "scenario missing" if they can't have it).

A stage is the layout the creator saves (rooms, closed doors, passages, wild dogs, gas and exits): a small JSON. It
carries nothing from the game.
"""
import hashlib, json, os, re, threading, time

PREFIX = "Stage_CSR_"               # stage name in the game: Stage_CSR_<id>
MAX_STAGES = 20                     # each player's (the launcher's own limit for active stages)
MAX_ROOM_STAGES = 60                # a room's (a full room of players with their 20 each would be too many)
MAX_BYTES = 256 * 1024              # one player's stages, as sent
MAX_OFFERS = 256                    # players with stages at once
# "wolves" are the wild dog entrances (the game's code calls them wolves too: SpawnWolf, IsThreatWolf)
FIELDS = ("base", "rooms", "blocked", "byways", "wolves", "gas", "spawns")
SYNC_GRACE = 30                     # seconds to wait for a launcher to catch up
SLUG = re.compile(r"[a-z0-9-]{1,48}")


def layout_hash(layout):
    """Fingerprint of a layout (without the name): two players have the same stage if it matches."""
    core = {k: layout.get(k) for k in FIELDS}
    return hashlib.sha1(json.dumps(core, sort_keys=True, separators=(",", ":")).encode()).hexdigest()[:16]


def load_dir(path):
    """Stages from a folder (the .json files the launcher saves), for a dedicated server."""
    out = []
    if not path or not os.path.isdir(path):
        return out
    for fn in sorted(os.listdir(path)):
        if not fn.endswith(".json"):
            continue
        try:
            with open(os.path.join(path, fn), encoding="utf-8") as f:
                lay = json.load(f)
            if isinstance(lay, dict) and lay.get("rooms"):
                out.append({"id": PREFIX + fn[:-5], "name": lay.get("name") or fn[:-5], "layout": lay})
        except (OSError, ValueError):
            continue
    return out[:MAX_STAGES]


def clean(stages):
    """The valid stages of a list ([{"id", "name", "layout"}]), as {id: stage with its fingerprint}."""
    out = {}
    for s in list(stages or [])[:MAX_STAGES]:
        if not isinstance(s, dict):
            continue
        sid, lay = str(s.get("id") or ""), s.get("layout")
        if sid.startswith(PREFIX) and SLUG.fullmatch(sid[len(PREFIX):]) and isinstance(lay, dict):
            out[sid] = {"id": sid, "name": str(s.get("name") or sid[len(PREFIX):])[:60], "hash": layout_hash(lay),
                        "layout": lay}
    return out


class StageRoom:
    def __init__(self, stages=None, accept=True):
        self.lock = threading.Lock()
        self.accept = accept     # players' stages are taken (a dedicated server only takes them if told to)
        self.base = clean(stages)
        self.offers = {}         # player id -> {"player": name, "stages": {id: stage}}
        self.have = {}           # player id -> {id: fingerprint} their game has ready
        self.seen = {}           # player id -> the list (its key) they synced with
        self.live = set()        # players whose launcher can put stages in their game (hot reload)
        self.since = {}          # player id -> when we started waiting for them
        self.first = {}          # list key -> when it first came up (a launcher gets SYNC_GRACE to catch up)
        self._views = {}
        self.blocked = lambda key: False   # removed from the admin page (admin.py): "stage:<pid>:<id>:<fingerprint>"

    # ------------------------------------------------------------ what each room has
    def _view(self, pids, lock=None):
        """{id: stage} that those players see: the server's, then each player's in order (lock: the room's,
        modlock.RoomLock, whose copies count for the players it has). The same stage from two players is one; another
        one with an id already taken gets its fingerprint added, and one with a name already taken gets its player's
        name after it."""
        held = lock.players if lock is not None else {}
        offers = [held[p].stages if p in held else self.offers.get(p) for p in dict.fromkeys(pids)]
        sources = [(off["player"], off["stages"]) for off in offers if off]
        what = tuple((player, tuple((s["id"], s["hash"], s["name"]) for s in stages.values()))
                     for player, stages in sources)
        got = self._views.get(what)
        if got is not None:
            return got
        out, names = {}, set()
        sources.insert(0, ("", self.base))
        for player, stages in sources:
            for s in stages.values():
                if len(out) >= MAX_ROOM_STAGES:
                    break
                sid = s["id"]
                if sid in out and out[sid]["hash"] != s["hash"]:
                    sid = s["id"][:len(PREFIX) + 41] + "-" + s["hash"][:6]
                if sid in out:
                    continue                                 # the same stage, already there
                name = s["name"]
                if name.casefold() in names and player:
                    name = f"{name[:40]} ({player})"
                names.add(name.casefold())
                out[sid] = dict(s, id=sid, name=name)
        key = ""
        if out:
            pairs = sorted((s["id"], s["hash"]) for s in out.values())
            key = hashlib.sha1(json.dumps(pairs).encode()).hexdigest()[:16]
        now = time.time()
        if key and key not in self.first:
            if len(self.first) > 2000:                       # forget the oldest ones
                for k, _ in sorted(self.first.items(), key=lambda kv: kv[1])[:1000]:
                    del self.first[k]
            self.first[key] = now
        got = self._views[what] = (out, key)
        return got

    def key(self, pids, lock=None):
        """Fingerprint of the stage list those players see ("" if there are none)."""
        with self.lock:
            return self._view(pids, lock)[1]

    def layout(self, stage, pids, lock=None):
        """The layout of one of the stages those players see, or None."""
        with self.lock:
            return (self._view(pids, lock)[0].get(stage) or {}).get("layout")

    def summary(self, pids, lock=None):
        with self.lock:
            stages, key = self._view(pids, lock)
            lst = [{"id": s["id"], "name": s["name"], "hash": s["hash"]} for s in stages.values()]
        return {"hash": key, "list": lst} if lst else None

    def pack(self, pids, lock=None):
        with self.lock:
            stages, key = self._view(pids, lock)
            return {"hash": key, "stages": list(stages.values())}

    # ------------------------------------------------------------ the players' stages
    def offer(self, stages, player, pid):
        """A player's active stages (they replace the ones they sent before). Returns 'accepted' or 'ignored'."""
        if not self.accept or not pid:
            return "ignored"
        mine = {k: s for k, s in clean(stages).items() if not self.blocked(f"stage:{pid}:{k}:{s['hash']}")}
        with self.lock:
            if pid not in self.offers and len(self.offers) >= MAX_OFFERS:
                return "ignored"
            if mine:
                self.offers[pid] = {"player": str(player or "?")[:40], "stages": mine}
            else:
                self.offers.pop(pid, None)
            self._views = {}
        return "accepted"

    def offer_of(self, pid):
        """That player's stages now (a copy, for a room's lock), or None."""
        with self.lock:
            off = self.offers.get(pid)
            return off and {"player": off["player"], "stages": dict(off["stages"])}

    def owners(self):
        """The players it keeps something of: the stages they brought, or which ones their game has."""
        with self.lock:
            return set(self.offers) | set(self.have)

    def remove_stage(self, pid, sid):
        """Takes one stage out of a player's (admin page). Returns it, or None."""
        with self.lock:
            off = self.offers.get(pid)
            st = off and off["stages"].pop(sid, None)
            if off is not None and not off["stages"]:
                self.offers.pop(pid, None)
            if st:
                self._views = {}
            return st

    def drop_players(self, pids):
        """Drops these players' stages (they are gone). Returns the names of the players whose stages were removed."""
        with self.lock:
            gone = [p for p in pids if p in self.offers]
            names = [self.offers.pop(p)["player"] for p in gone]
            for p in pids:
                for d in (self.have, self.seen, self.since):
                    d.pop(p, None)
                self.live.discard(p)
            if gone:
                self._views = {}
            return names

    # ------------------------------------------------------------ who has them ready
    def report(self, player, have, seen=None, live=True):
        if not isinstance(have, dict):
            have = {}
        clean_have = {str(k): str(v)[:40] for k, v in list(have.items())[:MAX_ROOM_STAGES * 2]
                      if str(k).startswith(PREFIX)}
        with self.lock:
            player = str(player)
            self.have[player] = clean_have
            self.seen[player] = None if seen is None else str(seen)[:40]
            if live:
                self.live.add(player)
            else:
                self.live.discard(player)

    def can_get(self, player):
        """Their launcher can get a room's stages ready in their game (it said so)."""
        with self.lock:
            return str(player) in self.live

    def state(self, stage, player, pids, now=None, lock=None):
        """"ok": that player has the stage the players pids see (lock: their room's); "sync": their launcher is still
        catching up; "missing": they don't have it and won't (without the plugin, or not in that room's list)."""
        now = now or time.time()
        player = str(player)
        with self.lock:
            stages, key = self._view(pids, lock)
            mine = stages.get(stage)
            if mine is None:
                return "missing"                      # not in that room's list (whoever brought it has left)
            if self.have.get(player, {}).get(stage) == mine["hash"]:
                self.since.pop(player, None)
                return "ok"
            if self.seen.get(player) == key:
                return "missing"                      # already synced with this list and doesn't have it
            start = max(self.since.setdefault(player, now), self.first.get(key, 0))
            return "sync" if now - start < SYNC_GRACE else "missing"
