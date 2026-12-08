# Design-level EventStorming: Transfer settlement

**Date**: 2026-12-06 (revised: Transfer is its own aggregate)
**Status**: approved by the owner (2026-12-06).
**Pipeline stage**: 3 of 7
**Input**: `big-picture.md` Phase 2, design spec F7, F11 and §7.3

A **Transfer** is one bank transfer or dated payment to make. It's a separate aggregate, created in three ways:

- by **plan approval**, one per transfer instruction and dated payment;
- by an **expense** mid-cycle, when you accept an offered payback or cover transfer;
- **by hand**.

You make the transfers in your banking apps, and Stashflow tracks each one until it arrives. A Transfer isn't owned by a cycle, so one still in transit, or a tax payment due later, simply stays open across budgetings. Stashflow never moves money itself.

## Flow

```mermaid
flowchart LR
  classDef actor fill:#fff27a,stroke:#b8a400,color:#000
  classDef command fill:#8ecbff,stroke:#1565c0,color:#000
  classDef aggregate fill:#ffe9a8,stroke:#a68a00,color:#000
  classDef event fill:#ffb057,stroke:#c46a00,color:#000
  classDef policy fill:#d7b8ff,stroke:#6a1b9a,color:#000
  classDef readmodel fill:#a8e6a1,stroke:#2e7d32,color:#000
  classDef system fill:#ffb3d1,stroke:#c2185b,color:#000

  PA[Plan approved]:::event --> P0[[Create Transfers]]:::policy --> C0[Create transfer]:::command
  EX[Payback or cover transfer accepted]:::event --> C0
  O((Owner)):::actor --> C0
  C0 --> TR[(Transfer)]:::aggregate --> E0[Transfer released]:::event
  E0 --> RM1[/Transfer checklist · open Transfers, ready or waiting for funds/]:::readmodel --> O
  O --> BA[Banking apps · manual]:::system
  O --> C1[Initiate transfer]:::command --> TR --> E1[Transfer initiated]:::event
  E1 --> P1[[Post outgoing leg]]:::policy --> MV[(Movement)]:::aggregate --> E2[Money sent to in-transit]:::event
  O --> C3[Settle transfer]:::command --> TR --> E3[Transfer settled]:::event
  E3 --> P2[[Post incoming leg]]:::policy --> MV --> E4[Money arrived from in-transit]:::event
  O --> C5[Initiate and settle · instant]:::command --> TR
  O --> C6[Skip transfer]:::command --> TR --> E5[Transfer skipped]:::event
  O --> C8[Reverse transfer]:::command --> TR --> E7[Transfer reversed]:::event --> P4[[Post reversal]]:::policy --> MV
  O --> C7[Mark payment paid]:::command --> TR --> E6[Payment made]:::event --> P3[[Post expense]]:::policy --> MV
  E4 --> RM1
  RM2[/In-transit warnings · over 3 business days/]:::readmodel --> O
```

## Commands

| Command | Actor / trigger | Aggregate | Preconditions and invariants | Events |
|---|---|---|---|---|
| Create transfer | Policy (plan approved), policy (payback or cover accepted), or Owner (by hand) | **Transfer** (new) | Source and destination endpoints (or payee) exist and are in the user's access set. Amount > 0. Records its origin: Plan, Expense or Manual. **The amount is fixed from now on.** | Transfer released |
| Initiate transfer | Owner | **Transfer** | Kind *Transfer*, status *Released*. Actual amount > 0, defaulting to the planned amount. Allowed even if funds look insufficient (a warning, not a block). | Transfer initiated |
| Post transfer out | Policy | **Movement** | Legs: source endpoint / Unallocated −actual, **In-transit** +actual. Σ legs = 0. Envelope legs follow the breakdown. | Money sent to in-transit |
| Settle transfer | Owner | **Transfer** | Status *Initiated*. The arrived amount can differ (FX), and the difference goes to the source's Unallocated (H6). | Transfer settled |
| Post transfer in | Policy | **Movement** | Legs: In-transit −sent, destination positions +arrived, and the FX or fee difference to External. Internal moves (main → vaults) are posted as envelope moves in the same movement. | Money arrived from in-transit |
| Initiate and settle | Owner | **Transfer** | Status *Released*. Both of the above in one step. | Transfer initiated, Transfer settled |
| Skip transfer | Owner | **Transfer** | Status *Released* | Transfer skipped |
| Reverse transfer | Owner | **Transfer** | Status *Initiated* (the bank rejected it, or it was sent by mistake). Back to *Released*, so you can then skip it or initiate it again. | Transfer reversed |
| Mark payment paid | Owner | **Transfer** | Kind *Payment* (tax or payee with a due date), status *Released*. The amount paid can differ from the planned one. | Payment made |

## Aggregates

| Aggregate | Invariants |
|---|---|
| **Transfer** | States: Released → Initiated → Settled, or Skipped. A *Payment* goes Released → **Paid** (added in stage 5, see `../solution/aggregates/transfer.md`). The only way back is **Reverse** (*Initiated → Released*, DH6). The planned amount never changes after creation; the actual amount is recorded alongside. It doesn't belong to a cycle's lifetime and stays open until it's settled, paid or skipped. |
| **Movement** | Σ legs per currency = 0, counting the External and In-transit nodes. The sum of in-transit legs over one transfer's movements reaches 0 when it settles. |

## Policies

| Policy | Trigger event | Command it issues |
|---|---|---|
| Create Transfers | Plan approved | Create transfer (one per instruction and dated payment) |
| Create from expense | Payback or cover transfer accepted (`envelope-debt.md`) | Create transfer (Origin = Expense) |
| Post outgoing leg | Transfer initiated | Post transfer out |
| Post incoming leg | Transfer settled | Post transfer in |
| Post reversal | Transfer reversed | Post a movement In-transit −amount, source +amount |
| Post expense | Payment made | Post an Expense movement from the due envelope to the payee |

## Read models

| Read model | Built from | Used for |
|---|---|---|
| Transfer checklist | Open Transfers, positions | Each open Transfer shows **ready** or **waiting for funds**. That's **computed** (source Unallocated vs amount), not stored, so it changes the moment the funding transfer settles. Due dates are shown for payments. |
| Money in transit | In-transit legs | Dashboard tile; the expected balance in reconciliation |
| In-transit warnings | Initiated Transfers older than 3 business days | Dashboard warning (DH5). No notifications in v1. |

**Design-level findings.**

- *Waiting for funds* is a computed view, not a stored state. That removes one state and one policy from the big picture.
- **Transfer is its own aggregate** (2026-12-06). A transfer's lifecycle runs over days and can outlast its cycle. It changes at a different pace from the plan (often from iOS) and doesn't depend on the plan's rules. Making it separate removes the "carry over" step and keeps the Plan small. Since the plan is immutable once approved, no handshake is needed between them.

## Decisions (resolved hotspots)

Resolved by the owner on 2026-12-04, and revised on 2026-12-06.

| # | Question | Resolution |
|---|---|---|
| DH5 | Remind about a transfer in transit too long? | **Yes**: a dashboard warning after 3 business days. No notifications in v1. |
| DH6 | Can an initiated transfer be undone? | **Yes**: *Reverse* posts the in-transit money back to the source. The transfer becomes *Released* again, and can then be skipped or initiated again. |
| DH11 | Where do transfers live? | **In their own Transfer aggregate**, created at plan approval, from an expense, or by hand. Not inside the Plan. |
