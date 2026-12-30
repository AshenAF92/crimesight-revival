"""
CRIMESIGHT Revival - puts the game's original files back.

Earlier versions of the launcher could add the stamps and avatars to the game's own files. Now every mod goes through
the plugin and those files are never changed, but a game may still have them changed: they are put back from the
copy kept of each original (<file>.original) before opening the game, and by "Restore original game".
"""
import os, shutil

DATA = "CrimeSight_Data"
STATE = "csr_mods.json"      # what those versions wrote down about the mods they had added
FILES = ("resources.assets", "sharedassets3.assets", "level3", "level4")


def restore(game_dir):
    """Puts back the files that have mods. True if something changed. resources.assets.original is shared with the
    credits line, which is added again when opening the game."""
    dd = os.path.join(game_dir, DATA)
    changed = False
    for f in FILES:
        o, cur = os.path.join(dd, f + ".original"), os.path.join(dd, f)
        # with mods the file grows; the credits line doesn't change resources.assets' size
        if os.path.isfile(o) and (not os.path.isfile(cur) or os.path.getsize(o) != os.path.getsize(cur)):
            shutil.copy2(o, cur)
            changed = True
    state = os.path.join(dd, STATE)
    if os.path.isfile(state):
        os.remove(state)
    return changed
