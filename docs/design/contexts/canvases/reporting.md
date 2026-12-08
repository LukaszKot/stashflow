# Bounded Context Canvas: Reporting

*Template: [DDD Crew Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas), CC BY-SA 4.0.*

**Purpose.** Show where the money went and where it stands: cash flow, Sankey, net worth, envelope status, spending, forecast fan, and the review lists (subscriptions, loans, card statement).

## Strategic classification

| Domain | Business model | Evolution |
|---|---|---|
| **Supporting** | Engagement | Custom-built read side over commodity charting (ECharts) |

**Domain roles:** *Analysis*, *Funnel* (combines several upstream models).

## Inbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Owner (web, iOS) | Cash flow, Sankey (physical/envelope), net worth (with household toggle), envelopes, spending, reviews, CSV export | Query |

## Outbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Ledger | Movements, positions, in transit, Receivable/Payable balances, card attributes | Query (R12) |
| Budgeting | Cycles, approved plans, subscription rules | Query (R12) |
| Forecasting | Projected balances | Query (R12) |
| Access | Shared-with-me, ownership shares | Query (R2) |

## Ubiquitous language

**Cash flow**, **Sankey** (physical, envelope), **net worth**, **liquid cash**, **savings rate**, **undefined spending**, **household view**, **review** (subscription, loan, card statement).

## Business decisions

- No state of its own and no commands. Everything is derived.
- Shared accounts count at ownership % × the balance, or 100% in the household view.
- The unused card limit never counts.

## Verification metrics

- Sankey totals per cycle equal the sum of the cycle's movement legs against External.
