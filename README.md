# FraudAgent

## SE421 prompt engineering study

**Prompt-Engineered Fraud Investigation Assistant: Designing and Evaluating Prompts for Reviewing Suspicious Card Transactions** extends the SE423 application with seven versioned prompts, matched synthetic cases, independent development and held-out populations, strict JSON validation and repeatable experiment reports.

Start with the [research commands](docs/SE421_USAGE.md), [current findings](docs/SE421_COMPARISON.md), [progress record](PROGRESS.md) and [seven-minute presentation](docs/PRESENTATION.md). The [protocol](EXPERIMENT_PROTOCOL.md) defines metrics, controls and limitations. The [prompt design](docs/PROMPT_DESIGN.md) identifies the five-step framework and the shared comparison core.

Run the offline demonstration with dotnet run --project src -- demo T0018. Run the automated checks with dotnet run --project tests and python -m unittest discover -s tests -v. The original SE423 application and historical findings are documented below.

## Overview

FraudAgent is a small .NET 10 console application that investigates suspicious card transactions. A rule-based engine makes the first decision on synthetic transaction data; only the transactions it flags as "Review" are handed to an LLM agent. The agent calls read-only tools to look at the card's past behaviour and returns a verdict (`Approve`, `Reject` or `Uncertain`) with a short reason. The project includes an evaluation that compares the agent with rule-only baselines. It was built as a school project and kept deliberately simple: no extra layers, no interfaces, and only two NuGet packages (`Microsoft.Extensions.AI` and `Microsoft.Extensions.AI.OpenAI`).

## Architecture

```mermaid
flowchart TD
    T["Transaction"] --> R{"Rule engine<br/>(country, amount, burst)"}
    R -->|"no rule triggered"| A["Approve"]
    R -->|"high-risk country + high amount or burst"| X["Reject"]
    R -->|"any other trigger"| V["Review"]
    V --> AG["LLM agent<br/>(tool-calling loop)"]
    AG <-->|"tool calls / results"| TL["Read-only tools<br/>GetCardHistory<br/>GetCardStatistics<br/>GetCountryRisk"]
    AG --> J["Verdict JSON<br/>Approve / Reject / Uncertain<br/>(Uncertain goes to a human)"]

    subgraph G["Guardrails"]
        direction TB
        G1["Max 6 tool turns"]
        G2["Read-only tools, past data only"]
        G3["JSON schema validation"]
        G4["Retry on 429 / 5xx"]
        G5["Daily request counter"]
    end
    AG -.-> G
```

The same diagram is stored in [docs/architecture.mmd](docs/architecture.mmd).

Rule engine policy: no rule triggered gives `Approve`; `HighRiskCountry` together with `HighAmount` or `Burst` gives `Reject`; anything else gives `Review`. The agent never sees the ground-truth labels.

## Project structure

```
README.md             This file
.env.example          Settings template (copy to .env)
docs/
  evaluation.md       Full evaluation report
  architecture.mmd    Mermaid source of the diagram above
data/
  transactions.json                  Synthetic transactions (394)
  eval_results.json                  Agent results on the Review cases (final run)
  eval_results_run1_concurrent.json  First run, corrupted by concurrent processes; kept only for the stability comparison
  eval_failure_results.json          Tool failure test results
src/
  FraudAgent.csproj   Project file (.NET 10)
  Program.cs          Console menu (entry point)
  Models/             Data classes: Transaction, Decision, AgentVerdict, CountryRisk
  Data/               Synthetic data generator and JSON load/save
  Rules/              Rule engine (country, amount, burst rules)
  Tools/              Read-only tools the agent can call
  Agent/              LLM agent, system prompt, settings, daily request counter
  Evaluation/         Evaluation runner, metrics and tool failure test
```

## Setup

1. Install the .NET 10 SDK.
2. Copy `.env.example` to `.env` and fill in your own values (`LLM_API_KEY`, `LLM_BASE_URL`, `LLM_MODEL`, `LLM_DAILY_LIMIT`). Any OpenAI-compatible endpoint works. `.env` is git-ignored; never commit your key.
3. Run:

