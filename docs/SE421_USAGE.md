# SE421 research commands

The final video uses saved results and requires no live commands; follow [DEMO_GUIDE.md](../DEMO_GUIDE.md). The commands below document the research workflow and include live experiment commands, so they are not part of the final demo.

Use the repository root, .NET SDK 10, Python 3.10+ and optionally matplotlib for figures. The verified environment used SDK 10.0.301 and Python 3.13.15. The executable tests use no external test framework.

```powershell
dotnet build src
dotnet run --project tests
python -m unittest discover -s tests -v
dotnet run --no-build --project src -- prepare
dotnet run --no-build --project src -- prompts
dotnet run --no-build --project src -- prompt P4
dotnet run --no-build --project src -- demo T0018
python research/analysis.py historical
```

Install the optional plotting dependency in a project-local virtual environment, or add `--no-plot` to export data without figures. Research menu option 6 accepts the same C# commands as the CLI. The standalone demo displays only saved SE423 output and reconstructed evidence.

## Live execution and recovery

```powershell
dotnet run --no-build --project src -- preflight
dotnet run --no-build --project src -- freeze pilot
dotnet run --no-build --project src -- run pilot
python research/analysis.py pilot
dotnet run --no-build --project src -- freeze confirmation
dotnet run --no-build --project src -- run confirmation
python research/analysis.py confirmation
```

Repeat the same run command after an interruption. Each attempted dispatch is reserved before sending. A crash between reservation and network delivery can conservatively overcount. After quota exhaustion, resume on the next eligible day. A provider cooldown is persisted. A successful completed run can be invoked again without dispatching requests. Exit code 3 means that execution paused. Inspect the case's attempt journal and PROGRESS.md.

The existing configuration is read by Settings.Load. Preflight reports only the validated host, model and numeric limit. The lower of the configured daily limit, 750 and the optional `SE421_PROVIDER_DAILY_LIMIT` applies. Use that optional integer only to reflect a known lower provider limit. All development experiments share the 40-request pilot ceiling. The request budget and completed checkpoints survive process restart. Keep one live worker. Do not use legacy menu evaluation during a research experiment.

For a new study, copy a JSON file in research/config, assign a new matching basename and id, select development, heldout or historical, list prompt identifiers, case count and repetitions, and optionally set caseIds to an explicit list of eligible IDs. Freeze it once and run the matching ID. An existing manifest is compared against the effective inputs before every run. Preserve the archived study when any hashed input changes.

## Reading saved results

```powershell
python research/analysis.py pilot --replay dc82fc7de5b6f
Get-Content reports/historical/report.md
Get-Content reports/confirmation/report.md
```

The export writes CSV case rows and metrics, JSON summaries with confusion matrices and subgroup counts, a Markdown report, PNG figures and a grounding worksheet. The replay option prints all saved prompt conditions and repetitions for that ID. Preserve human annotations in a separate copy of grounding-template.csv. The exact formulas and paired-card analysis appear in EXPERIMENT_PROTOCOL.md.

Generate the six-slide offline presentation and summarize a completed reviewer copy with the following commands.

```powershell
python research/presentation.py
python research/review.py reports/confirmation/grounding-template.csv reports/confirmation/grounding-reviewed.csv
```

Create the reviewed CSV by copying the template and filling the five assessment columns. The review command matches sample keys and evidence, validates decision labels and reports the denominator of completed human reviews. A blank template yields an undefined supported-claim rate.
