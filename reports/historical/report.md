# Historical SE423 benchmark

Attempted slots: 104 of 104. Unique cases: 104.

| Condition | Valid decisions | Correct / decided | Decided / attempted | Rejected / all fraud | Approvals of fraud | Rejections of legitimate |
|---|---:|---:|---:|---:|---:|---:|
| P0 r1 | 104 | 47/67 | 67/104 | 22/63 | 13 | 7 |

## Metrics

| Condition | Metric | Numerator | Denominator | Value |
|---|---|---:|---:|---:|---:|
| P0 r1 | selective_accuracy | 47 | 67 | 0.7015 |
| P0 r1 | coverage | 67 | 104 | 0.6442 |
| P0 r1 | uncertain_rate | 37 | 104 | 0.3558 |
| P0 r1 | fraud_precision | 22 | 29 | 0.7586 |
| P0 r1 | decided_fraud_recall | 22 | 35 | 0.6286 |
| P0 r1 | fraud_detection | 22 | 63 | 0.3492 |
| P0 r1 | false_approval | 13 | 63 | 0.2063 |
| P0 r1 | false_rejection | 7 | 41 | 0.1707 |
| P0 r1 | f1_decided | 44 | 64 | 0.6875 |
| P0 r1 | operational_failure | 0 | 104 | 0.0000 |
| P0 r1 | requests_per_case | 212 | 104 | 2.0385 |
| P0 r1 | tools_per_case | 324 | 104 | 3.1154 |
| P0 r1 | json_valid | 0 | 0 | undefined |
| P0 r1 | schema_valid | 0 | 0 | undefined |

## Matched comparisons

Differences use correct firm decisions per matched valid case. The interval resamples cards.

- SE423 agreement with concurrency-affected run. Agreement 97/104. Cards 28. Correctness difference 0.009615384615384616. Exploratory interval [-0.021052631578947368, 0.043010752688172046].

## Grounding checks

| Condition | Explanations with unmatched numbers | Missing history or statistics receipt |
|---|---:|---:|
| P0 r1 | 33/104 | undefined |

An unmatched number is a review flag. Rounded values and derived comparisons can be correct. Matching a number alone cannot establish grounding. Historical evidence was reconstructed. Human judgements are pending.

Confusion matrices, group denominators and failures are in summary.json. Reviewers can copy grounding-template.csv before annotating it. Numerical flags require human interpretation.
