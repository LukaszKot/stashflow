# Bounded Context Canvas: Investments

*Template: [DDD Crew Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas), CC BY-SA 4.0.*

**Purpose.** Know what each investment and crypto account is worth, and how far the portfolio is from its targets, so budgeting can send new money where it's most needed.

## Strategic classification

| Domain | Business model | Evolution |
|---|---|---|
| **Supporting** | Engagement | Custom-built on commodity data |

**Domain roles:** *Analysis* (drift), *Interchanger* (holdings × prices → value).

## Inbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Owner (web) | Add instrument, Set holding quantity, Set portfolio targets, Set valuation mode | Command |
| Budgeting | `IValuations.GetAccountValues`, `IPortfolioQueries.GetAllocationState` | Query (R9) |
| Reporting | Allocation vs target, drift | Query |

## Outbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Integrations | `IPrices.GetPrice`, `IHoldingsSync.GetPositions` | Query (R6) |
| Ledger | Investment and crypto accounts | Query (R8) |
| Access | Shared-with-me (for shared accounts) | Query (R2) |

## Ubiquitous language

**Instrument**, **holding**, **valuation mode** (Manual, Holdings, Synced), **portfolio group**, **target %**, **drift**, **most underweight**, **rebalance suggestion**.

## Business decisions

- New money fills the most underweight target first. Rebalancing is never automatic.
- A Manual account's value comes from its snapshot. Holdings and Synced values are computed here and recorded as snapshots by Budgeting.
- A broker account's value is cash + holdings (H11).

## Verification metrics

- Fill-underweight golden test (several targets, a contribution smaller than the total gap).
