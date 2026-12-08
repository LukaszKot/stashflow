# Bounded Context Canvas: Integrations

*Template: [DDD Crew Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas), CC BY-SA 4.0.*

**Purpose.** Keep external vendors' formats, limits and failures out of the domain. Offer FX rates, prices, proposed bank balances and broker positions in Stashflow's own language.

## Strategic classification

| Domain | Business model | Evolution |
|---|---|---|
| **Generic** | Cost reduction (less manual entry) | Commodity APIs wrapped in an ACL |

**Domain roles:** *Gateway*, *Anti-corruption layer*.

## Inbound communication

| Collaborator | Message | Kind |
|---|---|---|
| Owner (web) | Connect bank (consent flow), Reconnect, Disconnect, Register Flex token | Command |
| Ledger | `IFxRates.GetMidRate` | Query (R4) |
| Budgeting | `IBalancePrefill.GetProposedBalances` | Query (R5) |
| Investments | `IPrices.GetPrice`, `IHoldingsSync.GetPositions` | Query (R6) |

## Outbound communication

| Collaborator | Message | Kind |
|---|---|---|
| NBP | Table A mid rates | HTTP, ACL (R3) |
| Enable Banking | Account balances (restricted mode) | HTTP, ACL (R3) |
| IBKR Flex Web Service | SendRequest / GetStatement (XML) | HTTP, ACL (R3) |
| CoinGecko, the quote source (to be chosen) | Prices | HTTP, ACL (R3) |
| Key Vault | Tokens and keys | SDK |

## Ubiquitous language

**Connection** (bank, broker), **consent expiry**, **token expiry**, **proposed balance**, **mid rate**, **quote**, **stale**.

## Business decisions

- Never on the critical path: any failure falls back to the cache (marked *stale*) or to manual entry.
- On demand only, with no scheduled jobs (ADR-0001). Rates and prices are cached per date.
- Warn 30 days before a Flex token expires, and show bank consent expiry.

## Verification metrics

- Contract tests against recorded, sanitized fixtures for every vendor.
