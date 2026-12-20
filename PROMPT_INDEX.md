# Seven main-study prompt versions

Each M-series instruction below appends the same [TL currency context](research/prompts/currency-main.txt). The source files are joined in the order shown with a blank line between parts. [library.json](research/prompts/library.json) records versions and goals. The [frozen manifests](research/frozen) record the prompt hashes. The original P0–P6 versions remain available for the feasibility study. [P0.txt](research/prompts/P0.txt) still matches the compiled SE423 system message exactly.

| Main prompt | Technique | Source parts before shared TL context |
|---|---|---|
| M0 | Original SE423 reference | [P0.txt](research/prompts/P0.txt) |
| M1 | Basic zero-shot | [P1.txt](research/prompts/P1.txt) |
| M2 | Structured zero-shot reference | [core.txt](research/prompts/core.txt) |
| M3 | Few-shot examples | [core.txt](research/prompts/core.txt), [P3-main.txt](research/prompts/P3-main.txt) |
| M4 | Private systematic assessment | [core.txt](research/prompts/core.txt), [P4.txt](research/prompts/P4.txt) |
| M5 | Uncertainty guidance | [core.txt](research/prompts/core.txt), [P5.txt](research/prompts/P5.txt) |
| M6 | Incomplete-history guidance | [core.txt](research/prompts/core.txt), [P4.txt](research/prompts/P4.txt), [P6.txt](research/prompts/P6.txt) |

To print the exact assembled instruction locally, run `dotnet run --project src -- prompt M3` and substitute any M0–M6 ID. This command performs no API request. The M3 examples were checked against the deterministic rule engine for Review eligibility.
