# ADR-0002: Envelope ledger with positions, and one pure plan engine for budgeting and forecast

**Date**: 2026-12-03
**Status**: accepted
**Deciders**: Łukasz Kot (with Claude Code)
**Jira**: —

## Context

The owner's money is a graph: company account → taxes, reserve and personal account → hobby, cushion, large-expense and investment funds. The funds don't map cleanly onto bank accounts:

- some are their own savings vault (1:1);
- others are earmarked money sitting on the current account (many:1);
- a fund can be **in debt**, e.g. a hobby purchase on the credit card or fronted by the current account.

Monthly flows are defined by rules: % of inflow, net inflow, balance or remainder; fixed amounts; repay-debt-first. The same rules have to drive both the monthly transfer plan and a multi-month forecast. Data entry is snapshots plus key events, not a full transaction ledger (design spec §2).

## Decision

### Ledger: accounts × envelopes = positions

- Money is tracked as **positions** (account, envelope).
  - An account's balance is the sum of its positions. An envelope's balance is the sum of its positions across accounts.
  - Every account has a system *Unallocated* envelope.
- All changes are **movements** with signed legs, one per position. External flows (income, spending, valuation changes, unexplained differences) balance against a system *External* node. That makes cash flow and Sankey reports a pure aggregation over the legs.
- **Debt** = an envelope with a negative total.
  - Its creditors are the accounts holding its negative positions, which can only be the credit card or a current account. Every expense charged to an envelope creates such a debt, and a payback is scheduled automatically. Its source is chosen per envelope and can be overridden per cycle: new allocations only (the default, which keeps the leveraged position), the envelope's own money first, or ask each time.
  - Envelopes never lend to each other. That was ruled out by the owner, and it keeps debt traceable to a real account.
- **Money in transit**: an initiated transfer posts its source leg at once and its destination leg when it settles. In between, the money sits on a system *In-transit* node, so balances stay correct while transfers take days.
- Snapshots don't replace the ledger. **Reconciliation** turns `snapshot − expected` into a movement: Unexplained, Valuation or FX, depending on the account type.

### One pure engine

- `PlanEngine.Run(openingState, ruleSetVersion, inputs, overrides)` is a deterministic domain function with no I/O.
  - All rules form **one ordered list**, and each rule runs exactly once. Stashflow suggests the order by following the flows, and the user can reorder it. A rule's `Inflow` base sees only money from external inflows and from earlier rules. **Loops between accounts are valid** (e.g. personal → savings and savings → personal): since nothing iterates, the engine always terminates and every amount can be explained line by line.
  - It returns allocations with their explanations and shortfalls, shown per account, placed at each account's first rule in that list.
  - While the plan is a draft, every change re-runs the engine over the whole graph. **One approval** turns its transfer instructions into separate **Transfer** aggregates, and the plan becomes immutable. Nothing is ever recalculated after release, so there's no freezing or handshake logic.
- `TransferBatcher` maps allocations to transfer endpoints (an account, or its nearest ancestor that's an endpoint) and groups them by (source endpoint, destination endpoint, currency). It also lists the internal moves.
- `Forecaster` calls `PlanEngine` once per simulated future budgeting, using the rule set version in effect on that date (versions are effective from a date, not a month), plus scenario assumptions. So a forecast is always "what my rules would do".
- Rule amount, destination and condition specs are typed C# records, stored as JSON with a discriminator. Adding a rule type doesn't need a schema migration.

## Alternatives Considered

### Alternative 1: Envelopes = accounts (1:1 only)
- **Pros**: simplest model. Balances come straight from the bank.
- **Cons**: can't represent earmarked money on the current account, joint funds inside one account, or debt fronted by the credit card.
- **Why not**: the owner's setup needs both 1:1 and many:1. Debt is central to how hobbies are funded.

### Alternative 2: Separate plan logic and forecast logic
- **Pros**: the forecast could use simplified, faster maths.
- **Cons**: the two would drift apart. The forecast would stop matching what budgeting actually does.
- **Why not**: correctness of "how much for F1 in month X" depends on the forecast running exactly the same rules.

### Alternative 3: Formula DSL for rules
- **Pros**: maximum flexibility.
- **Cons**: hard to validate and explain, and hard to edit in a form-based UI.
- **Why not**: the owner chose typed rules. The JSON discriminator leaves room for an expression rule type later.

## Consequences

### Positive
- One consistent model supports 1:1 vaults, earmarks, debt and payback, shared accounts (positions scoped by account membership) and multi-currency.
- The engine can be unit-tested in isolation. The design spec's §4 worked example becomes a golden test.
- Reports are aggregations over the legs, with no separate bookkeeping.

### Negative
- More concepts for the user (positions, Unallocated, creditors) than a simple "account balance" app. The UI has to hide them behind the envelope and account views.
- Positions are a projection, so they must be rebuilt consistently. Tests rebuild them from movements and compare.

### Risks
- **Rule-order surprises** (e.g. `Remainder` before a percentage rule): mitigated by a dry-run endpoint, a per-allocation explanation and shortfall warnings.
- **Rounding drift** across many small allocations: round only at rule outputs, round down by default, and leave the remainder in Unallocated.
