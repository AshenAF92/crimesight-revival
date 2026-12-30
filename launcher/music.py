"""Other music in place of the game's: a song of yours, turned into a file the game's sound engine (Wwise) can play, or
another of the game's own pieces. Here is also the small bank that says when. No game file is changed: the plugin loads
this bank next to the game's own ones and asks for its events instead of the originals (CrimeSightRevivalMusic.cs).

The bank is made from the player's own copy of the game: each piece keeps the original's output, fades and the way it reacts
to the scenes, with the other music inside, repeating."""
import array
import glob
import math
import operator
import os
import struct

BANK_VERSION = 135                      # the sound engine's format of this game
VERSION = 1                             # of the converted songs: a higher one converts them again
MAX_MINUTES = 20                        # they aren't compressed: about 11 MB per minute
LEVEL = -22.0                           # how loud every song ends up, in dB: about as loud as the game's own music
EXTS = (".mp3", ".ogg", ".flac", ".wav")

# The moments that can be changed and the game's music in each. The jingles and the music of the intro, the tutorial's video
# and the turn change stay: they are timed to their scenes.
MOMENTS = {
    "title": ("bgm_title", "bgm_home", "bgm_home_m"),
    "sherlock": ("bgm_phase_command_sherlock",),
    "moriarty": ("bgm_phase_command_moriarty",),
    "irene": ("bgm_phase_command_irene",),
    "watson": ("bgm_phase_command_watson",),
    "action": ("bgm_phase_action_day_1st", "bgm_phase_action_day_2nd", "bgm_phase_action_day_final"),
    "final": ("bgm_phase_final_turn",),
    "deduction": ("bgm_phase_reasoning_sherlock", "bgm_phase_reasoning_moriarty", "bgm_phase_reasoning_moriarty2"),
    "results": ("bgm_phase_reasoning", "bgm_result_draw_lose", "bgm_theme_sherlock", "bgm_theme_moriarty", "bgm_theme_irene",
                "bgm_theme_watson"),
    "credits": ("bgm_credit_roll",),
}
# The game's music that can be put in another moment: whose it is, and which one if that moment has several. The home music
# isn't here: it's the title's.
PIECES = {
    "bgm_title": ("title", ""), "bgm_home_m": ("title", "moriarty"),
    "bgm_phase_command_sherlock": ("sherlock", ""), "bgm_phase_command_moriarty": ("moriarty", ""),
    "bgm_phase_command_irene": ("irene", ""), "bgm_phase_command_watson": ("watson", ""),
    "bgm_phase_action_day_1st": ("action", "1"), "bgm_phase_action_day_2nd": ("action", "2"),
    "bgm_phase_action_day_final": ("action", "3"), "bgm_phase_final_turn": ("final", ""),
    "bgm_phase_reasoning_sherlock": ("deduction", "sherlock"), "bgm_phase_reasoning_moriarty": ("deduction", "moriarty"),
    "bgm_phase_reasoning_moriarty2": ("deduction", "moriarty 2"),
    "bgm_phase_reasoning": ("results", ""), "bgm_theme_sherlock": ("results", "sherlock"),
    "bgm_theme_moriarty": ("results", "moriarty"), "bgm_theme_irene": ("results", "irene"),
    "bgm_theme_watson": ("results", "watson"), "bgm_credit_roll": ("credits", ""),
}
STOPS = {"bgm_credit_roll": ("bgm_credit_roll_cancel",)}       # other ways the game stops that music

ACTION, EVENT, SEGMENT, TRACK, PLAYLIST = 3, 4, 10, 11, 13     # kinds of object in a bank
PLAY, STOP = 0x04, 0x01                                        # kinds of action


def number(name):
    """The sound engine's number for a name: 32-bit FNV-1 of it in lowercase (Rejoin.WwiseId in the plugin)."""
    h = 2166136261
    for c in name.lower().encode("utf-8"):
        h = (h * 16777619) & 0xffffffff ^ c
    return h


def _u32(*values):
    return struct.pack("<%dI" % len(values), *values)


def _at(data, pos):
    return struct.unpack_from("<I", data, pos)[0]


