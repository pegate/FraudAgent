# Prompt-engineered fraud investigation on synthetic card transactions

## Research question

How do demonstrations and a systematic pre-answer assessment instruction change decisions, abstention and evidential support for the same flagged transactions? P2 provides a structured zero-shot reference. P3 appends three independent demonstrations. P4 appends a private assessment instruction. The experiment observes only chosen tools and final structured answers. Additional conditions examine the original SE423 instruction, a basic zero-shot prompt, explicit uncertainty guidance and a development-informed refinement.

## Method

Few-shot prompting supplies input-output demonstrations within the model context. P3 applies that design to the three available verdicts. Earlier chain-of-thought studies elicited intermediate steps through examples or a zero-shot instruction. P4 adapts the instruction to evidence assessment while collecting only the final verdict and justification. [Brown et al., 2020](https://arxiv.org/abs/2005.14165) · [Wei et al., 2022](https://arxiv.org/abs/2201.11903) · [Kojima et al., 2022](https://arxiv.org/abs/2205.11916)

Selective classification evaluates the trade-off between decisions made and errors among those decisions. Here the bank's human-review outcome is an abstention. A confident rejection still counts as a classification and may be wrong. This distinction determines the coverage and fraud-recall denominators. [Geifman and El-Yaniv, 2017](https://papers.neurips.cc/paper_files/paper/2017/hash/4a8423d5e91fda00bb7e46540e2b0cf1-Abstract.html)

All live conditions use the NVIDIA-hosted Nemotron 3.5 Super model at temperature zero and share three read-only tool implementations. Each tool sees only earlier same-card transactions. Two development cases test compatibility. Eight independently selected held-out cases form the repeated comparison. All eligible prompts investigate the same cases. Order rotates between cases. Labels are attached for scoring after model interaction. The manifest binds prompt, dataset, case selection, runtime, model, harness code and protocol. Report coverage beside selective accuracy. Report fraud detection among all actual fraud cases beside recall conditional on receiving a firm decision.

## Historical reference

The clean SE423 run returned 67 firm decisions on 104 Review transactions. Of these, 47 were correct. It rejected 22 of 35 frauds that received a firm decision and 22 of 63 frauds overall. Thirteen fraudulent transactions were approved and seven legitimate transactions were rejected. The remaining 37 transactions went to human review. These outcomes illustrate why decided-only accuracy can obscure missed fraud.

| Actual class | Approve | Reject | Uncertain |
|---|---:|---:|---:|
| Legitimate | 25 | 7 | 9 |
| Fraud | 13 | 22 | 28 |

The 73 ambiguous cases had 44 firm decisions, of which 35 were correct. Among the 31 other cases, 12 of 23 firm decisions were correct. The model made a firm decision in only one of eight cases with fewer than three earlier purchases. Risk-category coverage varied from 27/56 for synthetic Medium to 12/13 for High. Scenario construction affects both labels and geography. These are descriptive subgroup differences.

Historical explanations contained numeric claims requiring reconciliation in 33/104 cases under the simple numeric screen. Some contain derived comparisons such as ratios. Exact historical receipts and raw schema compliance were unavailable. Agreement with the earlier concurrency-affected archive was 97/104. Its request counts and stability evidence have limited interpretability. [Historical analysis](../reports/historical/report.md)

## Development pilot

All six outputs satisfied strict JSON/schema validation. Every output had history, summary and country-risk receipts. Each case-condition used two API requests and three tool invocations. The initial counter advanced by 12, matching the 12 recorded dispatches.

| Development transaction | Actual | P2 structured | P3 few-shot | P4 systematic |
|---|---|---|---|---|
| dc82fc7de5b6f | Fraud | Uncertain | Uncertain | Reject |
| dceef5d67735f | Legit | Approve | Approve | Approve |

The first case concerned a 3753.90 TL travel purchase in Spain. The prior maximum was 4204.94 TL and the card had no purchases in the previous 24 hours. The country was new to the card. This combination gave a concrete instance of prompt-dependent abstention. One changed verdict in a two-case pilot does not establish a technique advantage. The second case produced the same verdict across all three conditions. [Pilot metrics and paired results](../reports/pilot/report.md)

## Held-out comparison

The frozen design completed all 112 slots: eight cases, seven conditions and two repetitions. All 112 terminal outputs passed strict JSON and schema checks. The confirmation archive records 229 API request reservations. One P0 r1 slot had an operational failure before reaching a valid terminal result. The table pools repetitions for a compact comparison; each prompt saw the same eight cases twice. Selective accuracy counts only firm decisions. Fraud detection counts every fraudulent case, including abstentions, in its denominator.

| Prompt | Correct / decided | Decided / attempted | Fraud rejected / fraud attempts | Fraud approved / fraud attempts |
|---|---:|---:|---:|---:|
| P0 original | 5/11 | 11/16 | 2/10 | 6/10 |
| P1 basic zero-shot | 6/13 | 13/16 | 2/10 | 7/10 |
| P2 structured zero-shot | 5/11 | 11/16 | 2/10 | 6/10 |
| P3 few-shot | 6/13 | 13/16 | 2/10 | 7/10 |
| P4 systematic assessment | 6/12 | 12/16 | 2/10 | 6/10 |
| P5 uncertainty guidance | 6/12 | 12/16 | 2/10 | 6/10 |
| P6 incomplete-history refinement | 6/14 | 14/16 | 2/10 | 8/10 |

On the primary matched comparisons, P3 and P4 each improved the correct-firm-decision indicator over P2 by 1/8 in repetition 1 and 0/8 in repetition 2. All prompts detected the same two of ten fraudulent attempts across repetitions; increased coverage in P1, P3 and P6 also increased false approvals. No prompt rejected a legitimate case. These are descriptive results from eight clustered synthetic cases, not evidence of a reliable population-level advantage. [Complete report](../reports/confirmation/report.md)

## Interpretation and limits

This study measures prompt effects conditional on a synthetic generator and rule-based Review selection. Its labels encode scripted scenarios. Generalization to other banks, countries, models or populations requires independent data. The private assessment instruction reveals nothing about unobserved model reasoning. JSON compliance verifies form. Grounding requires human review against the evidence. Determining the causal effect of JSON formatting or permitting abstention separately would require additional experimental arms. Human worksheet decisions remain pending until reviewed by the team.
