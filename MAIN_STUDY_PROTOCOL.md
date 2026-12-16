# SE421 main comparative study protocol, revision 1

## Frozen design

Use 100 distinct Review-eligible transactions from the held-out seed 42102 dataset. Exclude every transaction in the frozen eight-case confirmation manifest. Rank the remaining eligible transaction IDs by SHA-256 of `SE421-main-selection-v1/` plus the ID, in ascending hexadecimal order, and take the first 100. This selection uses IDs and routing only; labels, ambiguity and prior model outcomes do not enter selection. Transactions can share a card, so analyze card dependence. Store the ordered IDs explicitly in the main config. No feasibility transaction may enter the main run.

Compare M0 through M6 on each selected transaction with two repetitions, for 1,400 planned slots. M0 through M6 correspond to P0 through P6 with the same explicit TL context appended to each instruction. M3 uses a new version of the three fictional examples; the originals remain intact. The 2,900 TL high-risk example is Review-eligible because it is below the rule engine's greater-than-3,000 TL high-amount threshold and has no burst. The other examples carry a medium-risk flag. Test each example with the C# rule engine. Preserve the original P0 and all P-series prompt files.

Only prompt instruction text varies. Hold the dataset, model, endpoint, temperature zero, tool definitions, six tool rounds, final JSON schema and sequential runner fixed. The protocol's SHA-256 digest is embedded in the main study ID and checked by the coordinator before each run. Freeze the manifest, full protocol, ordered cases and prompt hashes before the first main-study request. Do not refine prompts or sampling based on main outcomes. Any change to these inputs requires a new study ID.

## Execution and accounting

Use the NVIDIA-hosted free endpoint through Settings.Load and the existing persistent daily counter. The runner reserves seven requests before a new slot. Respect the lower of the configured, provider and 750-request daily limits. Use one sequential worker. Skip completed slots after restart. On quota exhaustion, wait for the next local counter day. On 429, honor the provider cooldown. On temporary network or provider failure, pause and retry conservatively, with a finite retry budget. Log progress durably. Stop on identity drift, invalid checkpoints or persistent failures. Generate analysis and verify the archive only when every planned slot has a terminal result. Never reset the counter.

## Outcomes and review

Use the metric definitions in EXPERIMENT_PROTOCOL.md. Primary matched contrasts are M3 minus M2 and M4 minus M2 for correct firm decision, coverage and false approvals. Report each repetition and pooled descriptive counts, with card-clustered exploratory intervals. Interpret all outcomes in this synthetic Review population; a hosted model can change over time. Audit final explanations against transaction and saved tool evidence. The worksheet must separate wrong currency symbols, unsupported factual claims and contradicted claims. Leave reviewer fields blank until a human completes them. Preserve all failed and interrupted attempts. Do not store provider response bodies, credentials or hidden reasoning.
