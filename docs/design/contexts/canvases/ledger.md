# Bounded Context Canvas: Ledger

*Template: [DDD Crew Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas), CC BY-SA 4.0.*

**Purpose.** Keep the truth about money: what's in which account and envelope, every movement that changed it, the money in transit, the envelope debts and the transfers still to make.

## Strategic classification

| Domain | Business model | Evolution |
|---|---|---|
| **Supporting**: essential, but built on well-known accounting patterns (Fowler's *Account*, *Entry*, *Transaction*) | Engagement | Custom-built, by the book |

**Domain roles:** *Execution* (transfers and movements), *Audit* (balanced legs, immutable closed cycles), *Enforcer* (debt only on card or current account).

## Inbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Owner (web, iOS) | Open account, Create envelope, Record expense / inflow / loan / valuation, Correct expense, Set payback source, Accept transfer offer, Create transfer by hand, Initiate / Settle / Skip / Reverse transfer, Mark payment paid | Command |
| Budgeting | `PostReconciliation` (MSG-01), `ExecuteApprovedPlan` (MSG-03) | Integration command on `sbq-ledger`, idempotent through the inbox |
| Access | `UserRegistered` (MSG-06) → seed system categories | Integration event on `sbq-ledger` |
| Budgeting, Forecasting, Investments, Reporting | Positions, movements, envelope debts, in transit, account graph, open transfers | Query (R7, R8, R11, R12) |

## Outbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Integrations | `IFxRates.GetMidRate` | Query (R4) |
| Access | Shared-with-me and role | Query (R2) |
| Access | `RegisterAccountOwner` / `UnregisterAccount` (MSG-05) | Integration command via outbox → `sbq-access` |
| Budgeting | `ReconciliationPosted` (MSG-02), `ApprovedPlanExecuted` / `ApprovedPlanExecutionFailed` (MSG-04) | Integration event via outbox → `sbq-budgeting` |

The Ledger references **no** downstream module. Its events are defined in its own `Contracts`; Budgeting consumes them.

## Ubiquitous language

**Account** (asset/liability, transfer endpoint, parent), **credit card** (limit, statement day, due day), **envelope**, **Unallocated**, **position**, **movement**, **leg**, **External**, **In-transit**, **snapshot** (incl. *unchanged*), **envelope debt**, **creditor**, **payback now**, **cover transfer**, **Transfer** (released, initiated, settled, skipped, reversed), **payment** (dated), **counterparty**, **category**, **receivable / payable**.

## Business decisions

- Σ legs per currency = 0, counting the External and In-transit nodes.
- Envelope debt is allowed only on a credit card or current account. Otherwise the expense is rejected (H14, DH7).
- A share someone owes you goes to their Receivable account (DH8).
- A Transfer's amount is fixed at creation. It moves Released → Initiated → Settled or Skipped, and Reverse goes back (DH6). It isn't owned by a cycle.
- Closed cycles are immutable: corrections are new movements.

## Assumptions

- Positions as a projection, rebuilt from movements, stay fast enough without snapshots of the projection at this scale.

## Verification metrics

- A projection rebuild equals the incremental projection (property test).
- No unbalanced movement can be persisted.
