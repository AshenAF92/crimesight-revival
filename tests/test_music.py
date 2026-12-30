"""The music (launcher/music.py, core.install_music): songs of any kind end up as 16-bit stereo with the same loudness, and
the bank has our own version of each piece, with a song or another of the game's, without touching the game's.
The game's bank here is a made-up one."""
import array
import json
import math
import os
import struct
import tempfile
import unittest
import wave
from unittest import mock

import _paths  # noqa: F401
import core
import i18n
import music

BUS = 2680856269


def u32(*v):
    return struct.pack("<%dI" % len(v), *v)


def obj(kind, number, data):
    return bytes([kind]) + u32(len(data) + 4, number) + data


def settings(volume, states=()):
    """A playlist's settings: its output, its volume and what it does in some scenes ([(group, [(state, what)])])."""
    out = b"\x06" + b"\0\0" + b"\0" + u32(BUS, 0) + b"\0" + b"\x01\0" + struct.pack("<f", volume) + b"\0" + b"\0" + b"\0" + u32(0)
    out += b"\0\0\x01\0\0\0" + b"\0" + bytes([len(states)])
    for group, them in states:
        out += u32(group) + b"\0" + bytes([len(them)]) + b"".join(u32(a, b) for a, b in them)
    return out + b"\0\0"


def playlist(number, segments, volume=-8.0, states=()):
    item = u32(0, 77, len(segments), 0) + b"\0" * 14
    items = item + b"".join(u32(s, 78, 0, 0xffffffff) + b"\0" * 14 for s in segments)
    return obj(music.PLAYLIST, number, settings(volume, states) + u32(len(segments), *segments) + b"rules" * 9
               + u32(1 + len(segments)) + items)


def segment(number, parent, track, ms):
    """Inside a playlist; or alone (parent 0), with its own output and volume."""
    start = b"\0" * 4 + u32(0, parent) + b"\0" * 14 if parent else settings(-9.0)
    return obj(music.SEGMENT, number, start + u32(1, track) + b"\0" * 31 + struct.pack("<d", ms) + b"\0" * 4)


def track(number, parent, song, ms):
    return obj(music.TRACK, number, b"\0" + u32(1) + struct.pack("<IBIIB", 0x40001, 2, song, 99, 0)
               + u32(1) + u32(0, song, 0) + struct.pack("<dddd", 0, 0, 0, ms) + b"\0" * 16 + u32(parent) + b"\0" * 20)


def action(number, kind, target, rest=b"\0\0\0\x04\x06\0"):
    return obj(music.ACTION, number, bytes([3, kind]) + u32(target) + rest)


def event(name, *actions):
    return obj(music.EVENT, music.number(name), bytes([len(actions)]) + u32(*actions))


def game_banks():
    """Every piece the launcher changes. The action phase has a second layer and its reactions, a theme is one
    segment, and the others have an intro and a part that repeats."""
    parts, n = [], 5000
    parts += [playlist(1000, [1001]), segment(1001, 1000, 1002, 90000.0), track(1002, 1001, 1003, 90000.0)]
    for piece in [p for m in music.MOMENTS.values() for p in m]:
        n += 20
        if piece == "bgm_title":
            target, extra = 1000, []
        elif piece.startswith("bgm_theme"):
            parts += [segment(n, 0, n + 6, 70000.0), track(n + 6, n, n + 7, 70000.0)]
            target, extra = n, []
        else:
            states = [(444, [(445, 446)])] if "action" in piece else [(555, [])] if piece == "bgm_home" else []
            parts += [playlist(n, [n + 6, n + 7], -5.0, states), segment(n + 6, n, n + 8, 8000.0), track(n + 8, n + 6, n, 8000.0),
                      segment(n + 7, n, n + 9, 60000.0), track(n + 9, n + 7, n + 1, 60000.0)]
            target, extra = n, []
            if "action" in piece:
                parts += [playlist(n + 1, [n + 6]), action(n + 2, music.PLAY, n + 1), action(n + 3, 0x12, 999, b"state")]
                extra = [n + 3, n + 2]
        parts += [action(n + 4, music.PLAY, target, b"\x01\x0f" + u32(4040) + b"\0\x04" + u32(1)), action(n + 5, music.STOP, target)]
        parts += [event("Play_" + piece, *([extra[0], n + 4, extra[1]] if extra else [n + 4])), event("Stop_" + piece, n + 5)]
    parts += [action(4000, music.STOP, 1000), event("Stop_bgm_credit_roll_cancel", 4000)]
    head, body = u32(music.BANK_VERSION, 1, 2, 3), u32(len(parts)) + b"".join(parts)
    return b"BKHD" + u32(len(head)) + head + b"HIRC" + u32(len(body)) + body


