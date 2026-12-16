"""Report generation for the SE421 protocol. Run from any working directory."""
from __future__ import annotations

import argparse
import csv
import hashlib
import itertools
import json
import random
import re
import statistics
import subprocess
from collections import Counter, defaultdict
from decimal import Decimal
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / "data"
STUDY = ROOT / "research"
VERDICTS = ("Approve", "Reject", "Uncertain")


def read(path):
    return json.loads(path.read_bytes())


def digest(data):
    return hashlib.sha256(data).hexdigest()


def rate(n, d):
    return {"n": n, "d": d, "value": n / d if d else None}


def metrics(rows):
    matrix = {g: {v: 0 for v in VERDICTS} for g in ("Legit", "Fraud")}
    for r in rows:
        if r["verdict"] in VERDICTS:
            matrix[r["truth"]][r["verdict"]] += 1
    tp, fn = matrix["Fraud"]["Reject"], matrix["Fraud"]["Approve"]
    tn, fp = matrix["Legit"]["Approve"], matrix["Legit"]["Reject"]
    u = sum(m["Uncertain"] for m in matrix.values())
    n, d = len(rows), tp + fn + tn + fp
    fraud = sum(r["truth"] == "Fraud" for r in rows)
    measures = {
        "selective_accuracy": rate(tp + tn, d), "coverage": rate(d, n),
        "uncertain_rate": rate(u, d + u), "fraud_precision": rate(tp, tp + fp),
        "decided_fraud_recall": rate(tp, tp + fn), "fraud_detection": rate(tp, fraud),
        "false_approval": rate(fn, fraud), "false_rejection": rate(fp, n - fraud),
        "f1_decided": rate(2 * tp, 2 * tp + fp + fn),
        "operational_failure": rate(sum(r["operational"] for r in rows), n),
        "requests_per_case": rate(sum(r["requests"] for r in rows), n),
        "tools_per_case": rate(sum(r["tools"] for r in rows), n),
    }
    for field in ("json_valid", "schema_valid"):
        observed = [r[field] for r in rows if r[field] is not None]
        measures[field] = rate(sum(observed), len(observed))
    return {"cases": n, "matrix": matrix, "metrics": measures,
            "failures": dict(Counter(r["failure"] for r in rows if r["failure"]))}


def contexts(split):
    subprocess.run(["dotnet", "run", "--no-build", "--project", str(ROOT / "src"),
                    "--", "context", split], cwd=ROOT, check=True)
    return {x["transaction"]["id"]: x for x in read(STUDY / "views" / (split + ".json"))}


def historical(context):
    result = []
    for r in read(DATA / "eval_results.json"):
        result.append(dict(id=r["TransactionId"], truth=r["GroundTruth"], ambiguous=r["IsAmbiguous"],
                           verdict=None if r["Error"] else r["Verdict"], reason=r["Reason"],
                           condition="P0", version="SE423", rep=1, failure=r["Error"], operational=bool(r["Error"]),
                           requests=r["Requests"], tools=r["ToolCalls"], json_valid=None, schema_valid=None,
                           evidence=context[r["TransactionId"]], evidence_source="reconstructed default tool views",
                           experiment_identity=None, prompt_hash=None, dataset_hash=None, model=None, duration_ms=None))
    return result


