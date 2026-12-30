"""
CRIMESIGHT Revival - the shape of the scenarios, for the map of the admin page.

ROOMS: for each of the game's scenarios, room id -> its squares, both numbered as the game does (match.grid_pos).
KIT: the size of each one's rooms, in the order custom scenarios name them (a layout's "src"), to work out the shape of
those (rooms_of): squares wide x deep before turning it, "+" if one of its corners is a room of its own.
"""

ROOMS = {
    "Stage_Yokn": {
        0: [-11, -10, 0, 1, 10, 11], 1: [-13, -12], 2: [-31, -30, -20], 3: [20, 30, 31], 4: [21], 5: [2, 3, 13],
        6: [12], 7: [-21], 8: [-42, -41], 9: [42, 43], 10: [14, 24], 11: [-33, -32, -23], 12: [23, 32, 33], 13:
        [22], 14: [40, 41, 51], 15: [50], 16: [-22]},
    "Stage_Yokn_v1030": {
        0: [-53], 1: [-54], 2: [-13, -12], 3: [-36, -26], 4: [25, 35], 5: [-25, -24], 6: [-41, -31], 7: [-23,
        -22], 8: [-16, -15, -14], 9: [2, 3, 12, 13], 10: [-45, -44, -35, -34], 11: [22, 31, 32], 12: [23, 33,
        34], 13: [24], 14: [21], 15: [4, 5, 14, 15], 16: [-43, -42, -33, -32], 17: [-11, -10, 0, 1, 10, 11]},
    "Stage_Yokn_v1040": {
        0: [5, 15], 1: [22, 23], 2: [-14, 4], 3: [-21, -11], 4: [-24, -23, -22], 5: [51, 52, 53], 6: [-13, 3,
        13], 7: [1, 2, 12], 8: [11], 9: [32, 33, 43], 10: [42], 11: [-43, -34, -33], 12: [24, 25, 35], 13: [34],
        14: [-44], 15: [20, 21, 30, 31, 40, 41], 16: [-36, -35, -26, -25, -16, -15]},
    "Stage_Yokn_v1050": {
        0: [11], 1: [-22], 2: [-42], 3: [0], 4: [-33, -32], 5: [-20, -10], 6: [-15, 5], 7: [22, 23, 32, 33], 8:
        [3, 4, 13, 14], 9: [-24, -23, -13], 10: [-14], 11: [-12, -11, 1, 2], 12: [-41, -31, -30], 13: [20, 21,
        30], 14: [31], 15: [-40]},
    "Stage_Yokn_v1060": {
        0: [4], 1: [3], 2: [-32], 3: [-23], 4: [-24], 5: [23], 6: [24], 7: [32], 8: [21, 22], 9: [-22, -21], 10:
        [-14, -13], 11: [13, 14], 12: [-12, 2, 12], 13: [33, 34, 43, 44], 14: [-44, -43, -34, -33], 15: [31, 40,
        41], 16: [30], 17: [-41, -40, -31], 18: [-30], 19: [-11, -10, 0, 1, 10, 11]},
}
SQUARES = {stage: {str(q): room for room, squares in rooms.items() for q in squares} for stage, rooms in ROOMS.items()}

KIT = {
    "Stage_Yokn": "3x2 1x2 2x2+ 2x2+ 2x2+ 1x2 1x2 1x2 2x2+ 2x2+ 2x2+",
    "Stage_Yokn_v1030": "3x2 1x2 1x3 2x2 2x2 1x2 2x2+ 2x2+ 1x2 1x2 1x2 1x2 2x2 2x2 1x1 1x1",
    "Stage_Yokn_v1040": "3x2 1x3 1x3 1x3 3x2 1x2 2x2+ 1x2 1x2 1x2 2x2+ 2x2+ 2x2+",
    "Stage_Yokn_v1050": "2x2 1x1 1x1 2x2 1x2 1x2 1x2 2x2 2x2+ 2x2+ 1x1 1x1 2x2+",
    "Stage_Yokn_v1060": "3x2 1x1 1x1 1x1 1x1 1x1 1x1 1x2 1x1 1x2 1x1 1x2 1x2 2x2 2x2 2x2+ 2x2+ 1x3",
}
KIT = {stage: sizes.split() for stage, sizes in KIT.items()}
CORNER = ((1, 0), (0, 0), (0, 1), (1, 1))       # where the "+" corner is, by quarter turns


def rooms_of(layout):
    """The squares of each room of a custom scenario's layout, or None if it isn't one this server knows how to read, or
    not a real one (players send them): rooms off the game's grid or on top of each other."""
    out, taken = [], set()
    try:
        for r in layout["rooms"]:
            size, turns = KIT[r.get("from") or layout["base"]][int(r["src"])], int(r.get("rot", 0)) % 4
            w, d = int(size[0]), int(size[2])
            if turns % 2:
                w, d = d, w
            cells = [(a, b) for a in range(w) for b in range(d)]
            spots = {(int(r["i"]) + a, int(r["j"]) + b) for a, b in cells}
            if spots & taken or not all(-6 <= i <= 6 and 0 <= j <= 9 for i, j in spots):
                return None
            taken |= spots
            corner = [CORNER[turns]] if size.endswith("+") else []
            for part in ([c for c in cells if c not in corner], corner):
                if part:
                    out.append([10 * i + (j if i >= 0 else -j)
                                for i, j in ((int(r["i"]) + a, int(r["j"]) + b) for a, b in part)])
    except (KeyError, IndexError, TypeError, ValueError, OverflowError, AttributeError):
        return None
    return out or None


def marks_of(layout):
    """What a custom scenario's layout has on its map, in squares ([i, j]; between two squares, on their edge): only
    numbers, whatever the player sent."""
    def spot(v, size):
        i, j = (float(n) / size for n in (v.split(",") if isinstance(v, str) else v))
        if not (-10 <= i <= 10 and -10 <= j <= 10):
            raise ValueError
        return [round(i, 2), round(j, 2)]

    out = {}
    for kind, size in (("blocked", 6), ("byways", 6), ("wolves", 6), ("gas", 6), ("spawns", 1)):      # 6: a square's side
        out[kind] = []
        for v in (layout.get(kind) or [])[:200]:
            try:
                out[kind].append(spot(v, size))
            except (TypeError, ValueError, OverflowError):
                pass
    return out
