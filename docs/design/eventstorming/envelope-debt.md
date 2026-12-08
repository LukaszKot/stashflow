# Design-level EventStorming: Expense, envelope debt and payback

**Date**: 2026-12-06 (revised: optional pay back now, cover transfer)
**Status**: approved by the owner (2026-12-06).
**Pipeline stage**: 3 of 7
**Input**: `big-picture.md` Phase 3, design spec F4, F11, H14

An expense is charged to one or more envelopes. If an envelope's money isn't at the paying account, the envelope goes into debt there. Stashflow can offer a **transfer now**: a payback from the envelope's own money elsewhere, or a cover transfer when the paying account runs short. Otherwise, the next budgeting pays the debt back from the envelope's payback source.

## Flow

```mermaid
flowchart LR
  classDef actor fill:#fff27a,stroke:#b8a400,color:#000
  classDef command fill:#8ecbff,stroke:#1565c0,color:#000
  classDef aggregate fill:#ffe9a8,stroke:#a68a00,color:#000
  classDef event fill:#ffb057,stroke:#c46a00,color:#000
  classDef policy fill:#d7b8ff,stroke:#6a1b9a,color:#000
  classDef readmodel fill:#a8e6a1,stroke:#2e7d32,color:#000

  O((Owner · iOS/web)):::actor --> C1[Record expense]:::command --> MV[(Movement)]:::aggregate --> E1[Expense recorded]:::event
  E1 --> E2[Envelope went into debt]:::event
  E2 --> RM1[/Envelope debts/]:::readmodel
  O --> C2[Set payback source]:::command --> EN[(Envelope)]:::aggregate --> E3[Payback source changed]:::event
  E2 --> P1[[Offer payback now, if the envelope has money elsewhere]]:::policy --> O
  E1 --> P2[[Offer cover transfer, if the paying account's Unallocated went negative]]:::policy --> O
  O --> C4[Accept transfer offer]:::command --> TR[(Transfer)]:::aggregate --> E6[Transfer released]:::event
  RM1 --> PE[[Next budgeting: PlanEngine adds paybacks]]:::policy --> PL[(Plan)]:::aggregate --> E4[Payback allocated]:::event
  O --> C3[Correct expense]:::command --> MV --> E5[Expense corrected]:::event
```

## Commands

| Command | Actor / trigger | Aggregate | Preconditions and invariants | Events |
|---|---|---|---|---|
| Record expense | Owner | **Movement** | Paying account active. Split parts add up to the amount (by amount or weight). Each part names an envelope, Unallocated, or a person's Receivable. A part may take an envelope's position **negative only on a credit card or current account**. The date falls in the open cycle; for a closed cycle, use Correct expense. | Expense recorded, Envelope went into debt (per part that goes negative) |
| Correct expense | Owner | **Movement** | The original can't be changed if its cycle is closed. In that case a correcting movement is posted in the open cycle, referencing the original. | Expense corrected |
| Accept transfer offer | Owner | **Transfer** (new, Origin = Expense) | Payback: from the envelope's position elsewhere (e.g. its vault) to the paying account, up to the debt. Cover: from the account or envelope you choose to the paying account, up to the shortfall. Declining is fine: a debt then waits for the next budgeting. | Transfer released |
| Set payback source | Owner | **Envelope** | One of: AllocationOnly (default), OwnMoneyFirst, AskEachCycle | Payback source changed |

## Aggregates

| Aggregate | Invariants |
|---|---|
| **Movement** (expense) | Σ legs = 0 (against External). A negative non-Unallocated position is allowed only on a credit card or current account. That check reads the position projection inside the same database transaction. |
| **Envelope** | The Unallocated envelope can't be archived. An envelope can be archived only when its total is 0, with no debt. |

## Policies and read models

| Item | Kind | Notes |
|---|---|---|
| Envelope debts | Read model | Negative positions per envelope and creditor account, built from movements |
| Offer payback now | Policy (trigger: Envelope went into debt) | Offered only if the envelope holds money elsewhere. It's an offer, not automatic. |
| Offer cover transfer | Policy (trigger: Expense recorded) | Offered if the paying current account's Unallocated is below zero after the expense |
| Paybacks at budgeting | Part of PlanEngine, not a separate policy | The engine reads *Envelope debts*, each envelope's payback source, and the per-cycle overrides on the Plan. |

**Design-level finding.** The big picture had *Envelope payback scheduled* as an event, triggered by a policy. At design level nothing has to be stored to schedule a payback, because a debt **is** the schedule: every negative position is paid back at the next budgeting by construction. So the event and the policy collapse into the *Envelope debts* read model, which PlanEngine consumes. A payback accepted **mid-cycle** is simply a Transfer that, once settled, reduces the debt, so the next budgeting sees less (or no) debt. That's one fewer moving part, and a debt and its payback can never drift apart.

## Decisions (resolved hotspots)

Resolved by the owner on 2026-12-04.

| # | Question | Resolution |
|---|---|---|
| DH7 | An expense paid from a vault (or a savings, investment or cash account) where the envelope's money isn't enough | **Rejected**, with a hint to split it or charge part to Unallocated. Debt stays card- or current-account-only (H14). |
| DH8 | Part of an expense that **a person owes you** | It goes to the person's **Receivable** account, as an asset shown in the loans review. It isn't envelope debt. |
