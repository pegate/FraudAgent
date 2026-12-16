import csv
import sys
import tempfile
import unittest
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/"research"))
from analysis import numeric_flags
from review import summarize


class ReviewTests(unittest.TestCase):
    def test_decimals_and_derived_ratio(self):
        self.assertEqual(numeric_flags("3,753.90 is 2.1x its prior average.",{"amount":3753.9}),["2.1"])
        self.assertEqual(numeric_flags("The ratio was 2.1.",{"amount":3753.9}),["2.1"])

    def test_blank_sheet_is_pending(self):
        path=ROOT/"reports/pilot/grounding-template.csv"
        result=summarize(path,path)
        self.assertEqual(result["reviewed"],0)
        self.assertEqual(result["pending"],result["sample"])
        self.assertIsNone(result["fully_supported_among_reviewed"])

    def test_modified_evidence_refused(self):
        path=ROOT/"reports/pilot/grounding-template.csv"
        with path.open(encoding="utf-8",newline="") as f:
            rows=list(csv.DictReader(f))
        with tempfile.TemporaryDirectory(dir=ROOT/"tests/obj") as temp:
            copy=Path(temp)/"review.csv"
            rows[0]["explanation"]="changed fixture"
            with copy.open("w",encoding="utf-8",newline="") as f:
                writer=csv.DictWriter(f,fieldnames=rows[0].keys())
                writer.writeheader()
                writer.writerows(rows)
            with self.assertRaises(ValueError):
                summarize(path,copy)
