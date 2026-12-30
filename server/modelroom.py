"""
CRIMESIGHT Revival - a room's 3D models and animations: the host's + each player's.

It works like the stamps (modroom.py), with one difference: models are heavy, so the guest doesn't
upload them when offering them. First it sends the list (POST /revival/models/offer); once the offer is accepted (the
host's launcher accepts it by itself when it has hot reload on), the guest uploads only the missing files (PUT /revival/models/upload/<offer>/<sha>). When they are
all there, they move into the room and each one downloads them (only the ones they don't have). The host's rule: the
guest's only fill the characters the host hasn't changed. Everything is temporary: when the server closes
it is deleted. Each room only uses its own players' models, the first one in the room first (view), and each player's
offer is kept apart. A player can turn the other players' models off (only_own): what they see leaves them out, and
nothing changes for anyone else. A room that is locked uses its own copy of the offers (modlock.py), and their files
stay while it does.
"""
import hashlib, json, logging, os, random, shutil, threading

import modelpack

log = logging.getLogger("crimesight")
MAX_OFFERS = 64          # players with models at once (one offer each; up to 256 MB each on disk)


class ModelRoom:
    def __init__(self, offers_dir=None, auto_accept=False):
        self.lock = threading.Lock()
        self.offers_dir = offers_dir
        self.auto_accept = auto_accept
        self._views = {}                       # what is in it (view) -> model set
        self.locked = lambda: []               # the locked rooms' copies (modlock.RoomLock)
        self.base = modelpack.empty()          # the host's (with each file's path)
        self.pending = {}                      # id -> {"player", "ms"}
        self.accepted = {}                     # id -> {"player", "ms", "have": {sha: path}} (in order)
        self.disabled = set()                  # characters the host doesn't want to appear ("orig:<seat>" or id)
        self.only_own = set()                  # player ids with the other players' models turned off
        self.known = set()                     # new characters the host has already been shown
        self.rng = random.Random()
        self.blocked = lambda key: False       # removed from the admin page (admin.py): "models:<pid>:<offer id>"
        if offers_dir:
            shutil.rmtree(offers_dir, ignore_errors=True)
        self.ms = self._build()

    def _build(self):
        ms = self._merge()
        # New characters that come with another player's models start unticked in the Character Selection: the
        # host turns them on if they want them (before, every model mod joined the draw as soon as it arrived)
        for cid, c in ms.get("chars", {}).items():
            if cid not in self.known:
                self.known.add(cid)
                if cid not in self.base.get("chars", {}):
                    self.disabled.add(cid)
        return ms

    @staticmethod
    def _parts(offers, base=None):
        parts = [base] if base is not None else []
        for off in offers:
            if all(s in off["have"] for s in off["ms"]["files"]):          # only when all have arrived
                ms = dict(off["ms"])
                ms["files"] = {s: dict(f, path=off["have"][s]) for s, f in ms["files"].items()}
                parts.append(ms)
        return parts

    def _merge(self):
        self._views = {}
        ms = modelpack.merge(self._parts(self.accepted.values(), self.base))
        if ms["hash"]:
            s = modelpack.summary(ms)
            log.info("Room models: %d model(s) and %d animation(s), %.1f MB", s["models"], s["anims"], s["bytes"] / 1e6)
        return ms

    def set_base(self, ms):
        """The host's models (or their live changes). ms carries each file's local path."""
        with self.lock:
            self.base = ms or modelpack.empty()
            self.known |= set(self.base.get("chars", {}))     # the host's own: their saved Selector decides
            self.ms = self._build()
            return self.ms

    def path_of(self, sha):
        """Any file of the server's (also one that only some room uses)."""
        with self.lock:
            f = self.base["files"].get(sha) or self.ms["files"].get(sha)
            if f and f.get("path"):
                return f["path"]
            return self._offered(sha) or next((lock.base_models["files"][sha].get("path") for lock in self.locked()
                                               if sha in lock.base_models["files"]), None)

    def _offers(self):
        """Every accepted offer, also the ones only a locked room still uses."""
        return list(self.accepted.values()) + [off for lock in self.locked() for h in list(lock.players.values())
                                               for off in h.models]

    def _offered(self, sha):
        """That file, if some player uploaded it."""
        return next((off["have"][sha] for off in self._offers() if sha in off["have"]), None)

    def view(self, pids, base=True, lock=None, seen_by=None, host=False):
        """The models these players see, each one's only filling the characters the ones before haven't changed (pids
        in the order they came into the room), after the host's if base. lock: the room's (modlock.RoomLock), whose
        copies count for the players it has. seen_by: the player who sees them, who may have the other players' off
        (host: the server's own are theirs): then only theirs are left, and a new character of someone else's in the
        match looks to them like the original of its seat (which is never in it too: modelpack.draw)."""
        with self.lock:
            held = lock.players if lock is not None else {}
            offers = [off for p in dict.fromkeys(pids) for off in (held[p].models if p in held else self._live(p))]
            own = (self.base if lock is None else lock.base_models) if base else None
            if seen_by is not None and self._only_own(seen_by, lock):
                offers, own = [off for off in offers if off["pid"] == seen_by], own if host else None
            key = id(own) if own is not None else None, tuple(off["oid"] for off in offers)
            if key not in self._views:
                self._views[key] = modelpack.merge(self._parts(offers, own))
            return self._views[key]

    def _only_own(self, pid, lock):
        """Whether that player has the other players' models off (in a locked room, as they had it when they came in)."""
        if lock is not None and pid in lock.players:
            return lock.players[pid].only_own
        if lock is not None and pid in lock.watchers:
            return lock.watchers[pid]
        return pid in self.only_own

    def set_only_own(self, pid, on):
        """That player's launcher says whether they have the other players' models off."""
        (self.only_own.add if on else self.only_own.discard)(pid)

    def _live(self, pid):
        return [dict(v, oid=k) for k, v in self.accepted.items() if v["pid"] == pid]

    def offers_of(self, pid):
        """What that player brings now (copies, for a room's lock)."""
        with self.lock:
            return self._live(pid)

    def local(self):
        """The room's model set with this PC's paths (for the host's game)."""
        with self.lock:
            return {"hash": self.ms["hash"], "swaps": dict(self.ms["swaps"]),
                    "anims": {k: dict(v) for k, v in self.ms["anims"].items()},
                    "chars": {k: modelpack._char_copy(c) for k, c in self.ms.get("chars", {}).items()},
                    "files": {s: {"kind": f["kind"], "path": f["path"], "name": f.get("name", "")} for s, f in self.ms["files"].items()}}

    # ------------------------------------------------------------ the players' models
    def offer(self, meta, player, pid):
        """A player offers their models. Returns (state, id, files they have to upload).
        pid: their player id (none: refused, nobody could see them)."""
        if not self.offers_dir or not pid:
            return "ignored", "", []
        ms = modelpack.clean(meta)
        if not ms["hash"]:                       # they have none now: the ones they brought before go
            self.drop_players({pid})
            return "known", "", []
        # the same models from two players are two offers (each one goes to its own player's rooms)
        oid = hashlib.sha1((pid + "/").encode() +
                           json.dumps(modelpack.manifest(ms), sort_keys=True).encode()).hexdigest()[:12]
        player = str(player or "?")[:40]
        if self.blocked(f"models:{pid}:{oid}"):
            return "ignored", "", []
        with self.lock:
            if oid in self.accepted:
                return "accepted", oid, self._need(oid)
            if oid in self.pending:
                return "pending", oid, []
            # The same player offering something else (e.g. they left, renamed their character and came back): it
            # replaces what they offered before. Otherwise the old version stayed in the room (its characters were
            # "already in the room") with the old name. If the host had accepted them, the new one is accepted too.
            was = self._mine(self.accepted, pid)
            for k in self._mine(self.pending, pid):
                self.pending.pop(k, None)
            if was:
                have = self._known_files(ms)                # files already here (also the old offer's) aren't re-sent
                gone = [self.accepted.pop(k) for k in was]
                self.accepted[oid] = {"player": player, "pid": pid, "ms": ms, "have": have}
                self._remove_unused(p for off in gone for p in off["have"].values())
                self.ms = self._build()
                log.info("%s updates their models (already accepted)", player)
                return "accepted", oid, self._need(oid)
            if len(self.pending) + len(self.accepted) >= MAX_OFFERS:
                return "ignored", "", []
            entry = {"player": player, "pid": pid, "ms": ms}
            if self.auto_accept:
                self.accepted[oid] = dict(entry, have=self._known_files(ms))
                self.ms = self._build()
                return "accepted", oid, self._need(oid)
            self.pending[oid] = entry
            s = modelpack.summary(ms)
            log.info("%s offers %d model(s) and %d animation(s)", entry["player"], s["models"], s["anims"])
            return "pending", oid, []

    @staticmethod
    def _mine(entries, pid):
        """The offers made by this player."""
        return [k for k, v in entries.items() if v["pid"] == pid]

    def _known_files(self, ms):
        """Files of the offer already in the room (no need to upload them)."""
        have = {}
        for s in ms["files"]:
            f = self.ms["files"].get(s)
            path = (f and f.get("path")) or self._offered(s)
            if path:
                have[s] = path
        return have

    def _need(self, oid):
        off = self.accepted.get(oid)
        return [s for s in off["ms"]["files"] if s not in off["have"]] if off else []

    def state(self, oid):
        with self.lock:
            if oid in self.accepted:
                return "accepted", self._need(oid)
            if oid in self.pending:
                return "pending", []
            return "rejected", []

    def arriving(self, pid):
        """Whether that player's models are still on their way: waiting for the host's launcher to take them, or taken
        with files still being uploaded (the room only has them once every file is here)."""
        with self.lock:
            return any(v["pid"] == pid for v in self.pending.values()) or \
                any(v["pid"] == pid and self._need(k) for k, v in self.accepted.items())

    def pending_list(self):
        with self.lock:
            return [{"id": k, "player": v["player"], "pid": v["pid"], **modelpack.summary(v["ms"])}
                    for k, v in self.pending.items()]

    def answer(self, oid, accept):
        with self.lock:
            entry = self.pending.pop(oid, None)
            if entry and accept:
                self.accepted[oid] = dict(entry, have=self._known_files(entry["ms"]))
                self.ms = self._build()
            return self.ms

    def expect(self, oid, sha):
        """Size and type of the file that offer can upload (None if it isn't its turn)."""
        with self.lock:
            off = self.accepted.get(oid)
            if not off or sha not in off["ms"]["files"] or sha in off["have"]:
                return None
            f = off["ms"]["files"][sha]
            return f["size"], f["kind"]

    def upload_path(self, sha):
        d = os.path.join(self.offers_dir, "files")
        os.makedirs(d, exist_ok=True)
        return os.path.join(d, sha + ".glb")

    def refuse(self, oid):
        """A file of that offer didn't pass the check: the offer goes (nobody can use it without all its files), or the
        rooms would keep waiting for it (arriving). Their launcher offers their models again when they change them."""
        with self.lock:
            off = self.accepted.pop(oid, None)
            if off:
                self._remove_unused(off["have"].values())
                self.ms = self._build()

    def add_file(self, oid, sha, path):
        """A file of an accepted offer has arrived (and been checked)."""
        with self.lock:
            off = self.accepted.get(oid)
            if not off:                                  # the player left or changed their offer meanwhile
                self._remove_unused([path])
                return self.ms
            off["have"][sha] = path
            for other in self.accepted.values():         # another offer with the same file doesn't upload it either
                if sha in other["ms"]["files"]:
                    other["have"].setdefault(sha, path)
            self.ms = self._build()
            return self.ms

    # ------------------------------------------------------------ which characters can appear
    def set_disabled(self, ids):
        with self.lock:
            self.disabled = {str(i) for i in (ids or [])}
            return sorted(self.disabled)

    def unseen_off(self, disabled, seen, ms=None):
        """The unticked characters (of disabled) that whoever decides the Character Selection doesn't see in it, as they
        have the other players' models off: their choice leaves them as they are. seen: the characters they see; ms: the
        room's models (None: the server's)."""
        return (set(disabled) & set((ms or self.ms).get("chars", {}))) - set(seen)

    def turn_off(self, ids):
        """Unticks these characters in the Selection, leaving every other one as it is."""
        with self.lock:
            self.disabled |= {str(i) for i in ids}
            return sorted(self.disabled)

    def pool(self):
        """Every character that can appear (for the Character Selection) and whether they are enabled."""
        with self.lock:
            out = [{"id": "orig:" + k, "key": k, "role": "pawn", "enabled": "orig:" + k not in self.disabled}
                   for k in modelpack.PAWNS]
            chars = sorted(self.ms.get("chars", {}).items())
            for cid, c in chars:
                if c.get("role", "pawn") == "pawn":
                    out.append({"id": cid, "role": "pawn", "name": c.get("name", ""), "enabled": cid not in self.disabled})
            out.append({"id": modelpack.ORIG_TRAITOR, "key": modelpack.TRAITOR, "role": "traitor",
                        "enabled": modelpack.ORIG_TRAITOR not in self.disabled})
            for cid, c in chars:
                if c.get("role") == "traitor":
                    out.append({"id": cid, "role": "traitor", "name": c.get("name", ""), "enabled": cid not in self.disabled})
            return modelpack.fill_enabled(out)

    def draw(self, disabled, must, pids, lock=None):
        """Cast of a new match (the room asks for it when the countdown starts).
        disabled: the room's own Character Selection (None: the server's). pids, lock: the room's players and lock."""
        ms = self.view(pids, lock=lock)
        with self.lock:
            return modelpack.draw(ms, self.disabled if disabled is None else disabled, self.rng, must)

    def owners(self):
        """The player ids whose models are in the room or waiting for the host."""
        with self.lock:
            return {v["pid"] for v in list(self.pending.values()) + list(self.accepted.values())}

    def drop_players(self, pids):
        """Drops these players' models (they are gone), and the uploaded files no other offer uses. Returns the
        names of the players whose models were removed."""
        with self.lock:
            oids = [k for k, v in list(self.pending.items()) + list(self.accepted.items()) if v["pid"] in pids]
            if not oids:
                return []
            names = sorted({(self.pending.get(k) or self.accepted[k])["player"] for k in oids})
            gone = [self.accepted[k] for k in oids if k in self.accepted]
            for k in oids:
                self.pending.pop(k, None)
                self.accepted.pop(k, None)
            if gone:
                self._remove_unused(p for off in gone for p in off["have"].values())
                self.ms = self._build()
            return names

    def remove_unused(self, paths):
        """A locked room no longer uses these files (modlock.py)."""
        with self.lock:
            self._remove_unused(paths)

    def _remove_unused(self, paths):
        """Deletes these uploaded files, except the ones an accepted offer or a locked room uses (the host's own files
        are never here)."""
        used = {p for off in self._offers() for p in off["have"].values()}
        for path in set(paths) - used:
            if os.path.dirname(path) == os.path.join(self.offers_dir, "files"):
                try:
                    os.remove(path)
                except OSError:
                    pass
