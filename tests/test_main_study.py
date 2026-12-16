import hashlib
import json
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "research"))
from analysis import contexts
from coordinator import validate


class MainStudyChecks(unittest.TestCase):
    def test_frozen_selection_and_protocol(self):
        lock = json.loads((ROOT / "research/config/main-lock.json").read_text(encoding="utf-8"))
        study = lock["study"]
        config = json.loads((ROOT / "research/config" / f"{study}.json").read_text(encoding="utf-8"))
        old = json.loads((ROOT / "research/frozen/confirmation.json").read_text(encoding="utf-8"))
        self.assertEqual(hashlib.sha256((ROOT / lock["protocol"]).read_bytes()).hexdigest(), lock["protocolSha256"])
        self.assertEqual(set(old["cases"]), set(lock["excludedCases"]))
        eligible = set(contexts("heldout")) - set(old["cases"])
        expected = sorted(eligible, key=lambda tx: hashlib.sha256((lock["selection"] + tx).encode()).hexdigest())[:100]
        self.assertEqual(len(eligible), 108)
        self.assertEqual(config["caseIds"], expected)
        self.assertEqual(config["prompts"], [f"M{i}" for i in (2, 3, 4, 0, 5, 6, 1)])
        frozen, identity = validate(study)
        self.assertEqual(identity, hashlib.sha256(frozen.read_bytes()).hexdigest())


if __name__ == "__main__":
    unittest.main()