# ---------------------------------------------------------------- songs
def _pcm16(data, fmt_float, size, channels):
    """A piece of decoded sound as 16-bit stereo."""
    if fmt_float:
        out = array.array("h", (max(-32768, min(32767, int(v * 32767))) for v in array.array("f", data)))
    elif size == 2:
        out = array.array("h", data)
    else:                                                      # 8, 24 or 32 bits: the two highest bytes of each value
        b = bytearray(len(data) // size * 2)
        b[1::2] = data[size - 1::size]
        if size > 1:
            b[0::2] = data[size - 2::size]
        out = array.array("h", bytes(b))
    if channels == 2:
        return out
    both = array.array("h", bytes(len(out) // channels * 4))
    both[0::2] = out[0::channels]
    both[1::2] = out[(1 if channels > 1 else 0)::channels]
    return both


def _loudness(blocks):
    """Loudness in dB of a song from the average power of its pieces, without counting the quiet parts."""
    loud = [p for p in blocks if p > 1e-7]
    if not loud:
        return None
    gate = sum(loud) / len(loud) / 10
    loud = [p for p in loud if p > gate]
    return 10 * math.log10(sum(loud) / len(loud))


def convert(src, dst):
    """Writes the song src as a .wem (dst). Gives {"ms", "size", "gain"}: its length, the file's size and how much to turn it
    down to be as loud as the rest. ValueError("long") if it lasts too much, ValueError("bad") if it isn't a song."""
    import fmod_toolkit.fmod as toolkit                        # it already comes with the launcher, for the game's sounds
    fmod = toolkit.pyfmodex
    from pyfmodex.exceptions import FmodError
    system = fmod.System()
    part = dst + ".part"
    try:
        system.output = fmod.enums.OUTPUTTYPE.NOSOUND_NRT      # nothing is played: it also works without speakers
        system.init(1)
        mode = fmod.flags.MODE
        sound = system.create_sound(os.path.abspath(src), mode.OPENONLY | mode.ACCURATETIME)
        try:
            info, rate = sound.format, int(sound.default_frequency)
            is_float, size = info.format == fmod.enums.SOUND_FORMAT.PCMFLOAT, info.bits // 8
            step = size * info.channels
            total = sound.get_length(fmod.enums.TIMEUNIT.PCM)
            if total > MAX_MINUTES * 60 * rate:
                raise ValueError("long")
            if not size or total < rate:                       # not even a second
                raise ValueError("bad")
            blocks, frames = [], 0
            with open(part, "wb") as f:
                f.write(_wem_head(rate, 0))
                while frames < total:
                    want = min(rate // 2, total - frames) * step       # half a second; asking past the end is an error
                    try:
                        data, got = sound.read_data(want)
                    except FmodError as e:
                        if e.result == fmod.enums.RESULT.FILE_EOF:
                            break
                        raise
                    data = data[:getattr(got, "value", got) // step * step]
                    if not data:
                        break
                    pcm = _pcm16(data, is_float, size, info.channels)
                    f.write(pcm.tobytes())
                    frames += len(pcm) // 2
                    some = pcm[::15]                           # a few are enough to measure it (from both sides)
                    blocks.append(sum(map(operator.mul, some, some)) / len(some) / 32768 ** 2)
                if not frames:
                    raise ValueError("bad")
                f.seek(0)
                f.write(_wem_head(rate, frames))
        finally:
            sound.release()
    except (FmodError, ValueError) as e:
        if os.path.isfile(part):
            os.remove(part)
        raise ValueError("long" if str(e) == "long" else "bad") from e
    finally:
        system.release()
    os.replace(part, dst)
    level = _loudness(blocks)
    return {"ms": frames * 1000 / rate, "size": os.path.getsize(dst),
            "gain": round(min(0.0, LEVEL - level), 1) if level is not None else 0.0}


def _wem_head(rate, frames):
    fmt = struct.pack("<HHIIHHHHI", 0xFFFE, 2, rate, rate * 4, 4, 16, 6, 0, 0x3102)     # 16-bit stereo, the engine's way
    size = frames * 4
    return (b"RIFF" + _u32(4 + 8 + len(fmt) + 8 + size) + b"WAVEfmt " + _u32(len(fmt)) + fmt + b"data" + _u32(size))


# ---------------------------------------------------------------- the bank
def banks_dir(game_dir):
    return os.path.join(game_dir, "CrimeSight_Data", "StreamingAssets", "Audio", "GeneratedSoundBanks", "Windows")


def read_game(game_dir):
    """The objects of the game's banks: ({number: (kind, data)}, the start of a bank)."""
    objects, head = {}, None
    for path in sorted(glob.glob(os.path.join(glob.escape(banks_dir(game_dir)), "*.bnk"))):
        with open(path, "rb") as f:
            b = f.read()
        p = 0
        while p + 8 <= len(b):
            tag, n = b[p:p + 4], _at(b, p + 4)
            d = b[p + 8:p + 8 + n]
            p += 8 + n
            if tag == b"BKHD":
                if _at(d, 0) != BANK_VERSION:
                    raise ValueError("other bank version")
                head = head or d
            elif tag == b"HIRC":
                q = 4
                for _ in range(_at(d, 0)):
                    size = _at(d, q + 1)
                    objects[_at(d, q + 5)] = (d[q], d[q + 5:q + 5 + size])
                    q += 5 + size
    if not objects:
        raise ValueError("no banks")
    return objects, head


def _actions(objects, event):
    d = objects[number(event)][1]
    return [objects[i][1] for i in struct.unpack_from("<%dI" % d[4], d, 5)]


def _playlist_parts(d):
    """(where its pieces are listed, how many, where its order starts, how many in it)."""
    n = next(k for k in range(1, 60) if _at(d, len(d) - 30 * k - 4) == k)
    start = len(d) - 30 * n
    segments = {_at(d, start + 30 * k) for k in range(n)} - {0}
    at = next(q for q in range(4, start) if _at(d, q) == len(segments)
              and {_at(d, q + 4 + 4 * k) for k in range(len(segments))} == segments)
    return at, len(segments), start, n


def _output(d):
    """Where it says the output and the parent of a piece."""
    return 5 + 2 + ((1 + 7 * d[6]) if d[6] else 0) + 1         # after the effects


def _volume(d):
    """How loud the game has it, in dB."""
    p = _output(d) + 9
    n = d[p]
    return dict(zip(d[p + 1:p + 1 + n], struct.unpack_from("<%df" % n, d, p + 1 + n))).get(0, 0.0)


def _settings(d, gain):
    """The playlist's settings (the start of d, up to its pieces) with another volume, in dB. The scenes it reacts to stay
    (it goes quiet in some of them), but a reaction with nothing in it goes: the home music has one that the game only
    knows once it is on the home screen, and the engine refuses the whole bank if it's loaded before."""
    p = _output(d) + 9
    n = d[p]
    values = dict(zip(d[p + 1:p + 1 + n], struct.iter_unpack("<4s", d[p + 1 + n:p + 1 + 5 * n])))
    values[0] = (struct.pack("<f", gain),)
    out = d[:p] + bytes([len(values)]) + bytes(sorted(values)) + b"".join(values[k][0] for k in sorted(values))
    p += 1 + 5 * n
    q = p + 1 + 9 * d[p]                                       # random ranges
    q += 1 + (1 if d[q] & 3 == 3 else 0)                       # position in 3D
    q += 1 + (16 if d[q] & 8 else 0) + 4                       # auxiliary outputs
    q += 6                                                     # limits
    q += 1 + 3 * d[q]                                          # what the reactions change
    out += d[p:q]
    groups, q = d[q], q + 1
    kept = []
    for _ in range(groups):
        end = q + 6 + 8 * d[q + 5]
        if d[q + 5]:
            kept.append(d[q:end])
        q = end
    return out + bytes([len(kept)]) + b"".join(kept) + d[q:]


def _tracks(objects, segment):
    return [(i, d) for i, (kind, d) in objects.items() if kind == TRACK and _u32(segment) in d]


def _copies(objects, new, own, segments, ids):
    """Copies of those segments and their tracks inside our playlist (own). ids gets {old number: ours}."""
    out = []
    for s in segments:
        tracks = _tracks(objects, s)
        ids.update((i, new("copy_%d" % i)) for i in [s] + [i for i, _ in tracks])
        for i, d in tracks:
            out.append((TRACK, _u32(ids[i]) + d[4:].replace(_u32(s), _u32(ids[s]))))
        d = objects[s][1]
        at = _output(d)
        d = _u32(ids[s]) + b"\0" + d[5:at] + _u32(0, own) + d[at + 8:]       # its output is our playlist's
        for i, _ in tracks:
            d = d.replace(_u32(i), _u32(ids[i]))
        out.append((SEGMENT, d))
    return out


def _piece(objects, bank, event, song):
    """Our own version of a piece of the game's music, with that song or that other piece: its objects, in the order the
    engine wants them."""
    def new(what):
        return number("%s_%s_%s" % (bank, event, what))

    def list_of(name):
        """Its playlist's data; None for the music that is a single piece (the themes), which has no playlist."""
        return next((objects[i][1] for i in plays(name) if objects[i][0] == PLAYLIST), None)

    def plays(name):
        return [_at(a, 6) for a in _actions(objects, "Play_" + name) if a[5] == PLAY]
    title = list_of("bgm_title")                               # they all go to the same output: the title's will do
    d = list_of(event) or title
    at, count, start, n = _playlist_parts(d)
    head = d[start:start + 30]
    order = (head[:4] + _u32(new("order"), 1) + head[12:]
             + _u32(new("segment"), new("item"), 0, 0xffffffff) + struct.pack("<hhhIHBB", 0, 0, 0, 50000, 0, 0, 0))
    inside = _u32(1, new("segment")) + d[at + 4 + 4 * count:start - 4] + _u32(2) + order
    if "piece" in song:
        out, inside, gain = _game_music(objects, new, plays(song["piece"])[0], inside)
    else:
        out, gain = _song(objects, new, title, song), song["gain"]
    out.append((PLAYLIST, _u32(new("playlist")) + _settings(d[:at], gain)[4:] + inside))

    events = [("Play_", event)] + [("Stop_", e) for e in (event,) + STOPS.get(event, ())]
    for what, name in events:
        mine, done = [], False
        for k, a in enumerate(_actions(objects, what + name)):
            if a[5] in (PLAY, STOP):
                if done:
                    continue                                   # its intro and its danger layer: they go with the original
                done = True
                a = a[:6] + _u32(new("playlist")) + (b"\0\0\0\x04" + _u32(number(bank)) if what == "Play_" else a[10:])
            i = new("%s%s_%d" % (what, name, k))
            mine.append(i)
            out.append((ACTION, _u32(i) + a[4:]))
        out.append((EVENT, _u32(number(renamed(bank, what + name))) + bytes([len(mine)]) + _u32(*mine)))
    return out


def _game_music(objects, new, piece, inside):
    """Another of the game's pieces: (its objects, what the playlist has inside, its volume). A theme is a single segment,
    which goes where a song would; the rest already have an intro and a part that repeats, and stay as they are."""
    kind, d = objects[piece]
    if kind == SEGMENT:
        ids = {}
        out = _copies(objects, new, new("playlist"), [piece], ids)
        return out, inside.replace(_u32(new("segment")), _u32(ids[piece])), 0.0        # it has its own volume
    at, count, start, n = _playlist_parts(d)
    ids = {_at(d, start + 30 * k + 4): new("item_%d" % k) for k in range(n)}
    out = _copies(objects, new, new("playlist"), struct.unpack_from("<%dI" % count, d, at + 4), ids)
    inside = d[at:]
    for old, ours in ids.items():
        inside = inside.replace(_u32(old), _u32(ours))
    return out, inside, _volume(d)


def _song(objects, new, title, song):
    """A song of the player's: a segment and a track like the title's, with it."""
    old_segment = _at(title, _playlist_parts(title)[0] + 4)
    old_track, t = _tracks(objects, old_segment)[0]
    s = objects[old_segment][1]
    ms = struct.pack("<d", song["ms"])
    segment = (_u32(new("segment")) + s[4:].replace(title[:4], _u32(new("playlist")))
               .replace(_u32(old_track), _u32(new("track"))).replace(s[len(s) - 12:len(s) - 4], ms))
    clips = 9 + 14 * _at(t, 5)                                 # after its number, its flags and its sources
    after = clips + 4 + 44 * _at(t, clips)
    clip = t[clips + 4:clips + 8] + _u32(song["id"]) + t[clips + 12:clips + 16] + struct.pack("<ddd", 0, 0, 0) + ms
    track = (_u32(new("track")) + t[4:5] + _u32(1) + struct.pack("<IBIIB", 0x00010001, 2, song["id"], song["size"], 0)
             + _u32(1) + clip + t[after:].replace(_u32(old_segment), _u32(new("segment"))))
    return [(TRACK, track), (SEGMENT, segment)]


def renamed(bank, event):
    """Our event for one of the game's (the plugin makes the same name: CrimeSightRevivalMusic.cs)."""
    return bank + "_" + event


def build(game_dir, bank, songs):
    """A bank with that name: songs is {moment: {"id", "ms", "size", "gain"}}, or {moment: {"piece"}} with one of PIECES."""
    objects, head = read_game(game_dir)
    parts = [x for m, song in songs.items() for event in MOMENTS[m] for x in _piece(objects, bank, event, song)]
    start = _u32(BANK_VERSION, number(bank)) + head[8:]
    body = _u32(len(parts)) + b"".join(bytes([kind]) + _u32(len(d)) + d for kind, d in parts)
    return b"BKHD" + _u32(len(start)) + start + b"HIRC" + _u32(len(body)) + body


def events(moments):
    """The game's events that change with those moments."""
    return [what + e for m in moments for piece in MOMENTS[m]
            for what, e in [("Play_", piece)] + [("Stop_", x) for x in (piece,) + STOPS.get(piece, ())]]