def write_song(path, rate=44100, channels=2, width=2, seconds=2.0, loud=9000):
    pcm = array.array("h")
    for i in range(int(rate * seconds)):
        pcm.extend([int(loud * math.sin(2 * math.pi * 500 * i / rate))] * channels)
    data = pcm.tobytes()
    if width == 3:
        wide = bytearray(len(data) // 2 * 3)
        wide[1::3], wide[2::3] = data[0::2], data[1::2]
        data = bytes(wide)
    with wave.open(path, "wb") as f:
        f.setnchannels(channels)
        f.setsampwidth(width)
        f.setframerate(rate)
        f.writeframes(data)


class Folder(unittest.TestCase):
    def setUp(self):
        d = tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.dir = d.name

    def path(self, *name):
        return os.path.join(self.dir, *name)


class Songs(Folder):
    def convert(self, name="a.wav", **kw):
        write_song(self.path(name), **kw)
        made = music.convert(self.path(name), self.path("a.wem"))
        with open(self.path("a.wem"), "rb") as f:
            data = f.read()
        self.assertEqual(len(data), made["size"])
        self.assertEqual(data[:4] + data[8:12], b"RIFFWAVE")
        self.assertEqual(struct.unpack_from("<I", data, 4)[0], len(data) - 8)
        at = data.index(b"data") + 8
        self.assertEqual(struct.unpack_from("<I", data, at - 4)[0], len(data) - at)
        return made, array.array("h", data[at:]), struct.unpack_from("<HHI", data, 20)

    def test_every_kind_is_the_same_sound(self):
        want = None
        for kw in ({}, {"channels": 1}, {"width": 3}):
            made, pcm, (tag, channels, rate) = self.convert(**kw)
            self.assertEqual((tag, channels, rate, made["ms"]), (0xFFFE, 2, 44100, 2000.0), kw)
            self.assertEqual(pcm[0::2], pcm[1::2], kw)
            want = want or pcm
            self.assertEqual(pcm, want, kw)

    def test_all_as_loud(self):
        loud, quiet = self.convert(loud=30000)[0]["gain"], self.convert(loud=15000)[0]["gain"]
        self.assertAlmostEqual(quiet - loud, 6.0, delta=0.15)
        self.assertEqual(self.convert(loud=100)[0]["gain"], 0.0)           # never turned up: it could distort

    def test_loud_on_one_side(self):
        with wave.open(self.path("side.wav"), "wb") as f:
            f.setparams((2, 2, 44100, 0, "NONE", None))
            f.writeframes(struct.pack("<4h", 0, 20000, 0, -20000) * 44100)
        self.assertLess(music.convert(self.path("side.wav"), self.path("a.wem"))["gain"], -10)

    def test_any_name(self):
        self.assertEqual(self.convert("canción 日本.wav")[0]["ms"], 2000.0)

    def test_what_cant_be_used(self):
        with open(self.path("fake.mp3"), "w") as f:
            f.write("not a song")
        write_song(self.path("short.wav"), seconds=0.2)
        write_song(self.path("ok.wav"))
        for name, why in (("fake.mp3", "bad"), ("short.wav", "bad"), ("ok.wav", "long")):
            with mock.patch.object(music, "MAX_MINUTES", 0.01 if why == "long" else 20), self.assertRaisesRegex(ValueError, why):
                music.convert(self.path(name), self.path("x.wem"))
        self.assertEqual([f for f in os.listdir(self.dir) if "wem" in f], [])


class Game(Folder):
    def setUp(self):
        super().setUp()
        self.game = self.path("game")
        os.makedirs(music.banks_dir(self.game))
        with open(os.path.join(music.banks_dir(self.game), "a.bnk"), "wb") as f:
            f.write(game_banks())


class Bank(Game):
    SONG = {"id": 123456789, "ms": 24000.0, "size": 4321, "gain": -7.5}

    def setUp(self):
        super().setUp()
        self.theirs, _ = music.read_game(self.game)
        data = music.build(self.game, "csr_x", dict.fromkeys(music.MOMENTS, self.SONG))
        os.makedirs(music.banks_dir(self.path("ours")))
        with open(os.path.join(music.banks_dir(self.path("ours")), "b.bnk"), "wb") as f:
            f.write(data)
        self.count = struct.unpack_from("<I", data, data.index(b"HIRC") + 8)[0]
        self.ours, _ = music.read_game(self.path("ours"))

    def list_of(self, piece):
        for a in music._actions(self.ours, "csr_x_Play_" + piece):
            if a[5] == music.PLAY:
                return self.ours[struct.unpack_from("<I", a, 6)[0]][1]

    def test_nothing_is_shared_with_the_game(self):
        self.assertEqual(self.count, len(self.ours), "a number is repeated")
        self.assertFalse(set(self.ours) & set(self.theirs))

    def test_every_event_is_there(self):
        events = music.events(music.MOMENTS)
        self.assertIn("Stop_bgm_credit_roll_cancel", events)
        for e in events:
            self.assertIn(music.number(music.renamed("csr_x", e)), self.ours, e)

    def test_one_song_that_loops(self):
        for piece in [p for m in music.MOMENTS.values() for p in m]:
            plays = [a for a in music._actions(self.ours, "csr_x_Play_" + piece) if a[5] == music.PLAY]
            self.assertEqual(len(plays), 1, piece)
            self.assertEqual(plays[0][10:], b"\0\0\0\x04" + u32(music.number("csr_x")), piece)          # at once, from our bank
            d = self.list_of(piece)
            at, count, start, n = music._playlist_parts(d)
            self.assertEqual((count, n), (1, 2), piece)
            self.assertEqual(struct.unpack_from("<H", d, start + 16)[0], 0, piece)                      # 0: for ever
            seg = struct.unpack_from("<I", d, at + 4)[0]
            tracks = [x for k, x in self.ours.values() if k == music.TRACK and u32(seg) in x]
            self.assertEqual(len(tracks), 1, piece)
            self.assertIn(u32(123456789, 4321), tracks[0])
            self.assertIn(struct.pack("<d", 24000.0), tracks[0])
            self.assertIn(struct.pack("<d", 24000.0), self.ours[seg][1])
            stops = music._actions(self.ours, "csr_x_Stop_" + piece)
            self.assertEqual([a[6:10] for a in stops], [d[:4]], piece)

    def test_volume_and_reactions(self):
        for piece, groups in (("bgm_home", []), ("bgm_phase_action_day_1st", [(444, [(445, 446)])]), ("bgm_title", [])):
            d = self.list_of(piece)
            self.assertEqual(d[4:music._playlist_parts(d)[0]], settings(-7.5, groups), piece)
        kinds = [a[5] for a in music._actions(self.ours, "csr_x_Play_bgm_phase_action_day_1st")]
        self.assertEqual(kinds, [0x12, music.PLAY])                      # what it sets stays; the second layer goes

    def test_another_of_the_games_pieces(self):
        for piece in music.PIECES:
            data = music.build(self.game, "csr_y", {m: {"piece": piece} for m in music.MOMENTS})
            with open(os.path.join(music.banks_dir(self.path("ours")), "b.bnk"), "wb") as f:
                f.write(data)
            ours, _ = music.read_game(self.path("ours"))
            self.assertEqual(struct.unpack_from("<I", data, data.index(b"HIRC") + 8)[0], len(ours), "a number is repeated")
            self.assertFalse(set(ours) & set(self.theirs))
            number = struct.unpack_from("<I", next(a for a in music._actions(self.theirs, "Play_" + piece) if a[5] == music.PLAY), 6)[0]
            kind, theirs = self.theirs[number]
            alone = kind == music.SEGMENT
            segments = [number] if alone else self.inside(theirs)
            for event in [p for m in music.MOMENTS.values() for p in m]:
                play = next(a for a in music._actions(ours, "csr_y_Play_" + event) if a[5] == music.PLAY)
                d = ours[struct.unpack_from("<I", play, 6)[0]][1]
                self.assertEqual(music._volume(d), 0.0 if alone else music._volume(theirs), piece)
                self.assertEqual(len(self.inside(d)), len(segments), piece)
                for old, new in zip(segments, self.inside(d)):
                    old, new = self.theirs[old][1], ours[new][1]
                    at = music._output(new)
                    self.assertEqual(new[4:at + 8], b"\0" * (at - 4) + u32(0) + d[:4])         # it goes out through our playlist
                    self.assertEqual(music._volume(new), music._volume(old))
                    self.assertEqual(new[-12:], old[-12:])                                     # its length
                    (_, a), = music._tracks(self.theirs, struct.unpack_from("<I", old)[0])
                    (_, b), = music._tracks(ours, struct.unpack_from("<I", new)[0])
                    self.assertEqual(a[4:-24], b[4:-24], piece)                                # the same file of the game
                    self.assertIn(b[:4], new)

    @staticmethod
    def inside(d):
        at, count, _, _ = music._playlist_parts(d)
        return struct.unpack_from("<%dI" % count, d, at + 4)

    def test_every_piece_can_be_used(self):
        every = {p for m in music.MOMENTS.values() for p in m}
        self.assertEqual(every - set(music.PIECES), {"bgm_home", "bgm_result_draw_lose"})       # the same music as another
        for piece, (moment, _) in music.PIECES.items():
            self.assertIn(piece, music.MOMENTS[moment])

    def test_another_format(self):
        path = os.path.join(music.banks_dir(self.game), "a.bnk")
        with open(path, "r+b") as f:
            f.seek(8)
            f.write(u32(140))
        with self.assertRaises(ValueError):
            music.read_game(self.game)


class Install(Game):
    def setUp(self):
        super().setUp()
        self.picks = {}
        self.live = self.path("live", "music")
        for name, value in (("mods_dir", lambda: self.path("mods")), ("live_mode", lambda g: True), ("live_dir", lambda g: self.path("live")),
                            ("load_config", lambda: {"music": dict(self.picks)}), ("music_issues", {})):
            p = mock.patch.object(core, name, value)
            p.start()
            self.addCleanup(p.stop)
        write_song(os.path.join(core.music_dir(), "one.wav"))
        write_song(os.path.join(core.music_dir(), "two.wav"), loud=20000)

    def index(self):
        with open(os.path.join(self.live, "music.json"), encoding="utf-8") as f:
            return json.load(f)

    def test_nothing_picked_leaves_nothing(self):
        self.assertFalse(core.install_music(self.game))
        self.assertFalse(os.path.exists(self.live))

    def test_pick_change_and_remove(self):
        self.picks.update(title="one.wav", results="one.wav")
        self.assertTrue(core.install_music(self.game))
        first = self.index()
        self.assertEqual(len(first["songs"]), 1)                         # the same song once
        self.assertIn("Play_bgm_theme_irene", first["events"])
        self.assertEqual(len(os.listdir(self.live)), 3)
        with mock.patch.object(music, "convert", side_effect=AssertionError), mock.patch.object(music, "build", side_effect=AssertionError):
            self.assertFalse(core.install_music(self.game))              # nothing to do again
        self.picks["title"] = "two.wav"
        self.assertTrue(core.install_music(self.game))
        self.assertNotEqual(self.index()["bank"], first["bank"])
        self.assertEqual(len(os.listdir(self.live)), 4)
        self.picks.clear()
        self.assertTrue(core.install_music(self.game))
        self.assertEqual(self.index(), {"bank": "", "events": [], "songs": {}})
        self.assertEqual(os.listdir(self.live), ["music.json"])

    def test_the_games_music_needs_no_files(self):
        self.picks.update(title="bgm_credit_roll", final="one.wav")
        with mock.patch.object(music, "convert", wraps=music.convert) as convert:
            self.assertTrue(core.install_music(self.game))
        self.assertEqual(convert.call_count, 1)
        self.assertEqual(core.music_picks(), {"title": "bgm_credit_roll", "final": "one.wav"})
        self.assertIn("Play_bgm_home", self.index()["events"])
        self.assertEqual(len(self.index()["songs"]), 1)
        self.assertEqual(len(os.listdir(self.live)), 3)                  # the song, the bank and the index
        self.assertFalse(core.install_music(self.game))

    def test_a_song_that_cant_be_read(self):
        with open(os.path.join(core.music_dir(), "bad.mp3"), "w") as f:
            f.write("no")
        self.picks.update(title="bad.mp3", final="one.wav", action="gone.mp3", other="one.wav")
        self.assertTrue(core.install_music(self.game))
        self.assertEqual(self.index()["events"], ["Play_bgm_phase_final_turn", "Stop_bgm_phase_final_turn"])
        self.assertEqual(core.music_issues, {"bad.mp3": i18n.t("music_bad"), "one.wav": None})

    def test_adding_a_song(self):
        write_song(self.path("one.wav"), loud=500)
        self.assertEqual(core.add_song(self.path("one.wav")), "one (2).wav")      # another song with the same name
        self.assertEqual(core.add_song(self.path("one.wav")), "one (2).wav")      # the same one again
        self.assertEqual(core.songs(), ["one (2).wav", "one.wav", "two.wav"])
        with self.assertRaises(ValueError):
            core.add_song(self.path("notes.txt"))


class Window(unittest.TestCase):
    def test_a_running_session_still_sees_your_changes(self):
        """A session reads the window's own settings: picking music must not leave it with old ones, nor be undone by the
        next change saved."""
        import webapp
        with tempfile.TemporaryDirectory() as tmp, mock.patch.object(core, "app_dir", lambda: tmp):
            api = webapp.Api()
            session = api._cfg
            api.music_set("title", "bgm_credit_roll")
            api.discord_presence(False)
            self.assertIs(session.get("discord_presence"), False)
            self.assertEqual(core.music_picks(), {"title": "bgm_credit_roll"})


class Texts(unittest.TestCase):
    def test_every_moment_has_a_name(self):
        named = {"sherlock", "moriarty", "irene", "watson"}
        for lang in i18n.LANGS:
            for moment in set(music.MOMENTS) - named:
                self.assertIn("music_" + moment, i18n.S[lang])


if __name__ == "__main__":
    unittest.main()
