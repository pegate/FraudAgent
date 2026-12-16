"""Summarize a human-completed copy of an exported grounding worksheet."""
import argparse
import csv
import json
from collections import Counter
from pathlib import Path

FIELDS = ("supported_claims", "unsupported_claims", "contradictions", "reviewer_decision", "reviewer_notes")
REVIEWER_FIELDS = set(FIELDS) | {"currency_error"}
DECISIONS = {"supported", "mixed", "unsupported", "contradicted", "insufficient evidence"}


def read_sheet(path):
    with path.open(newline="", encoding="utf-8-sig") as stream:
        rows = csv.DictReader(stream)
        if not rows.fieldnames or not set(FIELDS).issubset(rows.fieldnames):
            raise ValueError("Missing reviewer columns")
        result = {}
        for row in rows:
            key = tuple(row[k] for k in ("transaction_id","prompt","version","repetition"))
            if key in result:
                raise ValueError("Duplicate worksheet row")
            result[key] = row
        return result


def summarize(template, completed):
    original, reviewed = read_sheet(template), read_sheet(completed)
    if original.keys() != reviewed.keys():
        raise ValueError("Worksheet sample differs from template")
    decisions = Counter()
    for key, row in reviewed.items():
        if any(row[k] != v for k,v in original[key].items() if k not in REVIEWER_FIELDS):
            raise ValueError("Evidence or explanation differs from exported sample")
        currency = row.get("currency_error", "").strip().lower()
        if currency and currency not in {"yes", "no", "unclear"}:
            raise ValueError("Unknown currency-error assessment")
        decision = row["reviewer_decision"].strip().lower()
        if decision and decision not in DECISIONS:
            raise ValueError("Unknown reviewer decision")
        if decision in {"supported","mixed"} and not row["supported_claims"].strip():
            raise ValueError("Record the supported claim")
        if decision in {"unsupported","mixed"} and not (row["unsupported_claims"].strip() or row["contradictions"].strip()):
            raise ValueError("Record an unsupported or contradicted claim")
        if decision == "contradicted" and not row["contradictions"].strip():
            raise ValueError("Record the contradiction")
        decisions[decision or "pending"] += 1
    n = len(reviewed) - decisions["pending"]
    return {"sample":len(reviewed),"reviewed":n,"pending":decisions["pending"],"decisions":dict(decisions),
            "fully_supported_among_reviewed":decisions["supported"]/n if n else None}


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("template",type=Path)
    parser.add_argument("completed",type=Path)
    args=parser.parse_args()
    print(json.dumps(summarize(args.template,args.completed),indent=2))
