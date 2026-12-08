# Design-level EventStorming: Forecast

**Date**: 2026-12-04
**Status**: approved by the owner (2026-12-06).
**Pipeline stage**: 3 of 7
**Input**: `big-picture.md` Phase 4, design spec F16

## Flow

```mermaid
flowchart LR
  classDef actor fill:#fff27a,stroke:#b8a400,color:#000
  classDef command fill:#8ecbff,stroke:#1565c0,color:#000
  classDef aggregate fill:#ffe9a8,stroke:#a68a00,color:#000
  classDef event fill:#ffb057,stroke:#c46a00,color:#000
  classDef readmodel fill:#a8e6a1,stroke:#2e7d32,color:#000
  classDef system fill:#ffb3d1,stroke:#c2185b,color:#000

  O((Owner)):::actor --> C1[Define or adjust scenario]:::command --> SC[(Scenario)]:::aggregate --> E1[Scenario defined or adjusted]:::event
  O --> C2[Schedule planned expense]:::command --> PE[(PlannedExpense)]:::aggregate --> E2[Planned expense scheduled]:::event
  O --> Q1[Run forecast · query]:::readmodel
  Q1 --> FC[Forecaster → PlanEngine per simulated cycle]:::system
  FC --> RM1[/Projected balances per account, envelope, cycle, scenario/]:::readmodel --> O
```

## Commands

| Command | Actor | Aggregate | Preconditions and invariants | Events |
|---|---|---|---|---|
| Define or adjust scenario | Owner | **Scenario** | Name unique per user. Income assumptions reference existing income sources. Return rates between −100% and +100% a year. Horizon 1–120 months. | Scenario defined or adjusted |
| Schedule planned expense | Owner | **PlannedExpense** | Month ≥ the current cycle. Envelope and account exist. Amount > 0. | Planned expense scheduled |

## Read models (queries)

| Read model | Built from | Notes |
|---|---|---|
| Projected balances | **Current positions**, plus open Transfers (released or initiated, assumed to settle), the rule set timeline (versions by date), scenarios, planned expenses | **Computed on request and not stored**: a pure function (`Forecaster` → `PlanEngine` once per simulated cycle). It can be cached by input hash. |

**Design-level finding.** The big picture's *Forecast run* and *Balances projected* aren't domain events. Running a forecast changes nothing, so it's a **query**. The forecast process has only two state-changing commands, and the core value is the pure Forecaster. That's a strong hint for stage 4: the Forecasting context is mostly a read-side model that **conforms** to the Allocation planning context's PlanEngine and rule model.

## Decisions (resolved hotspots)

| # | Question | Resolution (owner, 2026-12-04) |
|---|---|---|
| DH9 | Where does the forecast start? | **Current positions plus the open plan**: open Transfers (released or initiated) are assumed to settle. |
