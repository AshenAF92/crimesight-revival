"""
CRIMESIGHT Revival - when a room's mods stop changing: stamps, avatars, 3D models and stages alike.

A match keeps what it started with, and a room with other people in it keeps what each player had when they came in
(their changes wait on the server, and show once the room unlocks or in the next one they go into):
  - alone in a room (AIs don't count), every change shows at once, until the countdown;
  - from the countdown until the room is back to waiting for players, everything is locked, alone too;
  - with other people there (or about to join), it is locked all the time. Someone who comes in brings theirs as they
    are at that moment; those of someone who leaves go with them.
Whoever comes back to a match or watches it gets the locked ones too. Having the other players' models off
(modelroom.only_own) is locked the same way, for those who watch too.

The players' offers (modroom, modelroom, stageroom) always have their latest version. A lock keeps its own copy of what
a room uses, so a player can change theirs, or be in another room with a newer version, in the meantime.
"""
import types


class RoomLock:
    def __init__(self, base_mods, base_models):
        self.base_mods, self.base_models = base_mods, base_models       # the server's own (the host's)
        self.players = {}        # player id -> what they brought: .mods, .models (offers) and .stages; .only_own: the others' models off
        self.watchers = {}       # spectator's id -> whether they have the players' models off


class ModLocks:
    def __init__(self, hub, mods, models, stages, joiners):
        """joiners(room): the players about to join it (server._joiners)."""
        self.hub, self.mods, self.models, self.stages, self.joiners = hub, mods, models, stages, joiners
        self.rooms = {}          # match.Room -> its RoomLock, while it is locked
        models.locked = lambda: list(self.rooms.values())      # their files stay, whatever happens to the offers

    def get(self, room):
        return self.rooms.get(room)

    def reason(self, room):
        """Why that room is locked, for its players' launchers: "room" (other people in it), "match" or ""."""
        lock = self.rooms.get(room)
        return "" if lock is None else "room" if len(lock.players) > 1 or len(room.people()) > 1 else "match"

    def update(self, room, starting=False):
        """Locks or unlocks that room, and the mods of whoever came in or left. starting: its match is about to."""
        people = room.people()
        pids = people + [p for p in self.joiners(room) if p not in people]
        playing = starting or room.phase != "lobby" or room.counting_down()
        lock = self.rooms.get(room)
        if not playing and len(pids) < 2:
            if lock is not None:
                del self.rooms[room]
                self._release(lock.players.values())
            return
        if lock is None:
            lock = self.rooms[room] = RoomLock(self.mods.own(), self.models.base)
        self._release([lock.players.pop(p) for p in list(lock.players) if p not in pids])
        for p in pids:
            # what they bring may still be on its way (it is locked once it is here, but a match doesn't wait for it)
            if p not in lock.players and (playing or not (self.mods.arriving(p) or self.models.arriving(p))):
                lock.players[p] = types.SimpleNamespace(mods=self.mods.offers_of(p), models=self.models.offers_of(p),
                                                        stages=self.stages.offer_of(p),
                                                        only_own=p in self.models.only_own)
        lock.watchers = {p: lock.watchers.get(p, p in self.models.only_own) for p in room.watchers}

    def update_all(self):
        """Every room (the server checks each second), and forgets the closed ones."""
        for room in list(self.rooms):
            if self.hub.rooms.get(room.id) is not room:
                self._release(self.rooms.pop(room).players.values())
        for room in list(self.hub.rooms.values()):
            self.update(room)

    def _release(self, held):
        """These copies are no longer used: their model files go, unless something else has them."""
        paths = [path for h in held for off in h.models for path in off["have"].values()]
        if paths:
            self.models.remove_unused(paths)

    # ------------------------------------------------------------ the admin page
    def held(self):
        """[(player id, what a room keeps of theirs)], every room's."""
        return [(p, h) for lock in list(self.rooms.values()) for p, h in list(lock.players.items())]

    def take_out(self, item):
        """Takes one thing removed from the admin page out of every room that keeps it (admin._take_out)."""
        for pid, h in self.held():
            if pid != item["pid"]:
                continue
            if item["kind"] == "mod":
                for off in h.mods:
                    off["mods"] = [m for m in off["mods"] if m["uid"] != item["uid"]]
                    off["uids"] = [u for u in off["uids"] if u != item["uid"]]
            elif item["kind"] == "models":
                gone = [off for off in h.models if off["oid"] == item["oid"]]
                h.models = [off for off in h.models if off["oid"] != item["oid"]]
                self._release([types.SimpleNamespace(models=gone)])
            elif item["kind"] == "stage" and h.stages:
                h.stages["stages"] = {k: s for k, s in h.stages["stages"].items()
                                      if k != item["id"] or s["hash"] != item["hash"]}
