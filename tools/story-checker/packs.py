"""Build paired, paste-ready AI reader messages from one unchanged story draft."""

import argparse
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
STORY = ROOT / "docs/story/SPACE_DRAGON_FRONT_TO_BACK.md"
PACKS = ROOT / "docs/reports/2026-12-24-story-checker/packs"

# Cut on the first withheld paragraph. Guard both sides so a moved scene or
# renamed heading fails visibly instead of handing a reader the next chapter.
STOPS = (
    ("S01", "held them off.", "### Rooftop Stars"),
    ("S02", "the Caller's very first voyage.", "## Part Three: The Market Moon"),
    ("S03", "Nobody else saw it.", "## Part Four: The Hatchery"),
    ("S04", "Nobody else saw.", "## Part Five: The Climbing Spires"),
    ("S05", "longer than she needed to.", "### The Strike Run"),
    ("S06", "the grey pushed back a little.", "And Lyla, being Lyla, didn't stop there."),
    ("S07", "It didn't have to.", "Then a voice came from everywhere, soft and huge and familiar,"),
)
START = "## Prologue: The Hum"
END = "### The street"

FIRST = """Read this excerpt for the first time as an AI reader of a game story. Use only this message. Do not look anything up or open any files. If you have already seen this story, say so and stop.

<excerpt>
{excerpt}
</excerpt>

Start your answer with **AI reader · {code} · before**. Keep each answer brief. Give your own best guess and say when the text gives too little evidence.

1. What do you think happens next? Predict the next scene and how the next stretch of the story might end. How confident are you?
2. What is the dragon? What does Morrow want? Which details led you there?
3. If you were holding the controller right now, what would you want to do?
4. Where did your mind wander? Name a moment or say that none stood out.

Stop after these answers. Wait for the next message.
"""

SECOND = """Continue the same AI reading. Keep your first answers exactly as written. Use only these two messages.

<excerpt>
{excerpt}
</excerpt>

Start your answer with **AI reader · {code} · after**.

1. Compare the next scene and the outcome with your earlier predictions. What matched, what surprised you, and what was stated outright?
2. {focus}
3. For each event below, judge whether it felt fair, unfair, or unclear. Cite the strongest clue you could have seen in the first message, if any. Distinguish it from clues you acquired later or were reminded of in the explanation. What detail, if any, was missing?

{events}

4. Did the game let you do what you wanted to do with the controller? Where would you have taken over?
"""

DRAGON = "- What Lyla saw inside the dragon and how it was related to Morrow."
TIME = "- The difference between the family's trip and the years that passed back home."


def build(story):
    paragraphs = story.strip().split("\n\n")

    def locate(prefix):
        found = [i for i, p in enumerate(paragraphs) if p.startswith(prefix)]
        if len(found) != 1:
            raise ValueError(f"Expected one paragraph starting {prefix!r}, found {len(found)}")
        return found[0]

    start, end = locate(START), locate(END)
    previous = start
    files = {}
    for code, tail, next_paragraph in STOPS:
        cut = locate(next_paragraph)
        if not (previous < cut < end and paragraphs[cut - 1].endswith(tail)):
            raise ValueError(f"{code} moved. Check both sides of the cut before rebuilding.")
        previous = cut
        before = "\n\n".join(paragraphs[start:cut])
        after = "\n\n".join(paragraphs[cut:end])
        focus = "Which detail from the opening mattered most to what happened next?"
        if code == "S04":
            focus = ("For the Climbing Spires, separate what you guessed about the family, "
                     "the puzzle and its resolution from anything the narrator already promised.")
        if code == "S06":
            focus = "Which parts of the explanation did you already know before the visor scene?"
        if code == "S07":
            focus = "Separate what you expected about the street, the voice and the time elapsed."
        events = TIME if code == "S07" else DRAGON + "\n" + TIME
        files[f"before/{code}.md"] = FIRST.format(code=code, excerpt=before)
        files[f"after/{code}.md"] = SECOND.format(
            code=code, excerpt=after, focus=focus, events=events
        )
    return files


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--story", type=Path, default=STORY)
    parser.add_argument("--output", type=Path, default=PACKS)
    parser.add_argument("--check", action="store_true", help="Verify all messages without writing.")
    args = parser.parse_args()
    files = build(args.story.read_text(encoding="utf-8"))
    for name, contents in files.items():
        path = args.output / name
        if args.check:
            if not path.is_file() or path.read_text(encoding="utf-8") != contents:
                parser.error(f"Missing or stale reader message at {path}")
        else:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(contents, encoding="utf-8", newline="\n")
    print("Verified" if args.check else "Wrote", len(files), "messages for", len(STOPS), "stops.")


if __name__ == "__main__":
    main()
