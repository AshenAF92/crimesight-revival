"""
CRIMESIGHT Revival - a room's 3D models and animations: the host's + each player's.

It works like the stamps (modroom.py), with one difference: models are heavy, so the guest doesn't
upload them when offering them. First it sends the list (POST /revival/models/offer); once the offer is accepted (the
host's launcher accepts it by itself when it has hot reload on), the guest uploads only the missing files (PUT /revival/models/upload/<offer>/<sha>). When they are
all there, they move into the room and each one downloads them (only the ones they don't have). The host's rule: the
guest's only fill the characters the host hasn't changed. Everything is temporary: when the server closes
it is deleted. Each room only uses its own players' models, the first one in the room first (view); a standalone
server (per_player) also keeps each player's offer apart.
"""
import hashlib, json, logging, os, random, shutil, threading

import modelpack

log = logging.getLogger("crimesight")
MAX_OFFERS = 64          # players with models at once (one offer each; up to 256 MB each on disk)


class ModelRoom:
    def __init__(self, offers_dir=None, auto_accept=False, per_player=False):
        self.lock = threading.Lock()
        self.offers_dir = offers_dir
        self.auto_accept = auto_accept
        self.per_player = per_player
        self._views = {}                       # ((offer ids), with the host's) -> model set
        self.base = modelpack.empty()          # the host's (with each file's path)
        self.pending = {}                      # id -> {"player", "ms"}
        self.accepted = {}                     # id -> {"player", "ms", "have": {sha: path}} (in order)
        self.disabled = set()                  # characters the host doesn't want to appear ("orig:<seat>" or id)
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

    def _parts(self, oids, base=True):
        parts = [self.base] if base else []
        for k in oids:
            off = self.accepted[k]
            if all(s in off["have"] for s in off["ms"]["files"]):          # only when all have arrived
                ms = dict(off["ms"])
                ms["files"] = {s: dict(f, path=off["have"][s]) for s, f in ms["files"].items()}
                parts.append(ms)
        return parts

    def _merge(self):
        self._views = {}
        ms = modelpack.merge(self._parts(list(self.accepted)))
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
            return next((off["have"][sha] for off in self.accepted.values() if sha in off["have"]), None)

    def view(self, pids, base=True):
        """The models these players see, each one's only filling the characters the ones before haven't changed (pids
        in the order they came into the room), after the host's if base."""
        with self.lock:
            oids = tuple(k for p in dict.fromkeys(pids) for k, v in self.accepted.items() if v["pid"] == p)
            if (oids, base) not in self._views:
                self._views[(oids, base)] = modelpack.merge(self._parts(oids, base))
            return self._views[(oids, base)]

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
        if not ms["hash"]:
            return "known", "", []
        # per_player: the same models from two players are two offers (each one goes to its own player's rooms)
        oid = hashlib.sha1(((pid + "/") if self.per_player else "").encode() +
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
            # nothing to contribute: what they bring is already in the room or the characters are already changed
            # (per_player: it always counts, in the rooms they play in)
            if not self.per_player and not self._adds(ms):
                return "known", oid, []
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

    def _adds(self, ms):
        if any(cid not in self.ms.get("chars", {}) for cid in ms.get("chars", {})):
            return True
        for slot in ms["swaps"]:
            if slot not in self.ms["swaps"]:
                return True
        for slot, kinds in ms["anims"].items():
            for kind in kinds:
                if kind not in self.ms["anims"].get(slot, {}):
                    return True
        return False

    def _known_files(self, ms):
        """Files of the offer already in the room (no need to upload them)."""
        have = {}
        for s in ms["files"]:
            f = self.ms["files"].get(s)
            if f and f.get("path"):
                have[s] = f["path"]
            else:
                for off in self.accepted.values():
                    if s in off["have"]:
                        have[s] = off["have"][s]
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

    def draw(self, disabled, must, pids):
        """Cast of a new match (the room asks for it when the countdown starts).
        disabled: the room's own Character Selection (None: the server's). pids: the room's players."""
        ms = self.view(pids)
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

    def _remove_unused(self, paths):
        """Deletes these uploaded files, except the ones an accepted offer uses (the host's own files are never here)."""
        used = {p for off in self.accepted.values() for p in off["have"].values()}
        for path in set(paths) - used:
            if os.path.dirname(path) == os.path.join(self.offers_dir, "files"):
                try:
                    os.remove(path)
                except OSError:
                    pass
