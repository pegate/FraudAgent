# Main held-out study (preliminary)

Attempted slots: 210 of 1400. Unique cases: 30.

| Condition | Valid decisions | Correct / decided | Decided / attempted | Rejected / all fraud | Approvals of fraud | Rejections of legitimate |
|---|---:|---:|---:|---:|---:|---:|
| M0 r1 | 30 | 10/19 | 19/30 | 2/17 | 4 | 5 |
| M1 r1 | 30 | 9/19 | 19/30 | 1/17 | 7 | 3 |
| M2 r1 | 30 | 9/21 | 21/30 | 1/17 | 7 | 5 |
| M3 r1 | 30 | 9/23 | 23/30 | 1/17 | 9 | 5 |
| M4 r1 | 30 | 11/21 | 21/30 | 3/17 | 7 | 3 |
| M5 r1 | 29 | 7/16 | 16/30 | 0/17 | 7 | 2 |
| M6 r1 | 30 | 8/23 | 23/30 | 0/17 | 13 | 2 |

## Metrics

| Condition | Metric | Numerator | Denominator | Value |
|---|---|---:|---:|---:|---:|
| M0 r1 | selective_accuracy | 10 | 19 | 0.5263 |
| M0 r1 | coverage | 19 | 30 | 0.6333 |
| M0 r1 | uncertain_rate | 11 | 30 | 0.3667 |
| M0 r1 | fraud_precision | 2 | 7 | 0.2857 |
| M0 r1 | decided_fraud_recall | 2 | 6 | 0.3333 |
| M0 r1 | fraud_detection | 2 | 17 | 0.1176 |
| M0 r1 | false_approval | 4 | 17 | 0.2353 |
| M0 r1 | false_rejection | 5 | 13 | 0.3846 |
| M0 r1 | f1_decided | 4 | 13 | 0.3077 |
| M0 r1 | operational_failure | 1 | 30 | 0.0333 |
| M0 r1 | requests_per_case | 67 | 30 | 2.2333 |
| M0 r1 | tools_per_case | 102 | 30 | 3.4000 |
| M0 r1 | json_valid | 30 | 30 | 1.0000 |
| M0 r1 | schema_valid | 30 | 30 | 1.0000 |
| M1 r1 | selective_accuracy | 9 | 19 | 0.4737 |
| M1 r1 | coverage | 19 | 30 | 0.6333 |
| M1 r1 | uncertain_rate | 11 | 30 | 0.3667 |
| M1 r1 | fraud_precision | 1 | 4 | 0.2500 |
| M1 r1 | decided_fraud_recall | 1 | 8 | 0.1250 |
| M1 r1 | fraud_detection | 1 | 17 | 0.0588 |
| M1 r1 | false_approval | 7 | 17 | 0.4118 |
| M1 r1 | false_rejection | 3 | 13 | 0.2308 |
| M1 r1 | f1_decided | 2 | 12 | 0.1667 |
| M1 r1 | operational_failure | 0 | 30 | 0.0000 |
| M1 r1 | requests_per_case | 60 | 30 | 2.0000 |
| M1 r1 | tools_per_case | 90 | 30 | 3.0000 |
| M1 r1 | json_valid | 30 | 30 | 1.0000 |
| M1 r1 | schema_valid | 30 | 30 | 1.0000 |
| M2 r1 | selective_accuracy | 9 | 21 | 0.4286 |
| M2 r1 | coverage | 21 | 30 | 0.7000 |
| M2 r1 | uncertain_rate | 9 | 30 | 0.3000 |
| M2 r1 | fraud_precision | 1 | 6 | 0.1667 |
| M2 r1 | decided_fraud_recall | 1 | 8 | 0.1250 |
| M2 r1 | fraud_detection | 1 | 17 | 0.0588 |
| M2 r1 | false_approval | 7 | 17 | 0.4118 |
| M2 r1 | false_rejection | 5 | 13 | 0.3846 |
| M2 r1 | f1_decided | 2 | 14 | 0.1429 |
| M2 r1 | operational_failure | 0 | 30 | 0.0000 |
| M2 r1 | requests_per_case | 60 | 30 | 2.0000 |
| M2 r1 | tools_per_case | 90 | 30 | 3.0000 |
| M2 r1 | json_valid | 30 | 30 | 1.0000 |
| M2 r1 | schema_valid | 30 | 30 | 1.0000 |
| M3 r1 | selective_accuracy | 9 | 23 | 0.3913 |
| M3 r1 | coverage | 23 | 30 | 0.7667 |
| M3 r1 | uncertain_rate | 7 | 30 | 0.2333 |
| M3 r1 | fraud_precision | 1 | 6 | 0.1667 |
| M3 r1 | decided_fraud_recall | 1 | 10 | 0.1000 |
| M3 r1 | fraud_detection | 1 | 17 | 0.0588 |
| M3 r1 | false_approval | 9 | 17 | 0.5294 |
| M3 r1 | false_rejection | 5 | 13 | 0.3846 |
| M3 r1 | f1_decided | 2 | 16 | 0.1250 |
| M3 r1 | operational_failure | 0 | 30 | 0.0000 |
| M3 r1 | requests_per_case | 69 | 30 | 2.3000 |
| M3 r1 | tools_per_case | 107 | 30 | 3.5667 |
| M3 r1 | json_valid | 30 | 30 | 1.0000 |
| M3 r1 | schema_valid | 30 | 30 | 1.0000 |
| M4 r1 | selective_accuracy | 11 | 21 | 0.5238 |
| M4 r1 | coverage | 21 | 30 | 0.7000 |
| M4 r1 | uncertain_rate | 9 | 30 | 0.3000 |
| M4 r1 | fraud_precision | 3 | 6 | 0.5000 |
| M4 r1 | decided_fraud_recall | 3 | 10 | 0.3000 |
| M4 r1 | fraud_detection | 3 | 17 | 0.1765 |
| M4 r1 | false_approval | 7 | 17 | 0.4118 |
| M4 r1 | false_rejection | 3 | 13 | 0.2308 |
| M4 r1 | f1_decided | 6 | 16 | 0.3750 |
| M4 r1 | operational_failure | 0 | 30 | 0.0000 |
| M4 r1 | requests_per_case | 62 | 30 | 2.0667 |
| M4 r1 | tools_per_case | 93 | 30 | 3.1000 |
| M4 r1 | json_valid | 30 | 30 | 1.0000 |
| M4 r1 | schema_valid | 30 | 30 | 1.0000 |
| M5 r1 | selective_accuracy | 7 | 16 | 0.4375 |
| M5 r1 | coverage | 16 | 30 | 0.5333 |
| M5 r1 | uncertain_rate | 13 | 29 | 0.4483 |
| M5 r1 | fraud_precision | 0 | 2 | 0.0000 |
| M5 r1 | decided_fraud_recall | 0 | 7 | 0.0000 |
| M5 r1 | fraud_detection | 0 | 17 | 0.0000 |
| M5 r1 | false_approval | 7 | 17 | 0.4118 |
| M5 r1 | false_rejection | 2 | 13 | 0.1538 |
| M5 r1 | f1_decided | 0 | 9 | 0.0000 |
| M5 r1 | operational_failure | 0 | 30 | 0.0000 |
| M5 r1 | requests_per_case | 60 | 30 | 2.0000 |
| M5 r1 | tools_per_case | 90 | 30 | 3.0000 |
| M5 r1 | json_valid | 29 | 30 | 0.9667 |
| M5 r1 | schema_valid | 29 | 30 | 0.9667 |
| M6 r1 | selective_accuracy | 8 | 23 | 0.3478 |
| M6 r1 | coverage | 23 | 30 | 0.7667 |
| M6 r1 | uncertain_rate | 7 | 30 | 0.2333 |
| M6 r1 | fraud_precision | 0 | 2 | 0.0000 |
| M6 r1 | decided_fraud_recall | 0 | 13 | 0.0000 |
| M6 r1 | fraud_detection | 0 | 17 | 0.0000 |
| M6 r1 | false_approval | 13 | 17 | 0.7647 |
| M6 r1 | false_rejection | 2 | 13 | 0.1538 |
| M6 r1 | f1_decided | 0 | 15 | 0.0000 |
| M6 r1 | operational_failure | 0 | 30 | 0.0000 |
| M6 r1 | requests_per_case | 62 | 30 | 2.0667 |
| M6 r1 | tools_per_case | 94 | 30 | 3.1333 |
| M6 r1 | json_valid | 30 | 30 | 1.0000 |
| M6 r1 | schema_valid | 30 | 30 | 1.0000 |