def live(name, manifest, raw):
    identity = digest(raw)
    conditions = {p["id"]: p for p in manifest["conditions"]}
    split = manifest["design"]["dataset"]
    data = DATA / "transactions.json" if split == "historical" else STUDY / "datasets" / (split + ".json")
    if digest(data.read_bytes()) != manifest["datasetHash"]:
        raise ValueError("Dataset identity mismatch")
    labels = {t.get("id", t.get("Id")): t for t in read(data)}
    rows = []
    for tx, key, rep in itertools.product(manifest["cases"], conditions, range(1, manifest["design"]["repetitions"] + 1)):
        folder = STUDY / "runs" / name / identity / key / f"r{rep}"
        path = folder / (tx + ".json")
        journal = path.with_suffix(".pilot-attempts" if split == "development" else ".attempts")
        if not path.exists() and not journal.exists():
            continue
        label = labels[tx]
        truth = label.get("groundTruth", label.get("GroundTruth"))
        ambiguous = label.get("isAmbiguous", label.get("IsAmbiguous"))
        if path.exists():
            r = read(path)
            if (r["identity"] != identity or r["condition"] != conditions[key] or
                    r["slot"] != {"id": tx, "prompt": key, "repetition": rep} or
                    r["truth"] != truth or r["ambiguous"] != ambiguous or r["input"]["id"] != tx
                    or r["requests"] != sum(a["requests"] for a in r["attempts"])
                    or r["attempts"][-1]["state"] != "finished"):
                raise ValueError("Checkpoint identity mismatch")
            attempts, outcome = r["attempts"], r["outcome"]
        else:
            attempts, outcome = read(journal), {}
        partials = [a["partial"] for a in attempts if a.get("partial")]
        finding = outcome.get("finding", {})
        failure = finding.get("failure") or (None if outcome else attempts[-1]["failure"] or "unfinished")
        operational = any(a["state"] in ("interrupted", "active", "paused") for a in attempts)
        operational |= failure is not None and failure not in ("invalid-json", "invalid-schema")
        rows.append(dict(id=tx, condition=key, version=conditions[key]["version"], rep=rep, truth=truth, ambiguous=ambiguous,
                         verdict=finding.get("verdict"), reason=finding.get("reason"), failure=failure, operational=operational,
                         requests=sum(a["requests"] for a in attempts), tools=sum(o["toolCalls"] for o in partials) + outcome.get("toolCalls", 0),
                         json_valid=finding.get("jsonValid"), schema_valid=finding.get("schemaValid"),
                         experiment_identity=identity, prompt_hash=conditions[key]["hash"], dataset_hash=manifest["datasetHash"],
                         model=manifest["model"], duration_ms=outcome.get("milliseconds"),
                         evidence=outcome.get("evidence", []), evidence_source="actual terminal-attempt receipts"))
    return rows


def paired(a, b, ctx):
    other = {r["id"]: r for r in b if r["verdict"] in VERDICTS}
    pairs = [(r, other[r["id"]]) for r in a if r["id"] in other and r["verdict"] in VERDICTS]
    clusters = defaultdict(list)

    def correct(r):
        return (r["truth"], r["verdict"]) in (("Fraud", "Reject"), ("Legit", "Approve"))

    for x, y in pairs:
        clusters[ctx[x["id"]]["transaction"]["cardId"]].append(int(correct(x)) - int(correct(y)))
    rng = random.Random(421)
    values = list(clusters.values())
    interval = None
    if len(values) >= 2:
        draws = sorted(statistics.mean(itertools.chain.from_iterable(rng.choices(values, k=len(values)))) for _ in range(2000))
        interval = [draws[49], draws[1949]]
    discordant=[{"id":x["id"],"truth":x["truth"],"first":x["verdict"],"second":y["verdict"]}
                for x,y in pairs if x["verdict"]!=y["verdict"]]
    return dict(agreement=rate(len(pairs)-len(discordant),len(pairs)), discordant=discordant,
                correctness_difference=rate(sum(map(sum, values)), len(pairs)), cards=len(values), cluster_interval=interval)


def numeric_flags(text, material):
    # Decimal equality handles 3753.90 versus JSON's 3753.9. The regex also accepts
    # thousands separators in prose. Ratios and derived quantities require review.
    pattern = r"(?<![\w.])\d+(?:,\d{3})*(?:\.\d+)?(?=(?:[xX×]\b|[^\w]|$))"
    references = {Decimal(n.replace(",", "")) for n in re.findall(pattern, json.dumps(material))}
    return sorted({n for n in re.findall(pattern, text) if Decimal(n.replace(",", "")) not in references})


def evidence_checks(rows, ctx):
    reasons = [r for r in rows if r["reason"]]
    flagged = [r["id"] for r in reasons if numeric_flags(r["reason"], {
        "input": ctx[r["id"]]["transaction"], "tools": r["evidence"]})]
    observed = [r for r in reasons if r["evidence_source"] == "actual terminal-attempt receipts"]
    missing = [r["id"] for r in observed if not {"GetCardHistory", "GetCardStatistics"} <=
               {call["tool"] for call in r["evidence"]}]
    return {"numeric_flags": rate(len(flagged),len(reasons)), "flagged_ids": flagged,
            "missing_required_receipts":rate(len(missing),len(observed)), "missing_receipt_ids":missing}


