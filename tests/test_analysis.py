import csv
import hashlib
import json
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "research"))
import analysis as a


def trial(truth, verdict, **extra):
    return dict({"id":"id", "truth":truth, "verdict":verdict, "operational":False,
                 "requests":2, "tools":3, "json_valid":True, "schema_valid":True, "failure":None}, **extra)


class AnalysisTests(unittest.TestCase):
    def test_archived_matrix(self):
        rows = [trial(truth, verdict) for truth, counts in [("Legit",(25,7,9)),("Fraud",(13,22,28))]
                for verdict, n in zip(a.VERDICTS, counts) for _ in range(n)]
        m = a.metrics(rows)["metrics"]
        for key,(n,d) in {"selective_accuracy":(47,67),"coverage":(67,104),"fraud_precision":(22,29),
                          "decided_fraud_recall":(22,35),"fraud_detection":(22,63),"uncertain_rate":(37,104),
                          "false_approval":(13,63),"false_rejection":(7,41),"f1_decided":(44,64),
                          "tools_per_case":(312,104),"requests_per_case":(208,104)}.items():
            self.assertEqual(m[key],a.rate(n,d))

    def test_zero_and_failure_denominators(self):
        self.assertTrue(all(x["value"] is None for x in a.metrics([])["metrics"].values()))
        rows=[trial("Fraud",None,operational=True,json_valid=None,schema_valid=None,failure="http-429"),
              trial("Legit",None,schema_valid=False,failure="invalid-schema"),trial("Fraud","Uncertain")]
        m=a.metrics(rows)["metrics"]
        self.assertEqual(m["operational_failure"],a.rate(1,3))
        self.assertEqual(m["schema_valid"],a.rate(1,2))
        self.assertEqual(m["json_valid"],a.rate(2,2))
        self.assertEqual(m["uncertain_rate"],a.rate(1,1))
        self.assertIsNone(m["selective_accuracy"]["value"])

    def test_pairing_and_cluster_reproducibility(self):
        ctx={i:{"transaction":{"cardId":i}} for i in ("a","b")}
        x=[trial("Fraud","Reject",id="a"),trial("Legit","Uncertain",id="b")]
        y=[trial("Fraud","Approve",id="a"),trial("Legit","Uncertain",id="b"),trial("Fraud","Approve",id="missing")]
        result=a.paired(x,y,ctx)
        self.assertEqual(result["agreement"],a.rate(1,2))
        self.assertEqual(result["correctness_difference"],a.rate(1,2))
        self.assertEqual(result["cluster_interval"],[0,1])
        self.assertEqual(a.paired(x,y,ctx),result)

    def test_report_real_archive(self):
        ctx=a.contexts("historical")
        rows=a.historical(ctx)
        self.assertEqual(len(rows),104)
        self.assertEqual(sum(r["requests"] for r in rows),212)
        self.assertEqual(sum(r["tools"] for r in rows),324)
        self.assertTrue(all(r["schema_valid"] is None for r in rows))
        sheet=a.worksheet(rows,ctx)
        self.assertEqual(sheet,a.worksheet(list(reversed(rows)),ctx))
        self.assertEqual(len(sheet),3)
        self.assertTrue(all(r["reviewer_decision"]=="" for r in sheet))
        with tempfile.TemporaryDirectory(dir=Path(__file__).parent/"obj") as temp, patch.object(a,"ROOT",Path(temp)), patch.object(a,"contexts",return_value=ctx):
            a.export("historical",plot=False)
            path=Path(temp)/"reports/historical"
            with (path/"cases.csv").open(encoding="utf-8") as f:
                self.assertEqual(len(list(csv.DictReader(f))),104)
            self.assertEqual(json.loads((path/"summary.json").read_bytes())["conditions"]["P0 r1"]["matrix"]["Fraud"]["Reject"],22)

    def test_examples_and_prompt_hashes(self):
        folder=a.STUDY/"prompts"
        p3=(folder/"P3.txt").read_text()
        examples=[json.loads(line.split("Output ",1)[1]) for line in p3.splitlines() if "Output {" in line]
        self.assertEqual([v["verdict"] for v in examples],list(a.VERDICTS))
        self.assertTrue(699 < 715 < 738 and 9400 > 10*810 and 2300 > 950)
        for split in ["development","heldout"]:
            dataset=json.loads((a.STUDY/"datasets"/(split+".json")).read_bytes())
            self.assertFalse(any(t["id"] in p3 for t in dataset))
            self.assertFalse(any(t["amount"] in [715,9400,2300] for t in dataset))
        core=(folder/"core.txt").read_bytes()
        self.assertEqual(hashlib.sha256(core).hexdigest(),"5b2d6f2af8c902a37167a21b53155b42bcf12f3ca8cfabc87710dba002662c51")


if __name__=="__main__":
    unittest.main()
