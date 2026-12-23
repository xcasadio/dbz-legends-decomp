"""Generate docs/FIGHTER_MELEE_TABLES.md: the melee attacks of the 38 fighters, read from the game disc.

It decodes the animation streams of the attack states (entry 14 of the AT archives), the hit segments
(entry 12), the pictures that carry them (entries 7 to 11) and the per fighter tables of VS.EXE. It
checks that what the document calls "common to every fighter" really is, and stops when it is not.
Only derived values are written: no picture, no sound, no stream bytes.

Usage:
  python fighter_melee_tables.py [--check]     (--check compares with the document instead of writing it)

The disc is read from DBZ_LEGENDS_DATA, or from data/ at the root of the repository.
"""

import os
import struct
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DATA = Path(os.environ.get("DBZ_LEGENDS_DATA", ROOT / "data"))
DOCUMENT = ROOT / "docs" / "FIGHTER_MELEE_TABLES.md"

LOAD_ADDRESS = 0x80020000
HEADER_SIZE = 0x800
STEP_SECONDS = 1 / 19.942
FIGHTER_COUNT = 38
VIEW_COUNT = 5

FILE_TABLE, FILE_STRIDE = 0x8008330E, 18
GAUGE_TABLE, GAUGE_STRIDE = 0x800835E4, 16
KI_TABLE, KI_STRIDE = 0x80083968, 12
SHOT_TABLE = 0x800835CB
SHARED_STATE_COUNT = 0x2E

SELECT_FRAME, BRANCH_IF, HIT_LISTS, JUMP, BRANCH_ON_FRAME, HIT_NODE, VOICE, CUE = 2, 5, 8, 11, 14, 16, 17, 18
HIT_NAMES = {1: "light", 3: "rush", 4: "down", 5: "away", 6: "up", 0x80: "stage"}

STATES = [
    (0x13, "Light attack, first"), (0x14, "Light attack, second"),
    (0x26, "Heavy, up"), (0x27, "Heavy, down"), (0x28, "Heavy, away"),
    (0x23, "Rush, clockwise"), (0x24, "Rush, counter-clockwise"), (0x25, "Rush, forward"),
    (0x2A, "Pursuit"), (0x17, "Guard"), (0x16, "Stagger"), (0x18, "Launched up"), (0x19, "Launched down"),
    (0x1A, "Launched away"), (0x1F, "Rise"), (0x20, "Exhausted or dizzy"), (0x22, "Knocked out"),
]
ATTACK_SEQUENCES = [8, 9, 13, 17, 18, 19, 20, 21, 22, 23, 24, 25]

KI_COLUMNS = [(0, "Light"), (3, "Up"), (4, "Down"), (2, "Away"), (5, "Rush fwd"), (6, "Rush cw"), (7, "Rush ccw"),
              (10, "Counter"), (9, "Escape"), (11, "Assist")]
GAUGE_COLUMNS = [(0, "Light"), (3, "Up"), (4, "Down"), (2, "Away"), (5, "Rush fwd"), (6, "Rush cw"), (7, "Rush ccw"),
                 (14, "Counter")]
AURA_COLUMNS = [(9, "Up"), (10, "Down"), (8, "Away"), (11, "Rush fwd"), (12, "Rush cw"), (13, "Rush ccw"),
                (15, "Counter")]
# AddSlotGaugeContribution: value * 111, then * 6. The written divisors of the light attacks (6) and of the
# rushes (50) are the blows of one attack, so one whole attack is worth value * 666.
GAUGE_PER_ATTACK = 111 * 6

exe = (DATA / "VS.EXE").read_bytes()


def exe_offset(address):
    return address - LOAD_ADDRESS + HEADER_SIZE


class Archive:
    def __init__(self, name):
        parts = [part for part in name.split(";")[0].split("\\") if part]
        self.name = parts[-1].removesuffix(".B")
        self.data = DATA.joinpath(*parts).read_bytes()
        table = struct.unpack_from("<I", self.data)[0]
        self.entries = struct.unpack_from("<16I", self.data, table)

    def read(self, address, form):
        if address >= 0x80000000:
            return struct.unpack_from("<" + form, exe, exe_offset(address))
        return struct.unpack_from("<" + form, self.data, address)

    def stream(self, state):
        return self.read(self.entries[14] + 4 * state, "I")[0]

    def sequence(self, view, index):
        """The pictures of a sequence, as (picture number, hit segment list)."""
        address = self.read(self.entries[7 + view] + 4 * index, "I")[0]
        count = self.read(address, "B")[0]
        return tuple(self.read(address + 1 + 3 * i, "3B")[1:] for i in range(count))

    def segments(self, index):
        address = self.read(self.entries[12] + 4 * index, "I")[0]
        count = self.read(address, "h")[0]
        return [self.read(address + 2 + 14 * i, "7h") for i in range(count)]


