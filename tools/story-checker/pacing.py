"""Text-only pacing checks for the Front to Back manuscript. No story edits or runtime data."""
from collections import defaultdict
from itertools import groupby
import re


WORD = re.compile(r"[\w]+(?:['’\-][\w]+)*")
QUOTE = re.compile(r'"([^"]+)"')

# Match a player-like actor and a concrete activity in the same clause. A quotation
# about flying is not evidence that someone is steering. Keep this list reviewable.
ACTIVITY = re.compile(
    r"\b(?:paul|maria|dad|mom|luke|lyla|luna|family|twins|kids|girls|you)\b"
    r"[^.!?;:]{0,65}?\b(?:scanned|tilted her visor|played (?:back|the|it|them|him)|"
    r"zoomed|recorded|rebuilt|tapped|unplugged|splatted|gooed|pinned|hooked|"
    r"lifted (?:her|the) wand|woke|steered|fought|towed|flew|swung|climbed|"
    r"chased|tracked|crept|jumped|drove|threaded|shielded|threw|tied|grabbed|"
    r"sorted|swapped|pulled|fixed|gathered|stirred|sang|hummed|chose|cut|"
    r"shield|shields|beams|goo|visor (?:swept|found)|worked out|pumped|"
    r"struck|last strike|dragging|followed|held (?:the|her|his|their)|asked (?:the|each))\b"
    r"|\b(?:he|she|they) (?:flew|scanned|tilted (?:his|her) visor|played (?:back|the|it)|"
    r"crept|climbed|fought|gathered|held (?:the|her|his)|grabbed|swung|drove|steered|rebuilt|zoomed)\b"
    r"|\b(?:dogfight|the game (?:just )?waits|flight school|player|players|he crept along|she tilted her visor|he flew|she grabbed|he grabbed|she played the card)\b",
    re.I,
)

# Test motifs by order, not by section title or line number. Require every step
# in the same part of the story, even if a world compresses them into one paragraph.
BEATS = (
    ("Five yeses, a Keeper, then the thing Morrow wants to understand",
     (r"five yeses", r"the keeper here", r"what morrow wanted to understand")),
    ("The Keep breaks, a dragon wakes and the five suits change",
     (r"\b(?:cracked|blew it apart)\b", r"\b(?:market|hatchery|spire|forge) dragon\b",
      r"\bwoke\b", r"\bin all five suits\b")),
    ("Morrow asks why, a family member answers and the held note wavers",
     (r"morrow's voice", r"\bwhy\b[^?]*\?", r"\b(?:luna|maria|luke|lyla|paul) answered", r"held note wavered")),
)


def _scenes(text):
    world = scene = ""
    for n, raw in enumerate(text.splitlines(), 1):
        line = raw.replace("*", "").replace("’", "'").replace("“", '"').replace("”", '"').strip()
        if line.startswith("## "):
            world = scene = ""
            if line.startswith(("## Part ", "## Prologue")):
                title = line.split(":", 1)[-1].strip().removeprefix("The ")
                scene = title.split(" — ")[0]
                world = "Earth" if line.startswith("## Prologue") else scene
                if title.startswith("Secret Act — "):
                    world = title.split(" — ")[-1]
                if scene == "Crossing":
                    scene = "Crossing (Lantern Rock)"
        elif line.startswith("### "):
            scene = line[4:]
        elif world and line and line != "---" and not re.match(r"^Days? \d", line):
            # The alternatives are never heard back to back on one playthrough.
            if raw.startswith(("**Let Them Grow.", "**The Long Way.", "**After either ending,")):
                scene = line.split(".")[0].split(",")[0]
            yield world, scene, n, line


def _echoes(rows):
    # Join adjacent quoted fragments split by a speaker attribution, e.g.
    # "This way," she said. "It's safe." Compare word sequences, ignoring punctuation.
    phrases = defaultdict(dict)
    for world, _, n, line in rows:
        speech = re.sub(r'"[,]?\s+\w+\s+(?:said|asked|replied)[,.]\s+"', " ", line)
        for quoted in QUOTE.findall(speech):
            words = list(WORD.finditer(quoted))
            for i in range(len(words) - 4):
                for stop in range(i + 5, min(i + 18, len(words)) + 1):
                    phrase = quoted[words[i].start():words[stop - 1].end()]
                    key = tuple(w.group().lower() for w in words[i:stop])
                    phrases[key].setdefault(world, (n, phrase))
    used = set()
    for key in sorted(phrases, key=len, reverse=True):
        places = phrases[key]
        if len(places) < 2:
            continue
        pair = tuple(sorted(p[0] for p in places.values()))
        if pair in used:
            continue
        used.add(pair)
        refs = ", ".join(f"{w} L{n}" for w, (n, _) in places.items())
        phrase = list(places.values())[-1][1]
        yield f'- “{phrase}” · {refs}'
        if len(used) == 5:
            break


def _beats(rows):
    worlds = defaultdict(list)
    for world, _, n, line in rows:
        worlds[world].append((n, line))
    for label, patterns in BEATS:
        # Match as tightly as possible so a stray early "cracked" cannot stand
        # in for a Keep breaking at the end of a mission.
        hits = []
        pattern = re.compile(r".*?".join(patterns), re.I | re.S)
        for world, lines in worlds.items():
            joined = "\n".join(line for _, line in lines)
            for start in reversed(list(re.finditer(patterns[0], joined, re.I))):
                match = pattern.match(joined, start.start())
                if match and len(WORD.findall(match.group())) <= 350:
                    lo, hi = [lines[joined.count("\n", 0, i)][0] for i in match.span()]
                    hits.append(f"{world} L{lo}" + (f"–{hi}" if lo != hi else ""))
                    break
        if len(hits) >= 2:
            yield f"- {label} · " + ", ".join(hits)


def _stretches(rows):
    for (_, scene), group in groupby(rows, key=lambda row: row[:2]):
        for action, run in groupby(group, key=lambda row: bool(ACTIVITY.search(QUOTE.sub("", row[3])))):
            if action:
                continue
            block = list(run)
            prose = " ".join(row[3] for row in block)
            words = len(WORD.findall(prose))
            if words < 140 or '"' not in prose:
                continue
            lo, hi = block[0][2], block[-1][2]
            example = next((row[3] for row in block if len(row[3]) >= 70 and not row[3].startswith('"')), prose)
            snippet = " ".join(example.split()[:11]).rstrip(' .,…').replace('"', "'")
            yield words, f"- {scene} L{lo}–{hi} · {words:,} words ({words/150:.1f} min) · “{snippet}…”"


def pacing(text: str) -> str:
    rows = list(_scenes(text))
    spans = sorted(_stretches(rows), key=lambda pair: -pair[0])[:5]
    echoes, beats = list(_echoes(rows)), list(_beats(rows))
    return "\n".join([
        "### What repeats across worlds", "",
        *(echoes or ["- No shared dialogue found."]),
        *(beats or ["- No recurring sequences found."]), "",
        "Dialogue matches share 5–18 consecutive words, ignoring case and punctuation. "
        "The three beat checks look for ordered cues within 350 words in each part. "
        "A deliberate callback can also match.", "",
        "### Longest stretches to check for player input", "",
        *([line for _, line in spans] or ["- No qualifying stretches found."]), "",
        "Each heading or paragraph with a likely action such as steering, scanning or shielding "
        "ends a stretch. Counts include narration and require dialogue and at least 140 words. "
        "Estimates assume 150 words per minute. The prose can hide a choice or describe an "
        "action in a cutscene. Only the playable scene can establish actual time without input.", ""
    ])
