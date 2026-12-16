# Research roadmap

| Phase | Dependency and acceptance | Artifacts | Status |
|---|---|---|---|
| 1 Audit | Verify branch, baseline, build, cache behavior and historical numbers | docs/SE421_REPOSITORY_AUDIT.md | Complete |
| 2 Prompt management | Exact P0 and independently selectable validated text and hashes | research/prompts, src/Research/ResearchFiles.cs | Complete |
| 3 Experiment engine | Isolated atomic results, durable quota, CLI, metrics and no future data | src/Research, research/analysis.py, tests | Implemented and offline-tested |
| 4 Research design | Independent splits, shared treatment core, development-based P6 and freeze | research/datasets, research/config, docs/PROMPT_DESIGN.md, EXPERIMENT_PROTOCOL.md | Design complete |
| 5 Tests and pilot | Offline validation then a real development-only compatibility study under 40 requests | tests, research/frozen/pilot.json, reports/pilot | Complete, six valid tool-backed decisions and 12 dispatches |
| 6 Live comparison | Freeze conditions, execute the balanced schedule, preserve every checkpoint | research/frozen/confirmation.json, research/runs | Complete: 112/112 verified terminal slots |
| 7 Analysis | Recount baseline, score available live observations, compare matched cases and manually audit selected reasons | reports, docs/SE421_COMPARISON.md | Complete automated analysis; human review pending |
| 8 Demo and final validation | Replay a saved case, regenerate reports and figures, build and recheck history and Git | DEMO_GUIDE.md, README.md, reports/presentation.html, PROGRESS.md | Seven-slide offline HTML/PDF complete; final checks passed |
| 9 Main study design | Exclude feasibility cases, select 100 Review IDs without labels, revise currency and examples, freeze a separate protocol | MAIN_STUDY_PROTOCOL.md, research/config/main-lock.json, research/frozen/main_*.json | Frozen and offline-tested |
| 10 Reduced main study | Preserve the 1,400-slot frozen plan but deliver its first 30 cases across seven prompts and one repetition | SCOPE_30_ADDENDUM.md, research/runs/main_*, reports/main30 | Complete: 210 terminal slots; 209 valid decisions; human review pending |

A study reaches execution completion when every planned slot has a terminal result. Confirmatory findings require matched cases. New prompt text, code or dataset identity requires a new frozen experiment. Later days can continue the same identity using the same run command.
