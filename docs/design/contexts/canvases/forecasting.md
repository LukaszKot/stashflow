# Bounded Context Canvas: Forecasting

*Template: [DDD Crew Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas), CC BY-SA 4.0.*

**Purpose.** Answer "how much will this account or envelope hold in month X?" by replaying the real plan engine under pessimistic, base and optimistic scenarios.

## Strategic classification

| Domain | Business model | Evolution |
|---|---|---|
| **Core**, thin: its value comes from conforming exactly to Budgeting | Engagement | Custom-built |

**Domain roles:** *Analysis*.

## Inbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Owner (web) | Define/adjust scenario, Schedule planned expense | Command |
| Owner (web), Reporting | Run forecast (scenarios, horizon) | Query |

## Outbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Budgeting | `IPlanSimulator.Simulate`, `IRuleTimeline.Get` | Query (R10), **conformist** |
| Ledger | Current positions, open transfers | Query (R11) |
| Access | `UserRegistered` (MSG-06) → seed the three default scenarios | Integration event on `sbq-forecasting` |

## Ubiquitous language

**Scenario** (pessimistic, base, optimistic), **assumption** (income per source, undefined spend, annual return, FX), **planned expense**, **horizon**, **simulated cycle**, **projected balance**, **forecast fan**.

## Business decisions

- A forecast never changes rules. It's information only.
- It starts from current positions, plus open Transfers assumed to settle (DH9).
- Each simulated budgeting falls on the same day of the month as the last real one, using the version in effect then.

## Assumptions

- `IPlanSimulator` stays pure and fast. 120 simulated cycles × 3 scenarios take < 2 s.

## Verification metrics

- With zero undefined spend and income equal to last cycle, a 1-cycle forecast equals the real plan's closing state (consistency test).
