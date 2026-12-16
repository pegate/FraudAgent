# Prompt library and five-step design

Print the exact effective instruction with `dotnet run --project src -- prompt P3`. The source of each version is the ordered list of text parts in research/prompts/library.json. Parts are joined by two LF characters. The loader hashes the UTF-8 bytes actually placed in the system message. Descriptions, objectives, hypotheses, weaknesses and change history are stored beside each identifier. Frozen manifests retain the selected hashes.

| Version | Task definition | Role assignment | Formatting | Context | Refinement |
|---|---|---|---|---|---|
| P0 1.0 | Investigate a Review case | Historical bank fraud analyst | Single verdict and short numerical reason | Original history, statistics, conditional risk instructions | Immutable reference |
| P1 1.0 | Choose a verdict | Bank analyst | Three labels and short reason | Current case and required tools | Minimal zero-shot comparator |
| P2 1.0 | Compare current behavior with earlier evidence | Bank analyst | Exact object and concise justification | P1 inputs plus explicit decision thresholds | Structured zero-shot core |
| P3 1.0 | Same as P2 | Same as P2 | Same as P2 | Add three synthetic demonstrations to P2 | Tests example-guided boundaries |
| P4 1.0 | Same as P2 | Same as P2 | Same as P2 | Same as P2 | Adds a private systematic assessment instruction |
| P5 1.0 | Resolve conflicting and missing evidence | Same as P2 | Same as P2 | P2 plus explicit uncertainty and geography guidance | Tests overconfidence mitigation |
| P6 1.0 | Verify scope of comparisons | Same as P2 | Same as P2 | P4 plus a development-derived history-window check | Distinguish whole-history claims and recent examples |

P3 illustrates a purchase bracketed by prior grocery amounts, a purchase over eleven times the previous maximum in a new high-risk country, and a higher purchase with only one prior observation. All are separate hypothetical cases. P4 requests only the final verdict and evidence-based reason. The comparison measures the effect of the instruction. Internal reasoning remains unobservable.

Compare measured effects in reports for the same frozen study, repetition and case IDs. Historical and pilot metrics have different populations. Report the matched denominator for all claims. Record a new prompt version and new experiment identity before evaluating any later textual change.
