"""Independently reconcile frozen slots, billing reservations and received tool evidence."""
import argparse
import hashlib
import itertools
import json
import re
from collections import Counter
from datetime import datetime, timedelta
from decimal import Decimal
from pathlib import Path

from analysis import DATA, STUDY, VERDICTS, contexts


def read(path):
    return json.loads(path.read_bytes(), parse_float=Decimal)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate_row(row, tx, population, routed, condition, identity, slot):
    require(row["identity"]==identity and row["condition"]==condition and row["slot"]==slot,"Condition or slot mismatch")
    require(row["truth"]==tx["groundTruth"] and row["ambiguous"]==tx["isAmbiguous"],"Scoring label mismatch")
    # Context-export JSON uses binary floats in analysis. Compare model-input amounts as decimals.
    expected={**routed,"amount":Decimal(str(routed["amount"]))}
    require(row["input"]==expected,"Model input differs from label-free routed transaction")
    out=row["outcome"]
    finding=out["finding"]
    if finding["failure"] is None:
        require(finding["schemaValid"] is True and finding["jsonValid"] is True and
                finding["verdict"] in VERDICTS and isinstance(finding["reason"],str) and finding["reason"].strip(),
                "Invalid successful decision")
    else:
        require(finding["verdict"] is None and finding["reason"] is None,"A failure was counted as a decision")
    attempts=row["attempts"]
    require(attempts and attempts[-1]["state"]=="finished" and row["requests"]==sum(a["requests"] for a in attempts),
            "Unreconciled request count")
    require(all(0<=a["requests"]<=7 for a in attempts),"Per-attempt bound exceeded")
    require(out["milliseconds"]>=0,"Invalid duration")
    prior=sorted((t for t in population if t["cardId"]==tx["cardId"] and t["timestamp"]<tx["timestamp"]),
                 key=lambda t:t["timestamp"],reverse=True)
    amounts=[t["amount"] for t in prior]
    countries=list(dict.fromkeys(t["country"] for t in prior))
    cutoff=datetime.fromisoformat(tx["timestamp"])-timedelta(hours=24)
    stats={"transactionCount":len(prior),"maxAmount":max(amounts,default=0),
           "averageAmount":round(sum(amounts)/Decimal(len(prior)),2) if prior else 0,
           "countries":countries,"transactionsLast24h":sum(datetime.fromisoformat(t["timestamp"])>=cutoff for t in prior)}
    projections=[{k:t[k] for k in ("id","amount","country","merchantCategory","timestamp")} for t in prior]
    observed=Counter()
    for attempt in [out]+[a["partial"] for a in attempts if a.get("partial")]:
        require(len(attempt["evidence"])<=attempt["toolCalls"],"More receipts than invocations")
        for receipt in attempt["evidence"]:
            name,value=receipt["tool"],receipt["value"]
            observed[name]+=1
            if name=="GetCardHistory":
                require(isinstance(value,list) and len(value)<=20 and value==projections[:len(value)] and
                        (value or not prior),"History contains wrong card, time, order or fields")
            elif name=="GetCardStatistics":
                require(value==stats,"Summary differs from strictly earlier history")
            elif name=="GetCountryRisk":
                code=value["country"]
                require(re.fullmatch("[A-Z]{2}",code) is not None,"Invalid country code")
                risk="Low" if code in ("TR","DE","NL","GB","FR") else "High" if code in ("NG","RU","ID","VN") else "Medium"
                require(value=={"country":code,"risk":risk,"usedByCardBefore":code in countries},"Invalid country receipt")
            else:
                raise ValueError("Unknown tool receipt")
    return observed


def verify(name, complete=False):
    require(re.fullmatch("[A-Za-z0-9_-]+",name) is not None,"Invalid experiment ID")
    path=STUDY/"frozen"/(name+".json")
    manifest=read(path)
    identity=hashlib.sha256(path.read_bytes()).hexdigest()
    design=manifest["design"]
    split=design["dataset"]
    dataset=DATA/"transactions.json" if split=="historical" else STUDY/"datasets"/(split+".json")
    require(hashlib.sha256(dataset.read_bytes()).hexdigest()==manifest["datasetHash"],"Dataset drift")
    population=[{k[:1].lower()+k[1:]:v for k,v in t.items()} for t in read(dataset)]
    by_id={t["id"]:t for t in population}
    ctx=contexts(split)
    folder=STUDY/"runs"/name/identity
    journal_ext=".pilot-attempts" if split=="development" else ".attempts"
    expected=set()
    receipts=Counter()
    finished=requests=pending=0
    for tx,condition,rep in itertools.product(manifest["cases"],manifest["conditions"],range(1,design["repetitions"]+1)):
        slot={"id":tx,"prompt":condition["id"],"repetition":rep}
        result=folder/condition["id"]/f"r{rep}"/(tx+".json")
        expected.add(result)
        journal=result.with_suffix(journal_ext)
        if not result.exists():
            pending+=1
            if journal.exists():
                requests+=sum(a["requests"] for a in read(journal))
            continue
        row=read(result)
        require(read(journal)==row["attempts"],"Attempt journal differs from completed result")
        receipts.update(validate_row(row,by_id[tx],population,ctx[tx]["transaction"],condition,identity,slot))
        requests+=row["requests"]
        finished+=1
    require(not set(folder.rglob("*.json"))-expected,"Unexpected result outside the scheduled slots")
    if complete:
        require(pending==0,"Study still has unfinished slots")
    report=dict(study=name,verified_terminal_slots=finished,pending_slots=pending,requests=requests,verified_receipts=dict(receipts))
    print(json.dumps(report,indent=2))
    return report


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("study")
    parser.add_argument("--complete",action="store_true")
    args=parser.parse_args()
    verify(args.study,args.complete)
