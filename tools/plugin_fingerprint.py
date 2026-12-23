"""
Fingerprint of the plugin's sources: everything in plugin/ that goes into the DLL. The build
(plugin/CrimeSightRevival.Mods.csproj) puts it inside the DLL and tests/test_plugin_build.py compares it with the
sources, so a change that wasn't built is caught before it is released.
  python tools/plugin_fingerprint.py FILE    writes it to FILE (the build does this)
"""
import glob
import hashlib
import os
import re
import sys

PLUGIN = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "plugin")
SOURCES = ("*.cs", "*.csproj", "*.png", "guide/*.jpg", "ai_look/*")
TEXT = (".cs", ".csproj")          # git may change their line endings: they don't count
MARK = "CSR-SOURCES:"


def fingerprint(folder=PLUGIN):
    files = {os.path.relpath(p, folder).replace(os.sep, "/"): p
             for pattern in SOURCES for p in glob.glob(os.path.join(folder, pattern))}
    total = hashlib.sha256()
    for name in sorted(files):
        with open(files[name], "rb") as f:
            data = f.read()
        if name.endswith(TEXT):
            data = data.replace(b"\r\n", b"\n")
        total.update(f"{name} {hashlib.sha256(data).hexdigest()}\n".encode())
    return total.hexdigest()


def built_from(dll):
    """The fingerprint inside a built DLL, or None if it has none."""
    with open(dll, "rb") as f:
        m = re.search(MARK.encode() + rb"([0-9a-f]{64})", f.read())
    return m.group(1).decode() if m else None


def main(path):
    text = MARK + fingerprint()
    if os.path.isfile(path):
        with open(path, encoding="ascii") as f:
            if f.read() == text:
                return                     # untouched: nothing to build again
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    with open(path, "w", encoding="ascii") as f:
        f.write(text)


if __name__ == "__main__":
    main(sys.argv[1])
