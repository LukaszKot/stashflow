# Bounded Context Canvas: Budgeting

*Template: [DDD Crew Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas), CC BY-SA 4.0.*

**Purpose.** Each cycle, turn the owner's flow rules into an approved, immutable plan: close the previous cycle (reconciliation), compute a draft over the whole graph in rule order, review it, and approve it once.

## Strategic classification

| Domain | Business model | Evolution |
|---|---|---|
| **Core**: the reason Stashflow exists | Engagement: the monthly ritual | Custom-built |

**Domain roles:** *Specification* (rule sets), *Execution* (plan engine), *Approver* (single plan approval).

## Inbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Owner (web) | Start budgeting, Record snapshot, Mark unchanged, Confirm balances, Reattribute, Accept reconciliation | Command |
| Owner (web) | Add one-off item, Override allocation, Resolve choice, Publish rule set version, Approve plan, Discard plan | Command |
| Forecasting | `IPlanSimulator.Simulate`, `IRuleTimeline.Get` | Query (R10) |
| Ledger | `ReconciliationPosted` (MSG-02), `ApprovedPlanExecuted` / `ApprovedPlanExecutionFailed` (MSG-04) | Integration event on `sbq-budgeting` |
| Access | `MemberRemoved` (MSG-07) | Integration event on `sbq-budgeting` |
| Reporting | Cycles, approved plans, rule metadata (subscriptions) | Query (R12) |

## Outbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Ledger | Positions, movements since, envelope debts, in transit, account graph | Query (R7) |
| Ledger | `PostReconciliation` (MSG-01), `ExecuteApprovedPlan` (MSG-03) | Integration command via outbox → `sbq-ledger` (R7, ADR-0004) |
| Investments | Account values, portfolio allocation state | Query (R9) |
| Integrations | Proposed balances (prefill) | Query (R5) |
| Access | Shared-with-me (for shared accounts) | Query (R2) |

## Ubiquitous language

**Cycle**, **budgeting**, **reconciliation**, **difference**, **rule**, **rule set version** (draft, published, effective from), **rule order**, **base** (inflow, net, tax, balance, remainder), **allocation**, **shortfall** (reduce, cover from cushion, cover with card), **debt policy**, **payback source**, **one-off item**, **override**, **draft plan**, **approved plan**, **transfer instruction**.

## Business decisions

- The rule order is a single list, and each rule runs once. Loops between accounts are valid (H21).
- Budgeting uses the version in effect on the day it starts. Publishing during a draft recalculates it, and after approval the version applies from the next budgeting (DH3, DH10).
- Every active account has a snapshot or an *unchanged* mark before reconciliation (DH1).
- One approval for the whole plan, which is then immutable (DH4, H22). A process manager tracks *approved → executing → executed* until Ledger confirms with MSG-04. Likewise, the draft plan is computed only after Ledger confirms the reconciliation movements (MSG-02).
- Only one cycle per user is in *Budgeting* at a time (DH2).

## Assumptions

- The engine stays a pure function: same inputs, same plan. Forecasting depends on that.
- Ledger can answer position queries for any past date quickly enough for interactive recalculation (a few hundred movements per cycle).

## Verification metrics

- The §4 golden test and the loop golden test pass.
- Recalculating a draft takes < 300 ms for the owner's setup.
- No undefined spending caused by a forgotten account (DH1).
