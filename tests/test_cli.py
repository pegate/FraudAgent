"""Exercise production freeze/resume/limits in an isolated offline workspace."""
import datetime
import hashlib
import json
import os
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


class CommandTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        (ROOT/"tests/obj").mkdir(parents=True, exist_ok=True)
        cls.temp = tempfile.TemporaryDirectory(dir=ROOT/"tests/obj")
        cls.root = Path(cls.temp.name)
        shutil.copytree(ROOT/"src",cls.root/"src",ignore=shutil.ignore_patterns("bin","obj"))
        shutil.copytree(ROOT/"src/bin/Debug/net10.0",cls.root/"app")
        (cls.root/"data").mkdir()
        for folder in ("config","prompts","datasets"):
            shutil.copytree(ROOT/"research"/folder,cls.root/"research"/folder)
        shutil.copy2(ROOT/"EXPERIMENT_PROTOCOL.md",cls.root)
        # A local synthetic token and a sub-reservation daily cap make sending impossible.
        cls.env=dict(os.environ,LLM_API_KEY="offline-test-placeholder",
                     LLM_BASE_URL="https://integrate.api.nvidia.com/v1",
                     LLM_MODEL="nvidia/nemotron-3.5-super-vl-120b-a12b", LLM_DAILY_LIMIT="6",
                     SE421_PROVIDER_DAILY_LIMIT="6", HTTPS_PROXY="http://127.0.0.1:1", NO_PROXY="")
        cls.config=cls.root/"research/config/pilot.json"
        cls.design=cls.config.read_bytes()
        cls.cli("freeze","pilot")
        cls.manifest=cls.root/"research/frozen/pilot.json"
        cls.frozen=json.loads(cls.manifest.read_bytes())
        cls.identity=hashlib.sha256(cls.manifest.read_bytes()).hexdigest()
        cls.job=cls.root/"research/runs/pilot"/cls.identity

    @classmethod
    def tearDownClass(cls):
        cls.temp.cleanup()

    @classmethod
    def cli(cls,*args,expected=0,env=None):
        process=subprocess.run(["dotnet",str(cls.root/"app/FraudAgent.dll"),*args],env=env or cls.env,
                               capture_output=True,text=True,cwd=cls.root,timeout=15)
        if process.returncode!=expected:
            raise AssertionError((args,process.returncode,process.stdout,process.stderr))
        return process.stdout+process.stderr

    def setUp(self):
        if self.job.exists():
            shutil.rmtree(self.job)
        self.config.write_bytes(self.design)

    def tearDown(self):
        self.config.write_bytes(self.design)
        self.assertFalse((self.root/"data/api_usage.json").exists())

    def test_quota_reserve_and_cooldown(self):
        self.assertIn("below the case reserve",self.cli("run","pilot",expected=3))
        folder=self.job/"P2/r1"
        folder.mkdir(parents=True)
        path=folder/(self.frozen["cases"][0]+".pilot-attempts")
        future=(datetime.datetime.now(datetime.timezone.utc)+datetime.timedelta(hours=1)).isoformat()
        journal=json.dumps([dict(state="paused",requests=1,failure="http-429",retryAt=future,partial=None)])
        path.write_text(journal)
        self.assertIn("cooldown",self.cli("run","pilot",expected=3))
        self.assertEqual(path.read_text(),journal)

    def test_prompt_drift_and_validation(self):
        core=self.root/"research/prompts/core.txt"
        original=core.read_bytes()
        try:
            core.write_bytes(original+b" revised")
            self.assertIn("Frozen condition changed",self.cli("run","pilot",expected=1))
            core.write_bytes(b" ")
            self.assertIn("Empty prompt",self.cli("prompts",expected=1))
        finally:
            core.write_bytes(original)

    def test_case_selection(self):
        value=json.loads(self.design)
        value["caseIds"]=[self.frozen["cases"][0]]*2
        self.config.write_text(json.dumps(value))
        self.assertIn("Invalid case selection",self.cli("freeze","pilot",expected=1))
        value["caseIds"]=["absent",self.frozen["cases"][1]]
        self.config.write_text(json.dumps(value))
        self.assertIn("Invalid case selection",self.cli("freeze","pilot",expected=1))

    def test_split_file_drift(self):
        path=self.root/"research/datasets/development.json"
        original=path.read_bytes()
        try:
            path.write_bytes(original+b" ")
            self.assertIn("Frozen condition changed",self.cli("run","pilot",expected=1))
        finally:
            path.write_bytes(original)

    def test_finished_and_interrupted_recovery(self):
        # Simulate a crash after atomically writing a result, before finishing its journal.
        for condition in self.frozen["conditions"]:
            for tx in self.frozen["cases"]:
                folder=self.job/condition["id"]/"r1"
                folder.mkdir(parents=True,exist_ok=True)
                attempts=[dict(state="finished",requests=2,failure=None,retryAt=None)]
                outcome=dict(finding=dict(verdict="Uncertain",reason="Offline fixture",jsonValid=True,schemaValid=True,failure=None),
                             evidence=[],toolCalls=0,milliseconds=1)
                row=dict(identity=self.identity,slot=dict(id=tx,prompt=condition["id"],repetition=1),
                         condition=condition,input={},truth="Legit",ambiguous=False,outcome=outcome,requests=2,attempts=attempts)
                (folder/(tx+".json")).write_text(json.dumps(row))
                (folder/(tx+".pilot-attempts")).write_text(json.dumps([dict(state="active",requests=2)]))
        self.cli("run","pilot")
        slot=self.job/"P2/r1"/(self.frozen["cases"][0]+".json")
        slot.write_text("{")
        self.assertIn("Json",self.cli("run","pilot",expected=1))

    def test_accumulated_pilot_budget_other_identity(self):
        # Reserve of seven cannot fit after 34 charges, even across different experiment IDs.
        folder=self.root/"research/runs/other"
        folder.mkdir(exist_ok=True,parents=True)
        journal=folder/"old.pilot-attempts"
        journal.write_text(json.dumps([dict(state="interrupted",requests=34,failure="interrupted",retryAt=None)]))
        try:
            env=dict(self.env,LLM_DAILY_LIMIT="750",SE421_PROVIDER_DAILY_LIMIT="750")
            self.assertIn("below the case reserve",self.cli("run","pilot",expected=3,env=env))
        finally:
            journal.unlink()

    def test_reject_another_endpoint(self):
        env=dict(self.env,LLM_BASE_URL="https://example.invalid/v1")
        self.assertIn("differs",self.cli("preflight",expected=1,env=env))

    @unittest.skipUnless(os.name=="nt","Windows process sharing semantics")
    def test_competing_process_refused(self):
        import ctypes
        from ctypes import wintypes
        directory=self.root/"research/runs"
        directory.mkdir(exist_ok=True)
        api=ctypes.WinDLL("kernel32",use_last_error=True)
        open_handle=api.CreateFileW
        open_handle.argtypes=[wintypes.LPCWSTR,wintypes.DWORD,wintypes.DWORD,ctypes.c_void_p,
                              wintypes.DWORD,wintypes.DWORD,wintypes.HANDLE]
        open_handle.restype=wintypes.HANDLE
        handle=open_handle(str(directory/"experiment.lock"),0xC0000000,0,None,4,0,None)
        self.assertNotEqual(handle,ctypes.c_void_p(-1).value)
        try:
            self.assertIn("IOException",self.cli("run","pilot",expected=1))
        finally:
            api.CloseHandle(wintypes.HANDLE(handle))
