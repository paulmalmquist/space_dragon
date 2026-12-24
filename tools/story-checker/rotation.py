"""Read lead assignments from this draft, keeping world and round counts separate."""
import re
from collections import Counter

FAMILY = ("Paul", "Maria", "Luke", "Luna", "Lyla")
WORLDS = ("Earth", "Market Moon", "Hatchery", "Spires", "Forge", "Viera", "Earthrise")
WHO = r"\b(Paul|Maria|Luke|Luna|Lyla|Dad|Mom|Mama)"
# Avoid credit for a sidekick, a pilot or a line like "Luke led the way".
LEAD = re.compile(
    WHO + r"(?:\s+(?:led|leads)(?=\s*[,.;:]|\s+(?:the |this )?(?:(?:first|second|third|fourth|fifth|last) )?mission\b)"
          r"|['’]s to lead\b|\s+was (?:the )?mission leader\b)"
    r"|\bThis one was " + WHO + r"['’]s(?=[,.;])", re.I
)
DAY = re.compile(r"^\*Days? \d+")
# Only seven Earth trips count. Later worlds set aside travel, the optional
# gathering walks, background and codas. Storybook chapters 9 and 10 are shared.
EXTRAS = {
    "The Answer", "The Gravel Run", "Gentle walks", "What the Keep holds",
    "The Fog", "Hatchlings and the Shardstorm", "The Sweeper Picket",
    "The Temptation", "The long lane", "The Battle of the Mooring Ring", "The Final Landing",
}


def _scenes(text):
    """Group headings under the enclosing world. Preserve 1-based source lines."""
    scenes = {world: [] for world in WORLDS}
    world = None
    for number, raw in enumerate(text.splitlines(), 1):
        if raw.startswith("## "):
            world = next((w for w in WORLDS if re.search(rf"\b{w}\b", raw, re.I)), None)
        elif world and raw.startswith("### "):
            scenes[world].append((raw[4:].strip(), number, []))
        elif world and scenes[world] and raw.strip():
            scenes[world][-1][2].append((number, raw.strip()))
    return scenes


def _describe(start, body):
    hits = {}
    for line, prose in body:
        for match in LEAD.finditer(prose.replace("*", "")):
            name = (match[1] or match[2]).title()
            name = {"Dad": "Paul", "Mom": "Maria", "Mama": "Maria"}.get(name, name)
            hits.setdefault(name, line)
    if len(hits) == 1:
        who, line = next(iter(hits.items()))
        return who, f"{who} (L{line})"
    if hits:
        return None, "conflicting leads " + ", ".join(f"{n} (L{i})" for n, i in hits.items())
    for line, prose in body:
        if "let him lead" in prose and "Luke" in prose:
            return None, f"Luke leads the climb (L{line}), individual leads unclear"
        if "played as the grown kids" in prose:
            return None, f"grown kids (L{line}), no single lead"
        if "Paul and Maria each have to" in prose:
            return None, f"Paul and Maria choose (L{line}), lead unclear"
        if "grown kids choose" in prose:
            return None, f"grown kids choose (L{line}), lead unclear"
    return None, f"unspecified (L{start})"


def rotation(text: str) -> tuple[str, set[str]]:
    scenes = _scenes(text)
    findings = set()
    lines = [
        "### Who gets a turn?",
        "",
        "Each L points to the story line. Five trips make a round, even across worlds "
        "(storybook guide, “Who goes on each mission”). The world check is separate.",
        "",
        "| World | Missions in story order | World check |",
        "| --- | --- | --- |",
    ]
    route = []
    for world, sections in scenes.items():
        leads, labels = [], []
        for title, start, body in sections:
            if title in EXTRAS:
                continue
            name, evidence = _describe(start, body)
            if not name and world != "Earthrise" and not any(DAY.match(t) for _, t in body):
                continue
            leads.append(name)
            labels.append(f"{title.replace('|', ' / ')} — {evidence}")
        if world == "Earthrise":
            status = "Secret act. Scenes only, mission count open."
        elif world == "Earth":
            status = f"{len(leads)} trips. The shared finale and Crossing sit outside the count."
        elif len(leads) == 5 and all(leads):
            counts = Counter(leads)
            missing = [n for n in FAMILY if not counts[n]]
            findings.update(f"missing:{world}:{name}" for name in missing)
            status = "All five lead once."
            if missing:
                repeated = ", ".join(f"{n} ×{c}" for n, c in counts.items() if c > 1)
                status = f"No lead for {', '.join(missing)}. {repeated}."
        elif world == "Spires" and len(leads) == 1:
            status = "One passage for five slots. No reliable split."
        elif world == "Viera" and len(leads) == 5:
            status = "Five possible missions inferred from dates. Settlement follows. Check the boundaries."
        else:
            status = f"{sum(bool(n) for n in leads)} clear leads for five slots. Check the draft."
        if world != "Earthrise":
            # Maintain boundaries across a compressed or incomplete world.
            expected = 7 if world == "Earth" else 5
            route.extend(leads if len(leads) == expected else [None] * expected)
        lines.append(f"| {world} | {' · '.join(labels) or 'No dated or led scenes found'} | {status} |")

    lines.extend(["", "**Five-turn rounds**", ""])
    for start in range(0, len(route), 5):
        group = route[start:start + 5]
        number = start // 5 + 1
        if len(group) < 5:
            lines.append(f"- Round {number} has only {len(group)} remaining slots before the secret act.")
        elif None in group:
            lines.append(f"- Round {number} has unclear assignments. " + " → ".join(x or "?" for x in group))
        else:
            absent = [n for n in FAMILY if n not in group]
            verdict = f"No lead for {', '.join(absent)}." if absent else "All five lead."
            findings.update(f"missing:round-{number}:{name}" for name in absent)
            lines.append(f"- Round {number} runs " + " → ".join(group) + f". {verdict}")
    return "\n".join(lines), findings