## Matched comparisons

Differences use correct firm decisions per matched valid case. The interval resamples cards.

- M1 r1 minus M2 r1. Agreement 22/30. Cards 19. Correctness difference 0.0. Exploratory interval [-0.1, 0.09375].

- M2 r1 minus M0 r1. Agreement 27/30. Cards 19. Correctness difference -0.03333333333333333. Exploratory interval [-0.125, 0].

- M3 r1 minus M2 r1. Agreement 26/30. Cards 19. Correctness difference 0.0. Exploratory interval [-0.0967741935483871, 0.1].

- M4 r1 minus M2 r1. Agreement 26/30. Cards 19. Correctness difference 0.06666666666666667. Exploratory interval [0, 0.14814814814814814].

- M5 r1 minus M2 r1. Agreement 25/29. Cards 18. Correctness difference -0.034482758620689655. Exploratory interval [-0.125, 0].

- M6 r1 minus M4 r1. Agreement 20/30. Cards 19. Correctness difference -0.1. Exploratory interval [-0.20833333333333334, 0].

## Grounding checks

| Condition | Explanations with unmatched numbers | Missing history or statistics receipt |
|---|---:|---:|
| M0 r1 | 6/30 | 0/30 |
| M1 r1 | 15/30 | 0/30 |
| M2 r1 | 8/30 | 0/30 |
| M3 r1 | 2/30 | 0/30 |
| M4 r1 | 11/30 | 0/30 |
| M5 r1 | 11/29 | 0/29 |
| M6 r1 | 18/30 | 0/30 |

An unmatched number is a review flag. Rounded values and derived comparisons can be correct. Matching a number alone cannot establish grounding. Historical evidence was reconstructed. Human judgements are pending.

Confusion matrices, group denominators and failures are in summary.json. Reviewers can copy grounding-template.csv before annotating it. Numerical flags require human interpretation.
