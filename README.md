# FraudAgent — SE421 Prompt Engineering

FraudAgent is a .NET 10 fraud review prototype. A deterministic rule engine routes synthetic card transactions; the SE421 study compares seven prompt instructions on transactions routed to `Review`. The model could inspect earlier card activity through three read-only tools. Labels were used for scoring after the model responded.

**Start here** · [Seven-minute demo guide](DEMO_GUIDE.md) · [Presentation PDF](reports/presentation.pdf) · [Offline slides](reports/presentation.html) · [Final comparison](reports/main30/report.md)

The final comparison covers **30 held-out transactions × 7 prompts × 1 repetition = 210 evaluations**. The model returned 209 valid decisions and one invalid JSON response. On the same 30 cases, systematic assessment (M4) produced 11 correct firm decisions, compared with 9 each for structured zero-shot (M2) and few-shot (M3). M4 and M2 each made 21 firm decisions, while M3 made 23.

The team reduced the scope after collection began because of time and free-endpoint limits. The original 100-case manifest remains frozen. Repeatability comes from a separate 112-evaluation feasibility study. The findings apply to this small synthetic sample. Human review of explanation grounding is pending.

## Project map

| Path | Purpose |
|---|---|
| `src/` | .NET application, rule engine, read-only tools and SE421 experiment runner |
| `tests/` | Offline C# and Python regression checks |
| `data/` | Original SE423 synthetic transactions and historical results |
| `research/datasets/` | Separate development and held-out synthetic populations |
| `research/prompts/` | Versioned prompt parts and library metadata; see [prompt index](PROMPT_INDEX.md) |
| `research/config/`, `research/frozen/` | Study designs and immutable experiment manifests |
| `research/runs/` | Saved final decisions, tool receipts and attempt journals |
| `reports/main30/` | Final 30-case tables, three PNG figures and the blank 21-row human review worksheet |
| `reports/confirmation/` | Completed 112-slot feasibility reports |
| `reports/historical/` | Preserved SE423 reference analysis |
| `docs/` | Detailed design, methods and historical documentation |

## Read the results offline

Open [reports/presentation.html](reports/presentation.html) in a browser; it embeds its chart and needs no API connection. The [main report](reports/main30/report.md) gives exact numerators and denominators. Open the [decision-quality](reports/main30/decision-quality.png), [errors and abstentions](reports/main30/errors-and-abstentions.png), and [usage](reports/main30/abstention-and-usage.png) figures directly. The [grounding worksheet](reports/main30/grounding-template.csv) has no completed human assessments.

For a local build and offline regression check:

```powershell
dotnet build ./src/FraudAgent.csproj
dotnet run --project tests
python -m unittest discover -s tests -q
```

The [original feasibility protocol](EXPERIMENT_PROTOCOL.md), [main-study protocol](MAIN_STUDY_PROTOCOL.md), [scope addendum](SCOPE_30_ADDENDUM.md), [progress record](PROGRESS.md) and frozen manifests document reproducibility. No live API run is needed for the final demo.