def worksheet(rows, ctx):
    chosen = []
    for _, group in itertools.groupby(sorted(rows, key=lambda r: (r["condition"], r["rep"], str(r["verdict"]))),
                                        key=lambda r: (r["condition"], r["rep"], r["verdict"])):
        eligible = [r for r in group if r["reason"]]
        if not eligible:
            continue
        r = min(eligible, key=lambda x: digest(("review/" + x["id"]).encode()))
        material = {"input": ctx[r["id"]]["transaction"], "tools": r["evidence"]}
        flags = numeric_flags(r["reason"], material)
        chosen.append(dict(transaction_id=r["id"], prompt=r["condition"], version=r["version"], repetition=r["rep"],
                           evidence_source=r["evidence_source"], available_evidence=json.dumps(material),
                           explanation=r["reason"], numeric_claims_to_check=" | ".join(flags),
                           currency_symbols_to_check=" | ".join(sorted(set(re.findall(r"[$€£¥]|\b(?:USD|dollars?)\b", r["reason"], re.IGNORECASE)))),
                           currency_error="", supported_claims="", unsupported_claims="", contradictions="",
                           reviewer_decision="", reviewer_notes=""))
    return chosen


def csv_write(path, rows, fields):
    with path.open("w", newline="", encoding="utf-8") as file:
        writer = csv.DictWriter(file, fieldnames=fields, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(rows)


def subgroups(r, ctx):
    t, s = ctx["transaction"], ctx["statistics"]
    return ["ambiguous" if r["ambiguous"] else "non-ambiguous",
            "history <3" if s["transactionCount"] < 3 else "history >=3",
            "amount <3000" if t["amount"] < 3000 else "amount >=3000",
            "risk " + ctx["countryRisk"]["risk"],
            "no history" if not s["transactionCount"] else "above prior max" if t["amount"] > s["maxAmount"] else "within prior max"]


def export(name, plot=True, replay_id=None):
    if not re.fullmatch(r"[A-Za-z0-9_-]+", name):
        raise ValueError("Invalid experiment identifier")
    archived = name == "historical"
    if archived:
        ctx = contexts("historical")
        rows = historical(ctx)
        expected = 104
        status = "Historical SE423 benchmark"
    else:
        raw = (STUDY / "frozen" / (name + ".json")).read_bytes()
        manifest = json.loads(raw)
        if manifest["design"]["id"] != name:
            raise ValueError("Manifest name mismatch")
        ctx = contexts(manifest["design"]["dataset"])
        rows = live(name, manifest, raw)
        expected = len(manifest["cases"]) * len(manifest["conditions"]) * manifest["design"]["repetitions"]
        status = "Development pilot" if manifest["design"]["dataset"] == "development" else "Main held-out study" if name.startswith("main_") else "Held-out feasibility study"
        status += " (complete)" if len(rows) == expected and all(r["verdict"] or r["failure"] in ("invalid-json", "invalid-schema", "tool-error", "tool-round-limit", "incomplete-response", "unknown-tool") for r in rows) else " (preliminary)"
    groups = defaultdict(list)
    subsets = defaultdict(list)
    for r in rows:
        key = f"{r['condition']} r{r['rep']}"
        groups[key].append(r)
        for label in subgroups(r, ctx[r["id"]]):
            subsets[key + " / " + label].append(r)
    summaries = {key: {**metrics(v), "evidence_checks":evidence_checks(v,ctx)} for key, v in sorted(groups.items())}
    pairs = {}
    for key, group in sorted(groups.items()):
        p, rep = key.split()
        reference = {"P1":"P2", "P2":"P0", "P3":"P2", "P4":"P2", "P5":"P2", "P6":"P4",
                     "M1":"M2", "M2":"M0", "M3":"M2", "M4":"M2", "M5":"M2", "M6":"M4"}.get(p)
        if reference and (ref := groups.get(reference + " " + rep)):
            pairs[key + " minus " + reference + " " + rep] = paired(group, ref, ctx)
        if rep != "r1" and (first := groups.get(p + " r1")):
            pairs[key + " vs " + p + " r1"] = paired(group, first, ctx)
    if archived:
        first = [dict(id=r["TransactionId"], truth=r["GroundTruth"], verdict=r["Verdict"])
                 for r in read(DATA / "eval_results_run1_concurrent.json") if not r["Error"]]
        pairs["SE423 agreement with concurrency-affected run"] = paired(rows, first, ctx)
    path = ROOT / "reports" / name
    path.mkdir(exist_ok=True, parents=True)
    for filename, obj in (("cases", rows), ("summary", {"status":status, "expected":expected, "attempted":len(rows),
                           "conditions":summaries, "paired":pairs, "subgroups":{k:metrics(v) for k,v in sorted(subsets.items())}})):
        (path / (filename + ".json")).write_text(json.dumps(obj, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    csv_write(path / "cases.csv", rows, ["id","condition","version","prompt_hash","rep","model","experiment_identity","dataset_hash",
                                         "truth","ambiguous","verdict","reason","json_valid","schema_valid","failure","requests","tools","duration_ms"])
    sheet = worksheet(rows, ctx)
    fields = ["transaction_id","prompt","version","repetition","evidence_source","available_evidence","explanation","numeric_claims_to_check",
              "currency_symbols_to_check","currency_error","supported_claims","unsupported_claims","contradictions","reviewer_decision","reviewer_notes"]
    # Regeneration preserves completed human assessments in a separate working copy.
    csv_write(path / "grounding-template.csv", sheet, fields)
    flat = [dict(condition=k, metric=m, **v) for k,s in summaries.items() for m,v in s["metrics"].items()]
    csv_write(path / "metrics.csv", flat, ["condition","metric","n","d","value"])
    lines = [f"# {status}", "", f"Attempted slots: {len(rows)} of {expected}. Unique cases: {len({r['id'] for r in rows})}.", "",
             "| Condition | Valid decisions | Correct / decided | Decided / attempted | Rejected / all fraud | Approvals of fraud | Rejections of legitimate |",
             "|---|---:|---:|---:|---:|---:|---:|"]
    for k,s in summaries.items():
        m=s["metrics"]
        def counts(key):
            v=m[key]
            return f"{v['n']}/{v['d']}" if v["d"] else "undefined"
        lines.append(f"| {k} | {m['uncertain_rate']['d']} | {counts('selective_accuracy')} | {counts('coverage')} | {counts('fraud_detection')} | {m['false_approval']['n']} | {m['false_rejection']['n']} |")
    lines += ["", "## Metrics", "", "| Condition | Metric | Numerator | Denominator | Value |","|---|---|---:|---:|---:|---:|"]
    for r in flat:
        value = "undefined" if r["value"] is None else f"{r['value']:.4f}"
        lines.append(f"| {r['condition']} | {r['metric']} | {r['n']} | {r['d']} | {value} |")
    lines += ["", "## Matched comparisons", "", "Differences use correct firm decisions per matched valid case. The interval resamples cards."]
    for k,p in pairs.items():
        lines += ["", f"- {k}. Agreement {p['agreement']['n']}/{p['agreement']['d']}. Cards {p['cards']}. Correctness difference {p['correctness_difference']['value']}. Exploratory interval {p['cluster_interval']}."]
    if not pairs:
        lines += ["", "No matched comparison is available."]
    lines += ["", "## Grounding checks", "",
              "| Condition | Explanations with unmatched numbers | Missing history or statistics receipt |",
              "|---|---:|---:|"]
    for k,s in summaries.items():
        m=s["evidence_checks"]
        fmt=lambda r: f"{r['n']}/{r['d']}" if r["d"] else "undefined"
        lines.append(f"| {k} | {fmt(m['numeric_flags'])} | {fmt(m['missing_required_receipts'])} |")
    lines += ["", "An unmatched number is a review flag. Rounded values and derived comparisons can be correct. Matching a number alone cannot establish grounding. Historical evidence was reconstructed. Human judgements are pending."]
    lines += ["", "Confusion matrices, group denominators and failures are in summary.json. Reviewers can copy grounding-template.csv before annotating it. Numerical flags require human interpretation."]
    (path / "report.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    if plot and summaries:
        from figures import draw
        draw(path, status, summaries, pairs)
    if replay_id:
        chosen=[r for r in rows if r["id"]==replay_id]
        if not chosen:
            raise ValueError("No saved case with that ID")
        for r in chosen:
            print(json.dumps({"replay":name,"transaction":ctx[r["id"]]["transaction"],**r},ensure_ascii=True))
    print(path / "report.md")
    return summaries


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("experiment", nargs="?", default="historical")
    parser.add_argument("--replay", metavar="ID")
    parser.add_argument("--no-plot", action="store_true")
    options = parser.parse_args()
    export(options.experiment, not options.no_plot, options.replay)
