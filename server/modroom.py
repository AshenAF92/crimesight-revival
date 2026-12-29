"""
CRIMESIGHT Revival - a room's mods: the host's plus the ones they accept from each player.

When joining, each player downloads the room's mods and, if they have mods of their own, offers them to the
host (POST /revival/mods/offer). The host's launcher takes them by itself if the host's game has hot reload on
(the BepInEx plugin), and they reach the room's players; without hot reload they are turned down. Everything
is temporary: it is deleted when the server closes.

On a dedicated server (no host to answer) the players' mods are ignored, unless it is started with
--accept-player-mods. Each room only uses its own players' mods (view); a standalone server (per_player) also
keeps each player's offer apart, without the host's say. The offers always have each player's latest version; a room
that is locked uses its own copy of them (modlock.py).
"""
import hashlib, logging, os, shutil, threading

import modpack

log = logging.getLogger("crimesight")
MAX_OFFERS = 64          # players with mods at once (one offer each; up to 24 MB each on disk)


class ModRoom:
    def __init__(self, mods=None, mods_dir=None, owner="", offers_dir=None, auto_accept=False, per_player=False):
        """mods: the host's, already loaded (only the kinds they have on). mods_dir: a dedicated server's own."""
        self.lock = threading.Lock()
        self.owner = owner or ""
        self.offers_dir = offers_dir
        self.auto_accept = auto_accept
        self.per_player = per_player
        self.pending = {}        # id -> {"player", "pid", "uids", "mods", "summary"}
        self.accepted = {}       # id -> the same (the host took them)
        self._views = {}         # what is in it (view) -> {"rs", "pack"}
        self._base = list(mods or [])        # the server's own (own)
        for f in modpack.list_folders(mods_dir):
            m = modpack.load_mod(f, self.owner)
            for err in m["errors"]:
                log.warning("Mod %s: %s", m["name"], err)
            self._base.append(m)
        self.blocked = lambda key: False     # removed from the admin page (admin.py): "mod:<pid>:<uid>"
        if offers_dir:
            shutil.rmtree(offers_dir, ignore_errors=True)
        self.rs = self._build()

    # ------------------------------------------------------------ the room's set
    def _build(self):
        loaded = list(self._base)
        for off in self.accepted.values():
            loaded += off["mods"]
        rs = modpack.room_set(loaded)
        self._views = {}
        if rs["hash"]:
            log.info("Room mods: %d stamps and %d avatars (%s)", len(rs["stamps"]), len(rs["avatars"]),
                     ", ".join(m["name"] for m in rs["mods"]))
        return rs

    def set_base(self, mods):
        """The host's mods changed (hot reload)."""
        with self.lock:
            self._base = list(mods)
            self.rs = self._build()
            return self.rs

    def view(self, pids, base=True, lock=None):
        """The mods these players see: those of the players given, and the server's own (the host's) if base. lock: the
        room's (modlock.RoomLock), whose copies count for the players it has.
        Returns {"rs", "pack"}; the pack is made the first time it is asked for (view_pack)."""
        with self.lock:
            held = lock.players if lock is not None else {}
            offers = [off for p in dict.fromkeys(pids) for off in (held[p].mods if p in held else self._live(p))]
            offers.sort(key=lambda off: off["oid"])
            own = (self._base if lock is None else lock.base_mods) if base else []
            # an offer keeps its id when the admin page takes a mod out of it
            key = id(own) if base else None, tuple((off["oid"], tuple(off["uids"])) for off in offers)
            got = self._views.get(key)
            if got is None:
                got = self._views[key] = {"rs": modpack.room_set(own + [m for off in offers for m in off["mods"]]),
                                          "pack": None}
            return got

    def _live(self, pid):
        return [dict(v, oid=k) for k, v in self.accepted.items() if v["pid"] == pid]

    def offers_of(self, pid):
        """What that player brings now (copies, for a room's lock)."""
        with self.lock:
            return self._live(pid)

    def own(self):
        """The server's own mods now (the host's; the list is never changed, a new one takes its place)."""
        with self.lock:
            return self._base

    def view_pack(self, pids, base=True, lock=None):
        got = self.view(pids, base, lock)
        with self.lock:
            if got["pack"] is None and got["rs"]["hash"]:
                got["pack"] = modpack.pack(got["rs"])
            return got["pack"]

    # ------------------------------------------------------------ the players' mods
    def offer(self, data, player, pid):
        """A player offers their mods. Returns 'pending', 'accepted', 'known' or 'ignored'.
        pid: their player id (none: refused, nobody could see them). A new offer replaces the one they made before."""
        if not self.offers_dir or not pid:
            return "ignored"
        # per_player: the same mods from two players are two offers (each one goes to its own player's rooms)
        oid = hashlib.sha1((pid.encode() if self.per_player else b"") + data).hexdigest()[:12]
        player = str(player or "?")[:40]
        with self.lock:
            # an offer the admin page took a mod out of ("cut") is looked at again: the mod may be allowed back now
            if oid in self.accepted and not self.accepted[oid].get("cut"):
                return "accepted"
            if oid in self.pending and not self.pending[oid].get("cut"):
                return "pending"
            mine = len(self._mine(self.pending, pid)) + len(self._mine(self.accepted, pid))
            if len(self.pending) + len(self.accepted) - mine >= MAX_OFFERS:
                return "ignored"
        folder = os.path.join(self.offers_dir, oid)
        shutil.rmtree(folder, ignore_errors=True)
        try:
            folders = modpack.unpack(data, folder)      # checks everything (raises ModError if it is not valid)
            mods = [modpack.load_mod(f) for f in folders]
        except Exception:
            shutil.rmtree(folder, ignore_errors=True)
            raise
        with self.lock:
            old_p, old_a = self._mine(self.pending, pid), self._mine(self.accepted, pid)
            if self.per_player:                  # what others bring doesn't count: they may be in another room
                have = {m["uid"] for m in self._base}
            else:
                have = {m["uid"] for m in self.rs["mods"]} - {u for k in old_a for u in self.accepted[k]["uids"]}
            cut = any(self.blocked(f"mod:{pid}:{m['uid']}") for m in mods)
            mods = [m for m in mods if m["uid"] not in have and (m["stamps"] or m["avatars"])
                    and not self.blocked(f"mod:{pid}:{m['uid']}")]
            self._drop([k for k in old_p + old_a if k != oid])   # the same offer looked at again: its folder is the new one
            self.pending.pop(oid, None)
            self.accepted.pop(oid, None)
            if not mods:
                shutil.rmtree(folder, ignore_errors=True)
                if old_a:
                    self.rs = self._build()
                return "known"
            summary = modpack.summary(modpack.room_set(mods))
            entry = {"player": player, "pid": pid, "uids": [m["uid"] for m in mods], "mods": mods, "summary": summary,
                     "cut": cut}
            if self.auto_accept or old_a:        # the host accepted what they brought before: this replaces it
                self.accepted[oid] = entry
                self.rs = self._build()
                return "accepted"
            self.pending[oid] = entry
            log.info("%s offers %d stamps and %d avatars", entry["player"], summary["stamps"], summary["avatars"])
            return "pending"

    @staticmethod
    def _mine(entries, pid):
        """The offers made by this player."""
        return [k for k, v in entries.items() if v["pid"] == pid]

    def _drop(self, oids):
        for k in oids:
            self.pending.pop(k, None)
            self.accepted.pop(k, None)
            shutil.rmtree(os.path.join(self.offers_dir, k), ignore_errors=True)

    def owners(self):
        """The player ids whose mods are in the room or waiting for the host."""
        with self.lock:
            return {v["pid"] for v in list(self.pending.values()) + list(self.accepted.values())}

    def drop_players(self, pids):
        """Drops these players' mods (they are gone). Returns the names of the players whose mods were removed."""
        with self.lock:
            oids = [k for k, v in list(self.pending.items()) + list(self.accepted.items()) if v["pid"] in pids]
            if not oids:
                return []
            names = sorted({(self.pending.get(k) or self.accepted[k])["player"] for k in oids})
            rebuild = any(k in self.accepted for k in oids)
            self._drop(oids)
            if rebuild:
                self.rs = self._build()
            return names

    def offers(self):
        """Every player's offer, for the admin page: [(id, entry, accepted)]."""
        with self.lock:
            return [(k, v, False) for k, v in self.pending.items()] + [(k, v, True) for k, v in self.accepted.items()]

    def remove_mod(self, oid, uid):
        """Takes one mod out of a player's offer (admin page). Returns the entry it was in, or None."""
        with self.lock:
            entry = self.pending.get(oid) or self.accepted.get(oid)
            if entry is None or uid not in entry["uids"]:
                return None
            entry["mods"] = [m for m in entry["mods"] if m["uid"] != uid]
            entry["uids"] = [u for u in entry["uids"] if u != uid]
            entry["cut"] = True
            accepted = oid in self.accepted
            if entry["mods"]:
                entry["summary"] = modpack.summary(modpack.room_set(entry["mods"]))
            else:
                self._drop([oid])
            if accepted:
                self.rs = self._build()
            return entry

    def pending_list(self):
        with self.lock:
            return [{"id": k, "player": v["player"], **v["summary"]} for k, v in self.pending.items()]

    def arriving(self, pid):
        """Whether that player's mods are still waiting for the host's launcher to take them."""
        with self.lock:
            return any(v["pid"] == pid for v in self.pending.values())

    def answer(self, oid, accept):
        with self.lock:
            entry = self.pending.pop(oid, None)
            if not entry:
                return self.rs
            if accept:
                self.accepted[oid] = entry
                self.rs = self._build()
            else:
                shutil.rmtree(os.path.join(self.offers_dir, oid), ignore_errors=True)
            return self.rs
