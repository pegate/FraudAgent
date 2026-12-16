# Archived feasibility-era demonstration notes

The current seven-slide final presentation and video sequence are in [DEMO_GUIDE.md](../DEMO_GUIDE.md). The notes below describe the earlier feasibility demo and are retained for research history.

Open reports/presentation.html in a browser. Use the arrow keys to move through the six slides. The deck works offline and its print layout supports PDF export. Regenerate it with `python research/presentation.py` after exporting the three reports.

| Time | Action | Point to explain |
|---|---|---|
| 0:00–0:45 | Introduce the research question | The SE423 application routed suspicious transactions. SE421 compares instructions on the same cases. |
| 0:45–1:45 | Show P2, P3 and P4 with the prompt command | Locate the shared core and point to the one treatment addition in P3 and P4. |
| 1:45–3:00 | Run the offline historical demo for T0018 | Show the flagged amount, two prior transactions, available tools and the saved final JSON. Tool context was reconstructed. |
| 3:00–4:00 | Open a completed SE421 case file or use the Python replay option | Read the frozen prompt version, actual receipts and final explanation. Compare saved conditions on the same ID when present. An operational failure has its own field. |
| 4:00–5:30 | Open the report and decision-quality figure | Identify the evaluation population, matched denominator, decided-only accuracy and coverage. With historical data, show 22/35 decided recall beside 22/63 overall fraud detection. |
| 5:30–6:30 | Open the grounding template | Check a single numeric claim against available evidence. Historical reconstructed context cannot prove what the model saw. |
| 6:30–7:00 | State limits | Small clustered synthetic sample, hosted-model variability, synthetic country risk and pending human assessments constrain conclusions. |

```powershell
dotnet run --no-build --project src -- prompt P3
dotnet run --no-build --project src -- demo T0018
python research/analysis.py historical
python research/analysis.py pilot --replay dc82fc7de5b6f
```

The replay command uses only saved rows. Use the actual status and denominators from PROGRESS.md and the generated report when speaking. To review human grounding, first copy grounding-template.csv to a separate working sheet so regeneration preserves your annotations.
