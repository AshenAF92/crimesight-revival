"""
Saved JSON files that must survive a power cut or a damaged disk: the server's db.json (accounts and progress) and the
launcher's config.json. The copy before the last save stays beside each one (<file>.bak) and takes its place when the
file can't be read.
"""
import functools, json, logging, os, shutil, threading, time

log = logging.getLogger("crimesight")
BAK = ".bak"
BUSY_SECONDS = 2
_lock = threading.Lock()


def one_at_a_time(f):
    """The launcher's window and its running session both save the settings."""
    @functools.wraps(f)
    def run(*args):
        with _lock:
            return f(*args)
    return run


def patient(action, *args):
    """action(*args), again for a moment while the file is busy: Windows refuses to replace a file that is being read
    (the launcher's word to the game was lost that way) and to open one that is being replaced."""
    end = time.monotonic() + BUSY_SECONDS
    while True:
        try:
            return action(*args)
        except PermissionError:
            if time.monotonic() > end:
                raise
        time.sleep(0.02)


def swap_in(new, path):
    """Puts a file just written in the place of another."""
    patient(os.replace, new, path)


def _read(path):
    with patient(open, path, "r", -1, "utf-8") as f:
        data = json.load(f)
    if not isinstance(data, dict):
        raise ValueError(f"{path}: not a saved file")
    return data


def _copy(src, dst):
    """Copies the file in one go: dst is never left half-written."""
    tmp = dst + ".tmp"
    shutil.copyfile(src, tmp)
    _to_disk(tmp)
    swap_in(tmp, dst)


def _to_disk(path):
    with open(path, "rb+") as f:
        os.fsync(f.fileno())


@one_at_a_time
def load(path):
    """The file's contents. If it is damaged, those of its last good copy, which takes its place. OSError if there is
    no file (a copy alone doesn't count: the file was deleted on purpose), ValueError if neither can be read."""
    try:
        return _read(path)
    except ValueError as damaged:
        try:
            data = _read(path + BAK)
        except (OSError, ValueError):
            raise damaged from None
    log.warning("%s is damaged: using its last good copy", path)
    try:
        _copy(path + BAK, path)
    except OSError as e:
        log.warning("Could not restore %s: %s", path, e)
    return data


@one_at_a_time
def save(path, data):
    """Writes the file, keeping the one that was there as its copy."""
    tmp = path + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=1, ensure_ascii=False)
    _to_disk(tmp)                      # really on the disk before it takes the file's place
    try:
        if os.path.isfile(path):
            _copy(path, path + BAK)
    except OSError as e:
        log.warning("Could not keep a copy of %s: %s", path, e)      # never a reason not to save
    swap_in(tmp, path)