```
dotnet run --project src
```

Settings are read from environment variables first, then from `.env`.

## Usage

| Option | What it does |
|---|---|
| 1 | Analyze a transaction: enter an Id (e.g. `T0230`); the rule engine decides, and Review cases are investigated by the agent (tool calls are printed) |
| 2 | Run evaluation: main evaluation (resumable), tool failure test, or show metrics from the cache |
| 3 | Generate synthetic data into `data/transactions.json` (fixed seed, reproducible) |
| 4 | Run the rule engine on the whole dataset and print a decision table |
| 5 | Show the three tool outputs for a transaction |
| 0 | Exit |

Options 1 and the agent part of 2 make real LLM requests; a daily request limit (`LLM_DAILY_LIMIT`) protects your quota.

## Evaluation summary

The agent is evaluated only on the 104 transactions that the rule engine marks as Review (41 Legit, 63 Fraud, 73 of them ambiguous). Accuracy, precision and recall are computed on cases where the agent made a firm decision; `Uncertain` is reported separately and not counted in accuracy. Full details are in [docs/evaluation.md](docs/evaluation.md).

**Agent on the Review cases (final single-process run, 0 errors):**

| Set | Cases | Accuracy | Fraud precision | Fraud recall | Uncertain |
|---|---|---|---|---|---|
| All Review | 104 | 70.1% (47/67) | 75.9% (22/29) | 62.9% (22/35) | 35.6% (37/104) |
| Ambiguous only | 73 | 79.5% (35/44) | 100% (14/14) | 60.9% (14/23) | 39.7% (29/73) |

**Baseline comparison (all Review cases):**

| Strategy | Accuracy | Fraud precision | Fraud recall | Escalated to human |
|---|---|---|---|---|
| Agent (excluding Uncertain) | 70.1% | 75.9% | 62.9% | 35.6% |
| Baseline A: reject every Review case | 60.6% | 60.6% | 100% | 0% |
| Baseline B: send every Review case to a human | n/a | n/a | n/a | 100% |

**End-to-end (all 394 transactions; rule Approve/Reject kept, Review replaced by the agent):**

| Truth \ Decision | Approve | Reject | Uncertain |
|---|---|---|---|
| Fraud | 13 | 68 | 28 |
| Legit | 269 | 7 | 9 |

Accuracy on firm decisions is 94.4% (337/357); 9.4% of all transactions (37/394) go to a human.

**Decision stability:** a first run corrupted by concurrent processes was compared with the clean single-process run: the decisions agreed on 97 of 104 cases (93.3%), even with temperature 0.

**Tool failure test:** with all three tools throwing an error on every call (10 random Review cases, seed 42), the agent never crashed and fell back to `Uncertain` in all 10 cases.

Average cost: about 2.04 LLM requests and 3.1 tool calls per case.

## Limitations

- The data is synthetic and does not reflect real transaction distributions.
- The country risk table is invented for the demo and is not a real risk assessment.
- Only one model was evaluated, so the results do not generalize to other models.
- The sample is small (104 Review cases), so percentages have wide confidence intervals.
- The agent's fraud recall (62.9%) is below the "reject everything" baseline (100%), and 13 fraud transactions ended up approved end-to-end. The `Uncertain` rate is high (35.6%); this is reported as it is.
- The model is not fully deterministic: even with temperature 0, 7 of 104 decisions differed between two runs.
- The rule engine never approves a fraud in this dataset, so the agent's ability to catch fraud missed by the rules was not measured.

## Model note

The first attempts used Gemini through its OpenAI-compatible endpoint. Both Gemini 3.5 flash-lite and 2.5 flash failed on the second turn of the tool-calling loop (when tool results are sent back) with HTTP 400 "Function call is missing a thought_signature". Setting `reasoning_effort` to `none` did not help, and `gemini-2.5-flash-lite` was no longer available. The project therefore uses NVIDIA Nemotron 3.5 Super (`nvidia/nemotron-3.5-super-vl-120b-a12b`) on NVIDIA's free OpenAI-compatible endpoint, which supports function calling.
