# SE421 final video demo (about 7 minutes)

The presentation uses saved results only. Open [the offline slides](reports/presentation.html) in a browser and use the arrow keys, or open the [PDF](reports/presentation.pdf). No API key or network connection is needed.

| Time | Open / show | Say |
|---|---|---|
| 0:00–0:50 | Slides 1–2 | The rule engine routes Review transactions to an evidence-using analyst. Seven prompt versions see the same cases and tools. |
| 0:50–1:45 | [Prompt index](PROMPT_INDEX.md), then [core](research/prompts/core.txt) and [M3 examples](research/prompts/P3-main.txt) | M2 is the common structured core; M3 adds Review-eligible examples, M4 adds a private assessment instruction. All main prompts share the TL context. |
| 1:45–2:45 | Slide 3 and the saved [M2](research/runs/main_1ebf35ae0463d4c97bf259c4dc676195c1d2897d/291862346cb260cd61620f3a052531b5f144e797eddd5b04ca404f5360e44c7e/M2/r1/hda7c4c52b90d.json) and [M4](research/runs/main_1ebf35ae0463d4c97bf259c4dc676195c1d2897d/291862346cb260cd61620f3a052531b5f144e797eddd5b04ca404f5360e44c7e/M4/r1/hda7c4c52b90d.json) records | Show actual final verdicts and tool receipts. This is the first frozen-order case where M2 and M4 differ, chosen only as an illustration. The truth label is for scoring. |
| 2:45–4:40 | Slides 4–5, [main table](reports/main30/report.md), [decision-quality figure](reports/main30/decision-quality.png) | 210 terminal slots, 209 valid decisions, one JSON failure. Compare correct firm decisions, coverage and fraud detection with their denominators. M4 gained 2/30 correct firm decisions over M2; M3 gained 0/30. |
| 4:40–5:40 | [Errors and abstentions](reports/main30/errors-and-abstentions.png) and slide 6 | Higher coverage can include more false approvals. Repeatability comes from the separate 112-slot feasibility run: P0–P3 agreed on 7/8 cases, P4–P6 on 8/8. |
| 5:40–7:00 | [21-row evidence worksheet](reports/main30/grounding-template.csv), slide 7 | Human claim review is pending. The 30-case scope was adopted after data collection began for time and free-endpoint limits. Data are synthetic and include 19 cards, so claims of broad superiority are unwarranted. |

If a terminal demonstration is useful, `dotnet run --project src -- demo T0018` replays a saved SE423 case without a model request. The main presentation needs no terminal commands.