def branch(archive, operation, payload):
    """Where a record branches to and whether it always does, or None and False."""
    if operation == BRANCH_IF:
        test = archive.read(payload, "B")[0] & 0xF
        return (archive.read(payload + 8, "I")[0], test == 0) if test < 11 else (None, False)
    if operation == BRANCH_ON_FRAME:
        return archive.read(payload + 6, "I")[0], False
    return None, False


def last_step(archive, address):
    """The step that ends a stream, from any of its records."""
    while True:
        first, last, length = archive.read(address, "HHB")
        if first == 0xFFFF:
            return last
        address += 6 + length


def decode(archive, start):
    """The variants of a state: a stream and the ones it branches to."""
    waiting, seen = [start], []
    while waiting:
        address = waiting.pop(0)
        if address in [variant["address"] for variant in seen]:
            continue
        variant = {"address": address, "sequences": [], "hits": [], "voices": [], "cues": []}
        seen.append(variant)
        cursor, farthest, records = address, address, []
        while True:
            first, last = archive.read(cursor, "HH")
            if first == 0xFFFF:
                variant["steps"], end = last, cursor
                break
            length, operation = archive.read(cursor + 4, "BB")
            records.append((first, last, operation, cursor + 6))
            target, always = branch(archive, operation, cursor + 6)
            farthest = max(farthest, target or 0)
            cursor += 6 + length
            if always and cursor > farthest:
                # Nothing leads to what follows: the variant goes on in the stream it joins.
                variant["steps"], end = last_step(archive, target), cursor - 1
                break
        for first, last, operation, payload in records:
            if operation == SELECT_FRAME:
                flags, sequence = archive.read(payload + 1, "BB")
                if not flags & 1:
                    variant["sequences"].append(sequence)
            elif operation in (HIT_LISTS, HIT_NODE):
                kind = archive.read(payload + 8, "H")[0] >> 8
                if kind in HIT_NAMES:
                    variant["hits"].append((HIT_NAMES[kind], first, last, operation == HIT_NODE))
            elif operation == VOICE:
                variant["voices"].append((first, archive.read(payload + 1, "B")[0]))
            elif operation == CUE:
                variant["cues"].append((first, archive.read(payload, "B")[0]))
            elif operation in (BRANCH_IF, BRANCH_ON_FRAME):
                target, _ = branch(archive, operation, payload)
                if target and not address <= target <= end:
                    waiting.append(target)
    return seen


def seconds(steps):
    return f"{steps * STEP_SECONDS:.2f}"


def table(headers, rows):
    lines = ["| " + " | ".join(headers) + " |", "|" + "---|" * len(headers)]
    return lines + ["| " + " | ".join(str(cell) for cell in row) + " |" for row in rows] + [""]


def require(condition, message):
    if not condition:
        sys.exit("fighter_melee_tables: " + message)


