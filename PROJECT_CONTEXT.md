# Project context

**Prompt-Engineered Fraud Investigation Assistant: Designing and Evaluating Prompts for Reviewing Suspicious Card Transactions**

Üsküdar University, Software Engineering. SE421 Prompt Engineering, Option 2 implementation project. Instructor Dr. Faezeh Rohani. Team Samed Gökçenay, Mehmet Ali Onay and Yasin Çınar. Final submission deadline December 25, 2026.

The midterm proposal disclosed reuse of the SE423 Introduction to Agentic AI implementation. That project studied rule routing, tool invocation, failure handling and agent reliability. SE421 studies how prompt technique changes decisions given comparable evidence. The proposal specified Llama 3.3 70B. The historical repository and the validated live configuration identify nvidia/nemotron-3.5-super-vl-120b-a12b. The record does not establish why the proposed model changed.

## System and research contribution

1. DataGenerator creates seeded synthetic card histories and labelled scenarios. RuleEngine identifies Review transactions. SE421 excludes tied-time peers to prevent ambiguous ordering.
2. Three read-only C# tools retrieve the same card's earlier history and summary, and its synthetic country risk. Ground truth and ambiguity stay on the scoring side.
3. The original console menu uses Microsoft.Extensions.AI function invocation. The SE421 CLI adds versioned prompts and a sequential HTTP loop with the same tool implementations and reflection-generated function schemas. Explicit turns make strict validation, per-call budgeting and actual evidence receipts observable.
4. Configurations specify split, case count or explicit case IDs, prompt list and repetitions. Frozen manifests bind inputs, generation controls, code and runtime. Case files and attempt journals are atomic. Python generates denominator-aware reports, plots, card-cluster comparisons and a manual review worksheet.

## Baseline and limitations

Seed 42 yielded 394 historical transactions and 104 Review cases. The SE423 single-process archive records 47 correct of 67 firm decisions, 37 abstentions, 22 rejections among 63 actual fraud cases and 212 requests. The archive cannot recover strict JSON success or exact tool receipts. A compromised historical first run can illustrate disagreement but cannot validate controlled repeatability.

The five-step design, zero-shot/few-shot/private chain-of-thought comparison, explicit abstention, structured JSON, versioned refinement, bias analysis, consistency and human grounding review implement the midterm commitments. The written report, reproducible outputs and short demonstration are the final deliverables. ROADMAP.md tracks acceptance, PROGRESS.md records actual execution and docs/REQUIREMENTS_TRACEABILITY.md links each commitment to evidence.
