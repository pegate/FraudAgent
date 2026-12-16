"""Report the fixed first-30-case, one-repetition scope of the frozen main archive."""
from __future__ import annotations

import csv
import hashlib
import json
import re
from pathlib import Path

from analysis import ROOT, STUDY, VERDICTS, contexts, csv_write, evidence_checks, live, metrics, paired, worksheet
from figures import draw
from verify import verify


def main():
    lock = json.loads((STUDY / "config/main-lock.json").read_text(encoding="utf-8"))
    study = lock["study"]
    frozen = STUDY / "frozen" / (study + ".json")
    raw = frozen.read_bytes()
    manifest = json.loads(raw)
    identity = hashlib.sha256(raw).hexdigest()
    cases = manifest["cases"][:30]
    prompts = {c["id"] for c in manifest["conditions"]}
    assert len(cases) == 30 and len(prompts) == 7 and len(set(cases)) == 30
    assert not set(cases).intersection(lock["excludedCases"])
    inventory = verify(study)
    base = STUDY / "runs" / study / identity
    for case in cases:
        for prompt in prompts:
            if not (base / prompt / "r1" / (case + ".json")).exists():
                raise RuntimeError(f"Scope result missing: {case} {prompt}")
    all_rows = live(study, manifest, raw)
    selected = set(cases)
    rows = [r for r in all_rows if r["id"] in selected and r["rep"] == 1]
    if len(rows) != 210 or len({(r["id"], r["condition"]) for r in rows}) != 210:
        raise RuntimeError("Scope does not have 210 unique terminal evaluations")
    failures = [r for r in rows if r["verdict"] not in VERDICTS]
    ctx = contexts(manifest["design"]["dataset"])
    summaries = {prompt: {**metrics([r for r in rows if r["condition"] == prompt]),
                           "evidence_checks": evidence_checks([r for r in rows if r["condition"] == prompt], ctx)}
                 for prompt in sorted(prompts)}
    pairs = {f"{p} minus M2": paired([r for r in rows if r["condition"] == p],
                                     [r for r in rows if r["condition"] == "M2"], ctx)
             for p in ("M3", "M4")}
    out = ROOT / "reports/main30"
    out.mkdir(parents=True, exist_ok=True)
    sheet = worksheet(rows, ctx)
    fields = ["transaction_id", "prompt", "version", "repetition", "evidence_source", "available_evidence",
              "explanation", "numeric_claims_to_check", "currency_symbols_to_check", "currency_error",
              "supported_claims", "unsupported_claims", "contradictions", "reviewer_decision", "reviewer_notes"]
    csv_write(out / "grounding-template.csv", sheet, fields)
    csv_write(out / "cases.csv", rows, ["id", "condition", "version", "rep", "truth", "ambiguous", "verdict",
                                         "reason", "failure", "requests", "tools", "duration_ms"])
    flat = [dict(condition=p, metric=k, **v) for p, s in summaries.items() for k, v in s["metrics"].items()]
    csv_write(out / "metrics.csv", flat, ["condition", "metric", "n", "d", "value"])
    feasibility = json.loads((ROOT / "reports/confirmation/summary.json").read_text(encoding="utf-8"))
    repeat = {p: feasibility["paired"][f"{p} r2 vs {p} r1"]["agreement"] for p in (f"P{i}" for i in range(7))}
    result = {
        "status": "Complete fixed-prefix scope; original 1400-slot manifest remains incomplete",
        "sourceStudy": study, "sourceManifestSha256": identity,
        "scopeAddendumSha256": hashlib.sha256((ROOT / "SCOPE_30_ADDENDUM.md").read_bytes()).hexdigest(),
        "caseIds": cases, "cases": 30, "conditions": 7, "repetitions": 1, "terminalSlots": 210,
        "validDecisions": 210 - len(failures), "terminalFailures": [{"id": r["id"], "condition": r["condition"],
                                                             "failure": r["failure"]} for r in failures],
        "scopeRequests": sum(r["requests"] for r in rows), "mainArchiveTerminalSlots": inventory["verified_terminal_slots"],
        "mainArchiveRequests": inventory["requests"], "uniqueCards": len({ctx[c]["transaction"]["cardId"] for c in cases}),
        "conditionsSummary": summaries, "paired": pairs, "feasibilityRepeatedAgreement": repeat,
        "groundingWorksheetRows": len(sheet), "humanReview": "pending",
    }
    (out / "summary.json").write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    def fraction(metric):
        return f"{metric['n']}/{metric['d']}"
    lines = ["# SE421 fixed-prefix main comparison", "",
             "The 100-case, two-repetition manifest remains frozen. This post-start scope change uses its first 30 cases, all seven prompts and repetition 1. It was made for time and free-endpoint request constraints after collection began; no labels or outcomes selected cases. Extra raw results are retained but excluded from this comparison.", "",
             f"Source identity: `{identity}`. Terminal scope: 210/210. Distinct cards: {result['uniqueCards']}. Scope request reservations: {result['scopeRequests']}. Full main archive: {inventory['verified_terminal_slots']} terminal slots and {inventory['requests']} request reservations.", "",
             "| Prompt | Valid / 30 | Correct / decided | Decided / 30 | Fraud detected / fraud | Fraud approved / fraud | Legit rejected / legit | Requests |",
             "|---|---:|---:|---:|---:|---:|---:|---:|"]
    for p, s in summaries.items():
        m = s["metrics"]
        lines.append(f"| {p} | {fraction(m['schema_valid'])} | {fraction(m['selective_accuracy'])} | {fraction(m['coverage'])} | {fraction(m['fraud_detection'])} | {fraction(m['false_approval'])} | {fraction(m['false_rejection'])} | {m['requests_per_case']['n']} |")
    lines += ["", f"Terminal format failures: {len(failures)}. These remain in the 30-attempt denominator and were not rerun. Details are in summary.json."]
    lines += ["", "## Primary matched contrasts", "",
              "Correctness differences score a correct firm decision as one and abstention or an incorrect decision as zero. Intervals resample whole cards and are exploratory.", ""]
    for key, value in pairs.items():
        diff = value["correctness_difference"]
        lines.append(f"- {key}: {fraction(diff)} = {diff['value']:.3f}; verdict agreement {fraction(value['agreement'])}; {value['cards']} cards; card-bootstrap interval {value['cluster_interval']}.")
    lines += ["", "## Repeatability from the completed feasibility study", "",
              "The main 30-case scope has one repetition. Repeated-run agreement below comes only from the separate 8-case feasibility archive.", "",
              "| Prompt | Same verdict across two repetitions |", "|---|---:|"]
    for p, agreement in repeat.items():
        lines.append(f"| {p} | {fraction(agreement)} |")
    currency = sum(bool(re.search(r"[$€£¥]|\b(?:USD|dollars?)\b", r["reason"] or "", re.I)) for r in rows)
    lines += ["", "## Evidence review", "",
              f"The deterministic worksheet contains {len(sheet)} sampled explanations with actual tool receipts. {currency}/210 final reasons contain a non-TL currency symbol or dollar wording; this is an automatic screen, not a human judgment. Reviewer fields for currency errors, unsupported claims and contradictions are blank. Human review remains pending.", "",
              "These synthetic, card-clustered outcomes are descriptive. The scope change occurred after collection began. Do not treat feasibility repetitions as independent main-study cases.", ""]
    (out / "report.md").write_text("\n".join(lines), encoding="utf-8")
    draw(out, "SE421 main fixed-prefix scope (30 cases, one repetition)", summaries, pairs)
    print(out / "report.md")
    print(f"Scope 210/210; retained main archive {inventory['verified_terminal_slots']} slots; scope requests {result['scopeRequests']}")


if __name__ == "__main__":
    main()
