import copy
import hashlib
import sys
import unittest
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/"research"))
from verify import contexts, read, validate_row


class ArchiveChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        base=ROOT/"research"
        frozen=base/"frozen/pilot.json"
        cls.identity=hashlib.sha256(frozen.read_bytes()).hexdigest()
        plan=read(frozen)
        cls.condition=plan["conditions"][0]
        tx_id=plan["cases"][0]
        cls.slot={"id":tx_id,"prompt":cls.condition["id"],"repetition":1}
        cls.row=read(base/"runs/pilot"/cls.identity/cls.condition["id"]/"r1"/(tx_id+".json"))
        cls.population=read(base/"datasets/development.json")
        cls.tx=next(t for t in cls.population if t["id"]==tx_id)
        cls.routed=contexts("development")[tx_id]["transaction"]

    def validate(self,row):
        return validate_row(row,self.tx,self.population,self.routed,self.condition,self.identity,self.slot)

    def test_evidence_recomputed(self):
        observed=self.validate(self.row)
        self.assertEqual(sum(observed.values()),self.row["outcome"]["toolCalls"])

    def test_corrupt_receipt(self):
        row=copy.deepcopy(self.row)
        history=next(x["value"] for x in row["outcome"]["evidence"] if x["tool"]=="GetCardHistory")
        history[0]["timestamp"]=self.tx["timestamp"]
        with self.assertRaises(ValueError):
            self.validate(row)

    def test_leaked_label_field(self):
        row=copy.deepcopy(self.row)
        row["input"]["groundTruth"]=self.tx["groundTruth"]
        with self.assertRaises(ValueError):
            self.validate(row)

    def test_corrupt_attempt_count(self):
        row=copy.deepcopy(self.row)
        row["requests"]+=1
        with self.assertRaises(ValueError):
            self.validate(row)
