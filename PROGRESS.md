# Session progress

The feasibility study is archived in local commit `5911fb7` with 235 SHA-256 file hashes in `research/archive/feasibility-sha256.json`. The separate main study selects 100 Review transactions from 108 eligible held-out cases remaining after the eight feasibility IDs are excluded. It plans 1,400 slots across M0-M6 and two repetitions. The frozen study ID is `main_1ebf35ae0463d4c97bf259c4dc676195c1d2897d`; its manifest identity is `291862346cb260cd61620f3a052531b5f144e797eddd5b04ca404f5360e44c7e`. `MAIN_STUDY_PROTOCOL.md` and `research/config/main-lock.json` bind the protocol hash. The main prompt versions append identical TL context, and all revised few-shot examples passed Review-routing checks. The old confirmation identity still verifies. Offline main-study gate: 42 C# checks and 21 Python tests passed; preflight showed 241 daily requests used and a 750-request research ceiling on 2026-12-16. The main coordinator started at 2026-12-16 09:05:53 UTC as a detached local process; the first two slots completed. Live status and events are recorded in `research/runs/main-coordinator-status.json` and `research/runs/main-coordinator.log`. It pauses on quota or provider cooldown and resumes without a Codex session. Human evidence-grounding assessments remain pending.

Branch se421-prompt-engineering. Original baseline b385bc0. Infrastructure milestone cbf1dee. The frozen eight-case, seven-condition, two-repetition confirmation completed 112/112 slots. Archive verification found 229 reserved API requests and no pending slots. Resuming from 46/112 added 66 terminal slots and 134 requests. The shared daily counter read 241 after completion on 2026-12-16; it includes requests outside the confirmation archive. All 112 final outputs passed strict JSON and schema checks. One P0 r1 slot records an earlier operational failure before its terminal result. The development pilot completed 6/6 slots, with 12 API calls, 18 tool invocations and six strict-schema decisions. Each outcome has its own atomic result file.

Completed the initial audit and offline build, prompt catalogue P0–P6, independent data splits, controlled protocol, code and condition hashing, CLI, atomic request and result persistence, offline metrics, replay, grounding template and charts. The first verification passed 39 C# checks and five initial Python tests. Seven subsequent CLI integration tests also passed. P0 matches the original compiled text exactly.

The pilot is intentionally small. Score its outputs separately. Confirmation is frozen at f2c720174e5874d46089f9c9f3b733ba970e37135f942ca8a3239700eb4af4fa. The complete archive passed `python research/verify.py confirmation --complete`; its report and PDF presentation were regenerated. Human evidence-grounding assessments, adjudication and team presentation delivery remain outstanding.

```powershell
dotnet build src
dotnet run --project tests
python -m unittest discover -s tests -v
dotnet run --no-build --project src -- run pilot
dotnet run --no-build --project src -- freeze confirmation
dotnet run --no-build --project src -- run confirmation
python research/analysis.py pilot
python research/analysis.py confirmation
```
