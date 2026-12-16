# SE421 fixed-prefix main comparison

The 100-case, two-repetition manifest remains frozen. This post-start scope change uses its first 30 cases, all seven prompts and repetition 1. It was made for time and free-endpoint request constraints after collection began; no labels or outcomes selected cases. Extra raw results are retained but excluded from this comparison.

Source identity: `291862346cb260cd61620f3a052531b5f144e797eddd5b04ca404f5360e44c7e`. Terminal scope: 210/210. Distinct cards: 19. Scope request reservations: 440. Full main archive: 210 terminal slots and 440 request reservations.

| Prompt | Valid / 30 | Correct / decided | Decided / 30 | Fraud detected / fraud | Fraud approved / fraud | Legit rejected / legit | Requests |
|---|---:|---:|---:|---:|---:|---:|---:|
| M0 | 30/30 | 10/19 | 19/30 | 2/17 | 4/17 | 5/13 | 67 |
| M1 | 30/30 | 9/19 | 19/30 | 1/17 | 7/17 | 3/13 | 60 |
| M2 | 30/30 | 9/21 | 21/30 | 1/17 | 7/17 | 5/13 | 60 |
| M3 | 30/30 | 9/23 | 23/30 | 1/17 | 9/17 | 5/13 | 69 |
| M4 | 30/30 | 11/21 | 21/30 | 3/17 | 7/17 | 3/13 | 62 |
| M5 | 29/30 | 7/16 | 16/30 | 0/17 | 7/17 | 2/13 | 60 |
| M6 | 30/30 | 8/23 | 23/30 | 0/17 | 13/17 | 2/13 | 62 |

Terminal format failures: 1. These remain in the 30-attempt denominator and were not rerun. Details are in summary.json.

## Primary matched contrasts

Correctness differences score a correct firm decision as one and abstention or an incorrect decision as zero. Intervals resample whole cards and are exploratory.

- M3 minus M2: 0/30 = 0.000; verdict agreement 26/30; 19 cards; card-bootstrap interval [-0.0967741935483871, 0.1].
- M4 minus M2: 2/30 = 0.067; verdict agreement 26/30; 19 cards; card-bootstrap interval [0, 0.14814814814814814].

## Repeatability from the completed feasibility study

The main 30-case scope has one repetition. Repeated-run agreement below comes only from the separate 8-case feasibility archive.

| Prompt | Same verdict across two repetitions |
|---|---:|
| P0 | 7/8 |
| P1 | 7/8 |
| P2 | 7/8 |
| P3 | 7/8 |
| P4 | 8/8 |
| P5 | 8/8 |
| P6 | 8/8 |

## Evidence review

The deterministic worksheet contains 21 sampled explanations with actual tool receipts. 0/210 final reasons contain a non-TL currency symbol or dollar wording; this is an automatic screen, not a human judgment. Reviewer fields for currency errors, unsupported claims and contradictions are blank. Human review remains pending.

These synthetic, card-clustered outcomes are descriptive. The scope change occurred after collection began. Do not treat feasibility repetitions as independent main-study cases.
