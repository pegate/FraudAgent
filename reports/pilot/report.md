# Development pilot (complete)

Attempted slots: 6 of 6. Unique cases: 2.

| Condition | Valid decisions | Correct / decided | Decided / attempted | Rejected / all fraud | Approvals of fraud | Rejections of legitimate |
|---|---:|---:|---:|---:|---:|---:|
| P2 r1 | 2 | 1/1 | 1/2 | 0/1 | 0 | 0 |
| P3 r1 | 2 | 1/1 | 1/2 | 0/1 | 0 | 0 |
| P4 r1 | 2 | 2/2 | 2/2 | 1/1 | 0 | 0 |

## Metrics

| Condition | Metric | Numerator | Denominator | Value |
|---|---|---:|---:|---:|---:|
| P2 r1 | selective_accuracy | 1 | 1 | 1.0000 |
| P2 r1 | coverage | 1 | 2 | 0.5000 |
| P2 r1 | uncertain_rate | 1 | 2 | 0.5000 |
| P2 r1 | fraud_precision | 0 | 0 | undefined |
| P2 r1 | decided_fraud_recall | 0 | 0 | undefined |
| P2 r1 | fraud_detection | 0 | 1 | 0.0000 |
| P2 r1 | false_approval | 0 | 1 | 0.0000 |
| P2 r1 | false_rejection | 0 | 1 | 0.0000 |
| P2 r1 | f1_decided | 0 | 0 | undefined |
| P2 r1 | operational_failure | 0 | 2 | 0.0000 |
| P2 r1 | requests_per_case | 4 | 2 | 2.0000 |
| P2 r1 | tools_per_case | 6 | 2 | 3.0000 |
| P2 r1 | json_valid | 2 | 2 | 1.0000 |
| P2 r1 | schema_valid | 2 | 2 | 1.0000 |
| P3 r1 | selective_accuracy | 1 | 1 | 1.0000 |
| P3 r1 | coverage | 1 | 2 | 0.5000 |
| P3 r1 | uncertain_rate | 1 | 2 | 0.5000 |
| P3 r1 | fraud_precision | 0 | 0 | undefined |
| P3 r1 | decided_fraud_recall | 0 | 0 | undefined |
| P3 r1 | fraud_detection | 0 | 1 | 0.0000 |
| P3 r1 | false_approval | 0 | 1 | 0.0000 |
| P3 r1 | false_rejection | 0 | 1 | 0.0000 |
| P3 r1 | f1_decided | 0 | 0 | undefined |
| P3 r1 | operational_failure | 0 | 2 | 0.0000 |
| P3 r1 | requests_per_case | 4 | 2 | 2.0000 |
| P3 r1 | tools_per_case | 6 | 2 | 3.0000 |
| P3 r1 | json_valid | 2 | 2 | 1.0000 |
| P3 r1 | schema_valid | 2 | 2 | 1.0000 |
| P4 r1 | selective_accuracy | 2 | 2 | 1.0000 |
| P4 r1 | coverage | 2 | 2 | 1.0000 |
| P4 r1 | uncertain_rate | 0 | 2 | 0.0000 |
| P4 r1 | fraud_precision | 1 | 1 | 1.0000 |
| P4 r1 | decided_fraud_recall | 1 | 1 | 1.0000 |
| P4 r1 | fraud_detection | 1 | 1 | 1.0000 |
| P4 r1 | false_approval | 0 | 1 | 0.0000 |
| P4 r1 | false_rejection | 0 | 1 | 0.0000 |
| P4 r1 | f1_decided | 2 | 2 | 1.0000 |
| P4 r1 | operational_failure | 0 | 2 | 0.0000 |
| P4 r1 | requests_per_case | 4 | 2 | 2.0000 |
| P4 r1 | tools_per_case | 6 | 2 | 3.0000 |
| P4 r1 | json_valid | 2 | 2 | 1.0000 |
| P4 r1 | schema_valid | 2 | 2 | 1.0000 |

## Matched comparisons

Differences use correct firm decisions per matched valid case. The interval resamples cards.

- P3 r1 minus P2 r1. Agreement 2/2. Cards 2. Correctness difference 0.0. Exploratory interval [0, 0].

- P4 r1 minus P2 r1. Agreement 1/2. Cards 2. Correctness difference 0.5. Exploratory interval [0, 1].

## Grounding checks

| Condition | Explanations with unmatched numbers | Missing history or statistics receipt |
|---|---:|---:|
| P2 r1 | 1/2 | 0/2 |
| P3 r1 | 0/2 | 0/2 |
| P4 r1 | 2/2 | 0/2 |

An unmatched number is a review flag. Rounded values and derived comparisons can be correct. Matching a number alone cannot establish grounding. Historical evidence was reconstructed. Human judgements are pending.

Confusion matrices, group denominators and failures are in summary.json. Reviewers can copy grounding-template.csv before annotating it. Numerical flags require human interpretation.
