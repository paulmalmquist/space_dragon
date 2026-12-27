"""Optional local blind review of one set of gameplay views. Print a separate JSON receipt.

Never called by the workshop job. Use only an existing, authorized reader.
"""
import argparse
import json
from pathlib import Path
import subprocess
import sys
import tempfile

from sheet import FURNITURE, VEHICLES, newest_comparisons

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "night_shift"))
import judge


def review(results, commit, reader, model, work, spec=FURNITURE):
    comparison = newest_comparisons(results, spec)
    if not comparison or comparison[1]["commit"] != commit:
        raise ValueError(f"No complete {spec.heading} comparison for that build at the top of the results.")
    folder, capture = comparison
    pairs, briefs = {}, {}
    for pair in capture["comparisons"]:
        slot = spec.slot_prefix + pair["slot"]
        brief = judge.BRIEFS[slot]
        briefs[slot] = brief["brief"]
        studio = judge.report_for(brief) / "views" / brief["id"]
        pairs[slot] = [[studio / "before-neutral.jpg", folder / pair["original"]],
                       [studio / "after-neutral.jpg", folder / pair["candidate"]]]
    # Use the night shift's original rubric, exam, independent readers and order reversal.
    fingerprints = judge.fingerprints(pairs, briefs)
    exam = work / "exam"
    subprocess.run([sys.executable, str(judge.HERE / "exam.py"), str(exam)], check=True)
    record = judge.run_readers(reader, model, "space-dragon-builder", pairs, briefs, work / "readers", exam)
    if judge.fingerprints(pairs, briefs) != fingerprints:
        raise ValueError("Pictures changed during the vote.")
    record["capture"] = {k: capture[k] for k in ("codeWord", "engine", "unityVersion", "commit", "madeAt")}
    record["capture"]["manifest"] = f"{folder.name}/{spec.scene}.json"
    record["decisions"] = {slot: judge.decide(record, model, slot, fingerprint)
                           for slot, fingerprint in fingerprints.items()}
    return record


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("results", type=Path, help="local lenovo/results checkout")
    parser.add_argument("--commit", required=True, help="full expected Unity source commit")
    parser.add_argument("--reader", required=True, help="codex or the path to an existing local reader")
    parser.add_argument("--model", required=True, help="actual reader model")
    parser.add_argument("--vehicles", action="store_true", help="review traffic and the fighter from Unity Windows")
    args = parser.parse_args()
    with tempfile.TemporaryDirectory(prefix="sd-furniture-") as scratch:
        print(json.dumps(review(args.results, args.commit, args.reader, args.model, Path(scratch),
                                VEHICLES if args.vehicles else FURNITURE), indent=2))
