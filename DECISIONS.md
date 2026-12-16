# Decision log

| Decision | Motivation and evidence |
|---|---|
| Preserve the historical compiled system string and check P0 byte-for-byte at runtime | Historical replay requires the exact effective prompt. LF checkout rules and a known SHA-256 digest protect it. |
| Use a separate runner and output tree, with a shared atomic daily counter | Historical cache keys contained only transaction ID. Interrupted and concurrent writers could contaminate evaluations. |
| Add one optional generator seed and replace public identifiers in new splits | The original seed remains reproducible. Distinct identifiers prevent joins across populations and hide chronological numbering from the model. |
| Use strictly earlier peers plus the current transaction for SE421 routing | Two records can have equal timestamps without a reliable order. Historical reproduction still uses the original rule. |
| Assemble P2/P3/P4 from a common core | Only the experimental addition differs. All receive the same tool schemas, model, cases and output requirements. |
| Use qualitative independent demonstrations | All three examples have distinct fictional amounts and cover the three verdicts. The tests check the answers, arithmetic, identifiers and split separation. |
| Treat P6 v1.0 as a refinement of P4 v1.0 using development evidence | On seed 42101, 3 of 106 Review contexts had a summary maximum above every item in the default recent-history list. In dc623e1fea09c the ten displayed items had a maximum of 1679.83 TL, while the summary over 14 records gave 2850.83 TL. P6 instructs the model to distinguish windowed evidence from the complete history. The observation used tool evidence only. It establishes a failure opportunity, without measuring a prompt benefit. |
| Use eight matched evaluation cases and two repetitions | This yields 112 planned observations across seven conditions under a sequential API budget. Comparisons are exploratory at the card level. |
| Freeze UTF-8/LF data and manifest serialization | The initial pre-dispatch build revealed a CRLF difference between .NET serialization and Git checkout. Normalized before the first pilot request. Frozen datasets and hashes now survive a fresh checkout. |
| Use the NVIDIA-hosted prototype endpoint | The official model page lists this model and endpoint as free for prototyping. Preflight confirms the configured host, model and request ceiling. Provider rate limits still apply. [NVIDIA model page](https://build.nvidia.com/nvidia/nemotron-3.5-super-vl-120b-a12b/build) |
| Close confirmation execution at the frozen 112-slot identity and retain human review as pending | The complete archive verified 112 terminal slots and 229 request reservations. Automated analysis and PDF generation succeeded. Eight unique cases are too few to claim a general prompt advantage, and numeric grounding flags have not received human adjudication. |
