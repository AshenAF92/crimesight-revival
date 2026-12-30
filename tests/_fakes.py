"""The stand-ins the match tests share: the server's saved data, a connected player and a way to run the server's
coroutines."""
import asyncio
import types

LOOP = asyncio.new_event_loop()


def run(coro):
    return LOOP.run_until_complete(coro)


class FakeStore:
    def __init__(self):
        self.users = {}
        self.sessions = {}
        self.path = "db.json"

    def user(self, pid):
        return self.users.setdefault(pid, {"name": pid, "match_count": 0})

    def save(self):
        pass


def session(pid):
    s = types.SimpleNamespace(player_id=pid, name=pid, subs={}, room=None, replay=None, watching=None, remote="",
                              ws=types.SimpleNamespace(closed=False))
    s.sub_for = lambda topic: None

    async def send(msg):
        pass
    s.send = send
    return s
