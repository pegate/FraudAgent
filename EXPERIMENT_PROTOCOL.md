# SE421 experimental protocol, revision 1

## Questions and hypotheses

On synthetic rule-routed Review cases, does adding demonstrations (P3) or a private systematic assessment instruction (P4) to the same structured zero-shot core (P2) change decision quality, coverage, grounding and repeatability? P3 may anchor the decision boundary. P4 may improve evidence checking. Internal reasoning cannot be observed or verified. P5 tests abstention under conflicting evidence. P6 tests careful use of incomplete history windows. All are hypotheses. Evaluate gains in selective accuracy jointly with coverage, false approvals and false rejections.

## Splits and sampling

SE423 seed 42 is a retrospective benchmark. Its 104 review results have been seen. The same generator creates separate 30-card development (42101) and evaluation (42102) populations. Hash-based, split-prefixed identifiers obscure chronological numbering. Each split retains its full card history. Rule eligibility in SE421 counts the current transaction and strictly earlier peers. Historical replay keeps its original rule. Select Review IDs by ascending SHA-256 of the literal SE421-selection-v1/ followed by the case ID, without using labels, model outcomes or ambiguity. Custom configurations can explicitly enumerate eligible IDs. Neither examples nor prompt refinement use held-out cases. Handwritten few-shot examples contain invented summaries without transaction IDs. P6 development provenance is in DECISIONS.md.

Two development cases across P2/P3/P4 establish transport, tools, counters and output compatibility. Pilot lifetime ceiling 40 dispatch reservations including retries. The small confirmatory comparison uses eight independently ranked held-out cases across all seven prompts and two repetitions (112 slots). This is a feasibility study. Eight paired cases limit inferential power. Use the same case order, rotate prompt order by case and repetition, and interleave conditions within cases. A partial block is identified in comparisons. Freeze the manifest before the first request for each split. Keep the same dataset, evidence availability, three tool definitions, endpoint, model, zero temperature, six tool rounds, final JSON schema, runtime and source hash. Tools chosen by the model are an outcome. Chat uses provider defaults for unspecified generation settings. The hosted model revision may change. Only instruction text varies across conditions.

## Measurements

Reject predicts Fraud, Approve predicts Legit. TP/FP are rejected fraud/legitimate cases. FN/TN are approved fraud/legitimate cases. U is a valid Uncertain decision. D = TP+TN+FP+FN. V = D+U. N is the number of distinct attempted slots, including failures. Each repetition is reported separately. Every rate is exported with numerator and denominator. Zero denominators yield null. Historical strict JSON/schema rates are unavailable.

| Metric | Numerator / denominator |
|---|---|
| Selective accuracy | (TP+TN)/D |
| Coverage | D/N |
| Uncertain rate | U/V |
| Fraud precision | TP/(TP+FP) |
| Decided fraud recall | TP/(TP+FN) |
| Fraud detection rate | TP/all attempted actual fraud including abstentions and failures |
| False approval, false rejection | FN/all attempted fraud, FP/all attempted legitimate |
| F1 on decided cases | 2TP/(2TP+FP+FN) |
| Valid JSON, valid schema | valid final outputs / received final outputs with observable validation |
| Operational failure rate | slots with at least one infrastructure failure or interrupted attempt / N; output-format errors reported separately |
| Mean requests, mean tool calls | total dispatch reservations or observed invocations across attempts / N |
| Cross-run agreement | equal three-way decisions / IDs with valid decisions in both specified repetitions |
| Paired correctness difference | mean difference of indicators of a correct firm decision on matched cases with valid decisions in both arms; abstention scores zero |

Output objects require exactly verdict and nonempty reason with correct JSON types and case. Prose, reasoning envelopes and code fences around JSON fail strict parsing. API/transport failures, tool failure, truncation and loop exhaustion are distinct from model abstention. Data are checkpointed per slot. An interrupted dispatch reservation may exceed delivered requests. Record it conservatively. Repeated temporal failures may be resumed using the same identity; only the terminal model response informs accuracy. Account for prior attempts in usage and operational failure rates. Preserve provider cooldowns and stop on transport failures. Use the lower of configured and 750 daily requests and any known lower provider ceiling. Reserve seven requests per new case. Resume on a later eligible day when necessary. Never start another simultaneous experiment worker.

## Analysis and review

Primary pairings are P3 minus P2 and P4 minus P2 within the same run and IDs. Use deterministic resampling of whole cards for exploratory paired percentile intervals (seed 421, 2000 draws). Disclose matched case and card counts. Interpret small clusters and partial runs descriptively. Report stability across repetitions without treating repeated rows as independent cases. Stratify by ambiguity, prior count (<3), current amount (<3000 vs at least 3000 TL), synthetic risk and amount above prior maximum. Synthetic subgroups describe simulator behavior only.

For grounding, retain actual tool receipts. Historical maximum available outputs are reconstructed with default history length. Record that distinction per row. Flag numeric claims that need review by comparing numbers to supplied transaction and tool evidence. Derived ratios, dates and rounding may produce false flags, and matching numbers do not prove a claim. Select examples deterministically by hashed transaction ID within condition, including each observed verdict when available. Reviewers split reasons into factual claims, check each against the evidence and record supported, unsupported and contradicted claims. Mark supported, mixed, unsupported, contradicted or insufficient evidence, with notes. A second reader should independently resolve disputed decisions. Leave assessment fields empty until human review. Study overconfidence as decisive errors and unsupported firm claims. No probability calibration is possible.

Local artifacts contain synthetic transactions, safe final explanations and evidence. No raw provider payloads, hidden reasoning or credentials. Preserve source versions, prompt parts, frozen manifests, dataset bytes and attempt logs. Report historical, development, held-out and mock outputs separately. Publish measured prompt effects only when matched live results exist.
