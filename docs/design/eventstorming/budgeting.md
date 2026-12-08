# Design-level EventStorming: Budgeting

**Date**: 2026-12-06 (revised: single plan approval, Transfers created on approval)
**Status**: approved by the owner (2026-12-06).
**Pipeline stage**: 3 of 7 (`agentic-development/docs/plan.md` §6)
**Input**: `big-picture.md` Phase 1, design spec F5, F6, F8, F12 and §7

Budgeting starts a cycle. It closes the previous cycle (balances, reconciliation), then computes a **draft plan** for the whole graph in rule order, which you review account by account. **One approval** for the whole plan creates all its Transfers, and the plan becomes immutable. Transfers are covered in `transfer-settlement.md`.

## Legend

| Sticky | Colour |
|---|---|
| 🟨 Actor | yellow (small) |
| 🟦 Command | blue |
| 🟫 Aggregate | pale yellow (large) |
| 🟧 Domain event | orange |
| 🟪 Policy | lilac |
| 🟩 Read model | green |
| 🩷 External system | pink |
| 🟥 Hotspot | red |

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

  O((Owner)):::actor --> C1[Start budgeting]:::command --> CY[(Cycle)]:::aggregate --> E1[Budgeting started]:::event
  E1 --> P1[[Prefill balances]]:::policy --> EXT[Enable Banking / IBKR Flex / quotes]:::system --> C2
  O --> C2[Record balance snapshot]:::command --> BS[(BalanceSnapshot)]:::aggregate --> E2[Balance snapshot recorded]:::event
  O --> C2b[Mark account unchanged]:::command --> BS
  RM1[/Reconciliation worksheet/]:::readmodel --> O
  O --> C3[Confirm balances]:::command --> CY --> E3[Balances confirmed]:::event
  E3 --> P2[[Propose reconciliation]]:::policy --> C4[Propose reconciliation]:::command --> CYP[(Cycle · previous)]:::aggregate --> E4[Reconciliation proposed]:::event
  NBP[NBP API]:::system --> C4
  O --> C5[Reattribute difference]:::command --> CYP --> E5[Difference reattributed]:::event
  O --> C6[Accept reconciliation]:::command --> CYP --> E6[Reconciliation accepted]:::event --> E7[Previous cycle closed]:::event
  E6 --> P3[[Post reconciliation movements]]:::policy --> MV[(Movement)]:::aggregate
  E7 --> P4[[Compute draft plan]]:::policy --> C7[Compute plan]:::command --> PL[(Plan)]:::aggregate --> E9[Draft plan computed]:::event
  RM2[/Draft plan per account, in rule order/]:::readmodel --> O
  O --> C8[Add one-off item]:::command --> PL
  O --> C9[Override allocation]:::command --> PL
  O --> C10[Resolve shortfall / debt / payback choice]:::command --> PL
  O --> C11[Publish rule set version]:::command --> RS[(RuleSet)]:::aggregate --> E10[Rule set version published]:::event
  E10 --> P5[[If a draft plan exists and the version is in effect now, recalculate it]]:::policy --> PL
  PL --> E11[Draft plan recalculated]:::event
  O --> C12[Approve plan]:::command --> PL --> E12[Plan approved]:::event
  E12 --> P6[[Create a Transfer per instruction and dated payment]]:::policy --> TR[(Transfer)]:::aggregate --> E13[Transfer released]:::event
  E12 --> P7[[Apply no-bank-action envelope moves]]:::policy --> MV
  E12 --> P8[[Open the cycle]]:::policy --> C14[Open cycle]:::command --> CY --> E15[Cycle opened]:::event
  O --> C13[Discard plan]:::command --> PL --> E16[Plan discarded]:::event --> P8
