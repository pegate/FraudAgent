# Session progress

Delivery scope changed after the main coordinator had started slot 166. `SCOPE_30_ADDENDUM.md` fixes the first 30 IDs of the original label-free frozen order, all seven M0-M6 prompts, and repetition 1. This gives 210 terminal evaluations. The 100-case, two-repetition manifest, protocol and raw records remain unchanged. The single worker stopped after slot 210 and no slot 211 was started. `python research/verify.py main_1ebf35ae0463d4c97bf259c4dc676195c1d2897d` verified 210 terminal files, 1,190 unneeded original-plan slots and 440 main-study request reservations. Of the 210 terminal outputs, 209 contain valid decisions and one M5 output is invalid JSON; the latter was preserved without rerun. Slot 194 had three temporary network or timeout pauses, then completed after connectivity recovered. The shared daily counter read 681/750 after the run, equal to 12 pilot plus 229 feasibility plus 440 main request reservations. `reports/main30` contains the fixed-scope tables, figures, 21-row unannotated evidence worksheet and separate feasibility-repeatability results. Its 439-file SHA-256 inventory is `research/archive/main30-sha256.json`. Human review remains pending.

The feasibility study is archived in local commit `5911fb7` with 235 SHA-256 file hashes in `research/archive/feasibility-sha256.json`. The separate main study selected 100 Review transactions from 108 eligible held-out cases remaining after the eight feasibility IDs were excluded. Its original frozen plan was 1,400 slots across M0-M6 and two repetitions. The frozen study ID is `main_1ebf35ae0463d4c97bf259c4dc676195c1d2897d`; its manifest identity is `291862346cb260cd61620f3a052531b5f144e797eddd5b04ca404f5360e44c7e`. `MAIN_STUDY_PROTOCOL.md` and `research/config/main-lock.json` bind the protocol hash. The main prompt versions append identical TL context, and all revised few-shot examples passed Review-routing checks. The old confirmation identity still verifies. Offline main-study gate: 42 C# checks and 21 Python tests passed. The coordinator ran as a detached local process and is now intentionally stopped at the reduced target. Live event history remains in `research/runs/main-coordinator.log`.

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
