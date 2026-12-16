# Requirements traceability

| Proposal commitment | Implementation | Verification and research evidence |
|---|---|---|
| Task, role, format, context and refinement | docs/PROMPT_DESIGN.md identifies all five elements for each condition. research/prompts/library.json references exact component files. | CLI prompt output, SHA-256 checks and frozen manifests |
| Compare zero-shot, few-shot and chain-of-thought instructions | P2, P3 and P4 share core.txt. Experimental additions follow the core. | tests/Program.cs checks shared content and the outgoing message. tests/test_analysis.py checks demonstrations. reports/pilot and reports/confirmation carry observations when available. |
| JSON and Uncertain for hallucination and overconfidence | Investigation.Parse enforces the final object. FraudTools and receipt capture constrain verifiable evidence. P5 adds uncertainty guidance. | Strict schema fixtures, uncertainty and coverage denominators, false decisions, optional reviewer labels. The common schema is controlled across arms, so its independent causal effect cannot be estimated. |
| Define metrics and iteratively improve prompts | EXPERIMENT_PROTOCOL.md defines denominators. P6 adds a check derived from development-tool evidence. | DECISIONS.md documents the observation. tests/test_analysis.py checks error and abstention denominators. Compare P6 to P4 on matched held-out cases. |
| Investigate bias and misalignment | Synthetic risk, evidence depth, amount, unusual behavior and ambiguity subgroups. P5/P6 temper geography-based rejection. | reports/*/summary.json contains subgroup counts. Sparse groups require descriptive interpretation. |
| Versioned library with motivation and measured effects | Catalogue records objective, hypothesis, version, change history and weakness. Freeze binds exact UTF-8 text to each result. | research/frozen and research/runs, per-condition report metrics. Missing observations remain undefined. |
| Accuracy, precision, recall, uncertainty, validity and stability | research/analysis.py computes all metrics from saved observations and pairs IDs across repetitions. | Historical matrix regression, invalid schema/transport tests, paired-case tests and generated CSVs. Historical schema validity unavailable. |
| Manual grounding verification | Reproducibly selected reasons, evidence source, numeric flags and editable assessment fields. | reports/*/grounding-template.csv, EXPERIMENT_PROTOCOL.md. Human completion and adjudication are pending until signed review. |
| Working demo, academic report and presentation support | Historical replay command, actual saved experiment replay, chart and comparison exports. | README.md, docs/PRESENTATION.md, docs/SE421_COMPARISON.md and reports. |

PROGRESS.md gives completion status and actual API consumption. A worksheet or an unexecuted design counts as an artifact only.