```

## Commands

| Command | Actor / trigger | Aggregate | Preconditions and invariants | Events |
|---|---|---|---|---|
| Start budgeting | Owner | **Cycle** (new) | Label is unique per user. **No other cycle of the user is in *Budgeting*.** Its plan must be approved or discarded first (DH2). It records the rule set version in effect today. | Budgeting started |
| Record balance snapshot | Owner, or prefill (F20) | **BalanceSnapshot** | Account active and in the user's access set. `AsOf` ≤ today. One snapshot per account per `AsOf`; re-entering replaces it while the reconciliation isn't accepted. | Balance snapshot recorded |
| Mark account unchanged | Owner | **BalanceSnapshot** | Records a snapshot equal to the expected balance, flagged *unchanged* | Balance snapshot recorded |
| Confirm balances | Owner | **Cycle** (new) | **Every active account** has a snapshot dated within budgeting, or is marked *unchanged* (DH1). | Balances confirmed |
| Propose reconciliation | Policy | **Cycle** (previous) | Previous cycle is *Open*. `expected = position at previous budgeting + movements since − money in transit out`. FX rates are available or marked stale. | Reconciliation proposed |
| Reattribute difference | Owner | **Cycle** (previous) | Reattributed parts add up to at most the difference. Every target category or envelope exists. | Difference reattributed |
| Accept reconciliation | Owner | **Cycle** (previous) | A proposal exists, and the balances behind it haven't changed since it was made. | Reconciliation accepted, Previous cycle closed |
| Compute plan | Policy | **Plan** (new, one per cycle) | Rule set version recorded on the cycle. Engine: one ordered pass, each rule once (F5). | Draft plan computed |
| Add one-off item | Owner | **Plan** | Plan is a **draft**. Source envelope exists. Amount > 0. | One-off item added, Draft plan recalculated |
| Override allocation | Owner | **Plan** | Plan is a **draft**. Override ≥ 0. | Allocation overridden, Draft plan recalculated |
| Resolve shortfall / debt / payback choice | Owner | **Plan** | Plan is a **draft**. Only for rules or envelopes set to *ask*, or as a per-cycle override. The cushion option needs a cushion envelope. | Shortfall resolved / Debt choice resolved, Draft plan recalculated |
| Publish rule set version | Owner | **RuleSet** | Only a draft version can be published. A published version is immutable. `EffectiveFrom` is a date, possibly in the past (DH3). The rule list passes validation: order unique, source and destination exist, percentages per base ≤ 100% (warning only). | Rule set version published |
| Approve plan | Owner | **Plan** | Plan is a **draft**. Every *ask* choice is resolved. Approval is **for the whole plan**; there's no per-account or per-transfer approval. Afterwards the plan is **immutable**. | Plan approved |
| Discard plan | Owner | **Plan** | Plan is a **draft**. Nothing is released. | Plan discarded |
| Open cycle | Policy | **Cycle** | The plan is approved or discarded. | Cycle opened |

## Aggregates

| Aggregate | Holds | Invariants |
|---|---|---|
| **Cycle** | Label, status (Budgeting → Open → Closed), rule set version, reconciliation (proposal, reattributions, acceptance) | At most one cycle per user is in *Budgeting*. A cycle closes only through an accepted reconciliation at the next budgeting. Once closed it's immutable: corrections are new movements in the open cycle. |
| **Plan** | Status (Draft → Approved, or Discarded), allocations, one-off items, overrides, transfer instructions | One plan per cycle. While it's a **draft**, every change recalculates the whole plan in rule order. Nothing has been released yet, so there's nothing to freeze. Once **approved**, it's immutable. |
| **RuleSet** | Versions (draft or published), ordered rules | A published version is immutable. Rule order is global within a version. Each rule runs once per plan. `EffectiveFrom` may be in the past, but closed cycles and approved plans are never touched. |
| **BalanceSnapshot** | Account, date, balance, unchanged flag | Belongs to the account, not the cycle (H9) |
| **Transfer** | See `transfer-settlement.md` | Created by the Plan's approval, but a separate aggregate from then on |
| **Movement** | Legs | See `envelope-debt.md` and `transfer-settlement.md` |

## Policies

| Policy | Trigger event | Command it issues |
|---|---|---|
| Prefill balances | Budgeting started | Record balance snapshot, as a *proposed* value per connected account. You confirm it. |
| Propose reconciliation | Balances confirmed | Propose reconciliation |
| Post reconciliation movements | Reconciliation accepted | Post Unexplained / Valuation / FX / Interest movements (Movement) |
| Compute draft plan | Previous cycle closed | Compute plan |
| Recalculate draft | Rule set version published (in effect now, while a plan is a draft) | Recalculate the draft plan. An approved plan is never touched; the version applies from the next budgeting. |
| Create Transfers | Plan approved | Create a Transfer (Origin = Plan) for each transfer instruction and dated payment |
| Apply envelope moves | Plan approved | Post an EnvelopeMove for each allocation that needs no bank action |
| Open the cycle | Plan approved, or Plan discarded | Open cycle |

## Read models

| Read model | Built from | Used for |
|---|---|---|
| Reconciliation worksheet | Positions, movements since the last budgeting, money in transit, snapshots, FX rates | Seeing the expected balance, the actual balance and the difference per account |
| Draft plan per account | Plan | Reviewing each account's allocations, in rule order, with explanations, shortfalls and debt choices. It's a view only, with no per-account approval. |
| Rule order view | RuleSet | Reordering rules. It marks loops ("this source receives money from a later rule"). |
| Card statement check | Positions, card attributes, plan | "Roll is free" vs "will cost interest" |
| Review lists | Rules (subscriptions), Receivable/Payable positions | Subscription and loan reviews |

## External systems

| System | Called by | Failure handling |
|---|---|---|
| Enable Banking, IBKR Flex, quote sources | Prefill balances policy | Never blocks: manual entry |
| NBP | Propose reconciliation, Compute plan | Last cached rate, marked stale, or entered by hand |

## Decisions (resolved hotspots)

Resolved by the owner on 2026-12-04, with DH2 and DH4 revised on 2026-12-06.

| # | Question | Resolution |
|---|---|---|
| DH1 | Must **every** account get a snapshot before the reconciliation can be accepted? | **Yes**: every active account needs a snapshot or a one-click **unchanged** mark. |
| DH2 | Can a new budgeting start while the current cycle is still in *Budgeting*? | **No.** The draft plan is approved or **discarded** first. Discarding opens the cycle with no planned transfers. |
| DH3 | Can a published version have an `EffectiveFrom` **in the past**? | **Yes.** It never touches closed cycles or approved plans. If a draft plan exists and the version is in effect now, the draft is recalculated. |
| DH4 | What can be approved? | **The whole plan only** (revised 2026-12-06; this replaces per-account approval and early release of single transfers). The review stays per account as a view. Approval creates all Transfers, and then the plan is immutable. |
| DH10 | Can an approved plan be recalculated? | **No.** Rule changes after approval apply from the next budgeting. Mid-cycle needs are extra Transfers (manual, or offered by an expense), outside the plan. |