def main():
    names = []
    for number in range(1, FIGHTER_COUNT + 1):
        start = exe_offset(FILE_TABLE + FILE_STRIDE * number)
        names.append(exe[start:start + FILE_STRIDE].split(b"\0")[0].decode("ascii"))
    archives = {name: Archive(name) for name in dict.fromkeys(names)}
    reference = archives[names[0]]

    for archive in archives.values():
        for state in range(SHARED_STATE_COUNT):
            require(archive.stream(state) == reference.stream(state) >= 0x80000000,
                    f"{archive.name}: state 0x{state:02X} has its own stream")
        require(archive.entries[12] == reference.entries[12], f"{archive.name}: own hit segments")

    different = []
    pictures = []
    for index in ATTACK_SEQUENCES:
        common = reference.sequence(0, index)
        for archive in archives.values():
            views = [view for view in range(VIEW_COUNT) if archive.sequence(view, index) != common]
            if views:
                different.append((archive.name, index, ", ".join(map(str, views)),
                                  " ".join(str(segment) for _, segment in archive.sequence(views[0], index))))
        pictures.append((index, len(common), " ".join(str(segment) for _, segment in common)))

    lines = [
        "# Melee tables of the 38 fighters", "",
        "<!-- Generated by custom-tools/scripts/fighter_melee_tables.py. Do not edit: run the script again. -->", "",
        "The meaning of the columns, the rules and the proofs are in [FIGHTER_MELEE_COMBAT.md](FIGHTER_MELEE_COMBAT.md).",
        f"One step of the game lasts 1 / 19.942 s. {FIGHTER_COUNT} fighters share {len(archives)} archives.", "",
        "## Streams of the states", "",
        f"The {len(archives)} archives point to the same streams for the states 0x00 to 0x{SHARED_STATE_COUNT - 1:02X}: "
        "the times below are those of every fighter. A state has several variants when its stream branches to another one.",
        "\"Hit test\" is when the stream tests; the picture shown must also carry a segment (next section).", ""]
    rows = []
    for state, name in STATES:
        for variant in decode(reference, reference.stream(state)):
            steps = variant["steps"]
            hits = [f"{kind}{'' if target else ' (anything in the way)'} {seconds(first - 1)} to {seconds(last)}"
                    for kind, first, last, target in variant["hits"] if kind != "stage"]
            rows.append((f"0x{state:02X}", name, f"0x{variant['address']:08X}", steps, seconds(steps),
                         ", ".join(map(str, dict.fromkeys(variant["sequences"]))) or "-", "<br>".join(hits) or "-",
                         ", ".join(f"{note} at {seconds(first - 1)}" for first, note in variant["voices"]) or "-",
                         ", ".join(f"{cue} at {seconds(first - 1)}" for first, cue in variant["cues"]) or "-"))
    lines += table(["State", "Name", "Stream", "Steps", "Seconds", "Sequences", "Hit test (s)", "Voice (s)", "Sound (s)"],
                   rows)

    lines += ["## Hit segments", "",
              "Table 0x80101D8C, common to every archive. Forward is the direction of the opponent, up is positive.",
              "\"Follows the movement\" means that the segment also covers the movement of the step.", ""]
    lines += table(["List", "Follows the movement", "Start (forward, up, side)", "Length (forward, up, side)"],
                   [(i, "yes" if s[0] else "no", f"{s[3]}, {-s[2]}, {s[1]}", f"{s[6]}, {-s[5]}, {s[4]}")
                    for i in range(9) for s in reference.segments(i)])

    lines += ["## Pictures that hit", "",
              "The segment list of each picture of the melee sequences. 0 is the empty list.", ""]
    lines += table(["Sequence", "Pictures", "Segment list of each picture"], pictures)
    lines += ["Exceptions, compared with every archive and the five views:", ""]
    lines += table(["Archive", "Sequence", "Views", "Segment list of each picture"], different)

    def values(address, stride, number):
        start = exe_offset(address + stride * number)
        return exe[start:start + stride]

    ki = [values(KI_TABLE, KI_STRIDE, number) for number in range(1, FIGHTER_COUNT + 1)]
    gauge = [values(GAUGE_TABLE, GAUGE_STRIDE, number) for number in range(1, FIGHTER_COUNT + 1)]
    fighters = [(number, archives[name].name) for number, name in enumerate(names, 1)]

    lines += ["## Ki of each action", "", "Table 0x80083968, times 100. A rush pays it blow by blow, a fiftieth each time.", ""]
    lines += table(["No.", "Archive"] + [name for _, name in KI_COLUMNS] + ["One shot", "Shots, full charge"],
                   [(*fighter, *(row[column] * 100 for column, _ in KI_COLUMNS), row[1] * 100 // 8,
                     exe[exe_offset(SHOT_TABLE + fighter[0])]) for fighter, row in zip(fighters, ki)])

    lines += ["## Contribution to POWER BALANCE, without the aura", "",
              f"Table 0x800835E4, times {GAUGE_PER_ATTACK}, for one whole attack that lands. \"One shot\" is one projectile.", ""]
    lines += table(["No.", "Archive"] + [name for _, name in GAUGE_COLUMNS] + ["One shot"],
                   [(*fighter, *(row[column] * GAUGE_PER_ATTACK for column, _ in GAUGE_COLUMNS), row[1] * 111 // 5 * 6)
                    for fighter, row in zip(fighters, gauge)])

    lines += ["## Contribution to POWER BALANCE, with the aura", "",
              "The light attacks and the shots do not change with the aura.", ""]
    lines += table(["No.", "Archive"] + [name for _, name in AURA_COLUMNS],
                   [(*fighter, *(row[column] * GAUGE_PER_ATTACK for column, _ in AURA_COLUMNS))
                    for fighter, row in zip(fighters, gauge)])

    groups = {}
    for fighter, *key in zip(fighters, ki, gauge):
        groups.setdefault((key[0], key[1]), []).append(f"{fighter[0]} ({fighter[1]})")
    lines += ["## Fighters with the same melee values", ""]
    lines += ["- " + ", ".join(group) for group in groups.values() if len(group) > 1] + [""]

    text = "\n".join(lines).rstrip() + "\n"
    if "--check" in sys.argv[1:]:
        require(DOCUMENT.read_text(encoding="utf-8") == text, f"{DOCUMENT.name} is out of date")
    else:
        DOCUMENT.write_text(text, encoding="utf-8", newline="\n")
    print(f"{len(archives)} archives, {len(rows)} streams, {FIGHTER_COUNT} fighters: OK")


if __name__ == "__main__":
    main()
