"""Run one frozen SE421 main study across daily quota resets."""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import subprocess
import sys
import time
from datetime import datetime, timedelta, timezone
from pathlib import Path

import msvcrt

ROOT = Path(__file__).resolve().parents[1]
LOCK = ROOT / "research/runs/main-coordinator.lock"
STATE = ROOT / "research/runs/main-coordinator-status.json"
EVENTS = ROOT / "research/runs/main-coordinator.log"
MAX_PAUSES_PER_SLOT = 3
MAX_DAYS = 14


def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write_state(**values):
    STATE.parent.mkdir(parents=True, exist_ok=True)
    previous = json.loads(STATE.read_text(encoding="utf-8")) if STATE.exists() else {}
    previous.update(values, updatedAt=datetime.now(timezone.utc).isoformat())
    temp = STATE.with_suffix(".tmp")
    temp.write_text(json.dumps(previous, indent=2) + "\n", encoding="utf-8")
    os.replace(temp, STATE)


def event(message):
    with EVENTS.open("a", encoding="utf-8") as out:
        out.write(f"{datetime.now(timezone.utc).isoformat()} {message}\n")


def validate(study):
    lock = json.loads((ROOT / "research/config/main-lock.json").read_text(encoding="utf-8"))
    if study != lock["study"] or not study.startswith("main_"):
        raise ValueError("Main-study ID mismatch")
    protocol = ROOT / lock["protocol"]
    if digest(protocol) != lock["protocolSha256"] or study != "main_" + lock["protocolSha256"][:40]:
        raise ValueError("Main-study protocol drift")
    confirmation = ROOT / "research/frozen/confirmation.json"
    if digest(confirmation) != lock["confirmationIdentity"]:
        raise ValueError("Feasibility identity drift")
    design = json.loads((ROOT / "research/config" / f"{study}.json").read_text(encoding="utf-8"))
    excluded = set(lock["excludedCases"])
    if (design["id"] != study or design["cases"] != 100 or design["repetitions"] != 2
            or len(design["prompts"]) != 7 or len(set(design["caseIds"])) != 100
            or excluded.intersection(design["caseIds"])):
        raise ValueError("Main-study design drift")
    frozen = ROOT / "research/frozen" / f"{study}.json"
    if not frozen.exists():
        raise ValueError("Main study has not been frozen")
    manifest = json.loads(frozen.read_text(encoding="utf-8"))
    if manifest["cases"] != design["caseIds"] or manifest["design"] != design:
        raise ValueError("Frozen main-study cases or design changed")
    return frozen, digest(frozen)


def run_command(args, collect=False):
    result = subprocess.run(args, cwd=ROOT, text=True, encoding="utf-8", errors="replace",
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    output = result.stdout.strip()
    if collect and output:
        event(f"Command {args[0]} exited {result.returncode}: {output[-500:]}")
    return result.returncode, output


def next_reset():
    now = datetime.now().astimezone()
    return (now.replace(hour=0, minute=2, second=0, microsecond=0) + timedelta(days=1)).astimezone(timezone.utc)


def pause_count(study, identity):
    journals = list((ROOT / "research/runs" / study / identity).rglob("*.attempts"))
    if not journals:
        return 0, None
    latest = max(journals, key=lambda p: p.stat().st_mtime_ns)
    attempts = json.loads(latest.read_text(encoding="utf-8"))
    return sum(a["state"] == "paused" for a in attempts), attempts[-1].get("retryAt")


def main(study, check_only=False):
    LOCK.parent.mkdir(parents=True, exist_ok=True)
    with LOCK.open("a+b") as gate:
        gate.seek(0)
        gate.write(b"0")
        gate.flush()
        gate.seek(0)
        try:
            msvcrt.locking(gate.fileno(), msvcrt.LK_NBLCK, 1)
        except OSError as exc:
            raise RuntimeError("A main-study coordinator is already running") from exc
        frozen, identity = validate(study)
        code, message = run_command(["dotnet", "run", "--no-build", "--project", "src", "--", "freeze", study])
        if code:
            raise RuntimeError("Frozen study verification failed: " + message[-300:])
        if check_only:
            print(f"Frozen {study}; identity {identity}; 1400 slots")
            return 0
        deadline = datetime.now(timezone.utc) + timedelta(days=MAX_DAYS)
        write_state(study=study, identity=identity, status="running", startedAt=datetime.now(timezone.utc).isoformat())
        event(f"Coordinator started {study} {identity}")
        while datetime.now(timezone.utc) < deadline:
            validate(study)
            if (code := run_command(["dotnet", "run", "--no-build", "--project", "src", "--", "freeze", study])[0]):
                raise RuntimeError(f"Frozen identity verification failed with exit {code}")
            command = ["dotnet", "run", "--no-build", "--project", "src", "--", "run", study]
            child = subprocess.Popen(command, cwd=ROOT, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                                     text=True, encoding="utf-8", errors="replace", bufsize=1)
            last = ""
            assert child.stdout is not None
            for line in child.stdout:
                last = line.strip()
                if last.startswith("[") or "request(s)" in last or "Paused before case" in last or "cooldown until" in last:
                    event(last)
                    if last.startswith("["):
                        write_state(status="running", lastSlot=last)
            code = child.wait()
            if code == 0:
                verify = [sys.executable, "research/verify.py", study, "--complete"]
                analysis = [sys.executable, "research/analysis.py", study]
                for task in (verify, analysis):
                    rc, output = run_command(task, collect=True)
                    if rc:
                        raise RuntimeError(f"Completion task failed: {task[1]} ({rc})")
                write_state(status="complete", completedAt=datetime.now(timezone.utc).isoformat())
                event("Main study verified and reported complete")
                return 0
            if code != 3:
                raise RuntimeError(f"Experiment runner stopped with exit {code}: {last[-200:]}")
            count, retry = pause_count(study, identity)
            if count >= MAX_PAUSES_PER_SLOT:
                raise RuntimeError("Provider or network pause limit reached for one slot")
            if "remaining request budget" in last:
                wake = next_reset()
                reason = "daily quota"
            else:
                wake = datetime.now(timezone.utc) + timedelta(minutes=10)
                if retry:
                    parsed = datetime.fromisoformat(retry.replace("Z", "+00:00"))
                    wake = max(wake, parsed + timedelta(minutes=1))
                reason = "provider cooldown"
            write_state(status="paused", reason=reason, resumeAt=wake.isoformat())
            event(f"Paused for {reason} until {wake.isoformat()}")
            while datetime.now(timezone.utc) < wake:
                time.sleep(min(60, max(1, (wake - datetime.now(timezone.utc)).total_seconds())))
        raise RuntimeError("Coordinator lifetime limit reached before completion")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--study", required=True)
    parser.add_argument("--check", action="store_true")
    options = parser.parse_args()
    try:
        raise SystemExit(main(options.study, options.check))
    except Exception as exc:
        write_state(status="stopped", error=str(exc))
        event(f"Coordinator stopped: {exc}")
        print(str(exc), file=sys.stderr)
        raise SystemExit(1)
