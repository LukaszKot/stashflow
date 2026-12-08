# Stashflow: Bounded contexts and context map

**Date**: 2026-12-06
**Status**: approved by the owner (2026-12-06). **Amended 2026-12-06**: cross-module writes go through messages (ADR-0004); see *Messages* and the R2/R7 changes.
**Pipeline stage**: 4 of 7 (`agentic-development/docs/plan.md` §6)
**Input**: approved stages 2 and 3 (`../eventstorming/`), design spec §7
**Formats**: [`context-map.cml`](context-map.cml) is the Context Mapper DSL source. It hasn't been validated yet, because the format is subject to spike E2-0. This file renders the same map in Mermaid. There's one canvas per context in [`canvases/`](canvases/).

## Contexts

| Context | Subdomain type | Purpose (one line) | Module |
|---|---|---|---|
| **Budgeting** | Core | Turn your rules into an approved plan each cycle: reconciliation, rule sets, the plan engine and single approval | `Budgeting` |
| **Forecasting** | Core (thin) | Project balances into the future by replaying Budgeting's engine under scenarios | `Forecasting` |
| **Ledger** | Supporting | The truth about money: accounts, envelopes, movements, positions, snapshots, transfers and envelope debt | `Ledger` |
| **Investments** | Supporting | What investment accounts are worth, and how far the portfolio is from its targets | `Investments` |
| **Reporting** | Supporting | Read-only views: cash flow, Sankey, net worth, spending, reviews | `Reporting` |
| **Access** | Supporting | Who can see and change which account, and what share they own | `Access` |
| **Integrations** | Generic | Anti-corruption layer to external data: FX, prices, bank balances, broker positions | `Integrations` |

Identity (Entra External ID) stays outside: Access conforms to its token claims.

## Context map

```mermaid
flowchart LR
  classDef core fill:#ffb057,stroke:#7a3d00,stroke-width:3px,color:#000
  classDef supporting fill:#ffe9a8,stroke:#a68a00,color:#000
  classDef generic fill:#dddddd,stroke:#555,color:#000
  classDef external fill:#ffb3d1,stroke:#c2185b,color:#000

  ENTRA[Entra External ID]:::external
  NBP[NBP]:::external
  EB[Enable Banking]:::external
  IBKR[IBKR Flex]:::external
  CG[CoinGecko / quotes]:::external

  ACC[Access]:::supporting
  INT[Integrations]:::generic
  LED[Ledger]:::supporting
  INV[Investments]:::supporting
  BUD[Budgeting]:::core
  FC[Forecasting]:::core
  REP[Reporting]:::supporting

  ENTRA -->|"U → D·CF"| ACC
  NBP & EB & IBKR & CG -->|"U → D·ACL"| INT
  ACC -->|"OHS/PL → CF"| LED & BUD & INV & FC & REP
  INT -->|"OHS/PL → CF · FX"| LED
  INT -->|"OHS/PL → CF · prices, holdings"| INV
  INT -->|"OHS/PL → CF · balance prefill"| BUD
  LED -->|"Supplier → Customer"| BUD
  INV -->|"OHS/PL → CF · valuations, portfolio state"| BUD
  LED -->|"OHS/PL → CF · accounts"| INV
  BUD -->|"OHS/PL → CF · plan engine, rule timeline"| FC
  LED -->|"OHS/PL → CF · current state"| FC
  LED & BUD & FC -->|"OHS/PL → CF"| REP
```

Legend: U = upstream, D = downstream, OHS = open host service, PL = published language, CF = conformist, ACL = anti-corruption layer, Supplier → Customer = customer/supplier.

## Relationships and contracts

All modules run in one process (ADR-0003). A **contract** lives in the upstream module's `Contracts` project. It's either a **synchronous query interface** (reads) or an **integration message** sent through the outbox and Service Bus (writes, ADR-0004). The **published language** is the shared kernel's value types (`Money`, `Currency`, `AccountId`, `EnvelopeId`, `UserId`, `CycleLabel`) and the DTOs.

| # | Upstream → Downstream | Relationship | Contract (upstream `Contracts`) | Used for |
|---|---|---|---|---|
| R1 | Entra → Access | Conformist | Token claims (`oid`, `email`) | Who the user is |
| R2 | Access → every module | OHS/PL → Conformist | Queries: `IAccessQueries.GetSharedWithMe(userId)`, `GetOwnershipShares(accountIds)`. Messages: events `UserRegistered`, `MemberRemoved`; command `RegisterAccountOwner` / `UnregisterAccount` (received from Ledger) | Sharing filters, roles, ownership % in totals, per-user seeding, rule flagging (H8) |
| R3 | NBP, Enable Banking, IBKR Flex, CoinGecko → Integrations | Upstream → **ACL** | Their HTTP APIs, translated in Integrations only | Isolates vendor formats, rate limits and consent expiry |
| R4 | Integrations → Ledger | OHS/PL → Conformist | `IFxRates.GetMidRate(currency, date)` | `AmountBase` on movement legs |
| R5 | Integrations → Budgeting | OHS/PL → Conformist | `IBalancePrefill.GetProposedBalances(accountIds, date)` | Prefill at budgeting start (F20) |
| R6 | Integrations → Investments | OHS/PL → Conformist | `IPrices.GetPrice(instrumentId, date)`, `IHoldingsSync.GetPositions(connectionId)` | Holdings valuation, IBKR sync |
| R7 | Ledger → Budgeting | **Customer/Supplier** (Ledger supplies) | Queries: `ILedgerQueries`: positions at a date, movements since, envelope debts, money in transit, account graph (endpoints, card terms). Messages: commands `PostReconciliation`, `ExecuteApprovedPlan` (transfer instructions + envelope moves); events `ReconciliationPosted`, `ApprovedPlanExecuted`, `ApprovedPlanExecutionFailed` | Reconciliation, plan inputs, approval effects |
| R8 | Ledger → Investments | OHS/PL → Conformist | `ILedgerQueries.GetAccounts(type = Investment/Crypto)` | Which accounts hold instruments |
| R9 | Investments → Budgeting | OHS/PL → Conformist | `IValuations.GetAccountValues(accountIds, date)`, `IPortfolioQueries.GetAllocationState(groupId)` | Snapshots for Holdings/Synced accounts, `PortfolioSplit` fill-underweight |
| R10 | Budgeting → Forecasting | OHS/PL → Conformist | `IPlanSimulator.Simulate(openingState, ruleTimeline, cycleInputs)`, `IRuleTimeline.Get(userId)` | Replaying the real engine. Forecasting never re-implements rules. |
| R11 | Ledger → Forecasting | OHS/PL → Conformist | `ILedgerQueries.GetPositions(now)`, `GetOpenTransfers()` | Starting state (DH9) |
| R12 | Ledger, Budgeting, Forecasting → Reporting | OHS/PL → Conformist | Read-only queries on each | Cash flow, Sankey, net worth, envelopes, forecast fan, reviews |

**Direction rule.** Every contract type, query or message, lives in the **upstream** module's `Contracts`:

- synchronous **queries** and **integration commands** flow downstream → upstream (e.g. Budgeting sends `ExecuteApprovedPlan` to Ledger, and Ledger sends `RegisterAccountOwner` to Access);
- **integration events** flow upstream → downstream (e.g. Ledger publishes `ApprovedPlanExecuted` and Budgeting consumes it).

So there are no cycles in the project references, and Ledger never references Budgeting.

**Account ownership (amendment).** Ledger records `OwnerUserId` on each Account, and shows a user the accounts they own plus the accounts Access shares with them. Access keeps the shares and an ownership registry, fed by `RegisterAccountOwner`. A new account is therefore visible to its owner at once. Access-side checks such as "only the owner can invite" only need the registry, which is eventually consistent within seconds.

## Messages (ADR-0004)

One Service Bus **Basic** queue per receiving module. The outbox dispatcher routes each type to its receivers' queues.

| ID | Message | Kind | Defined in | Sender → receiver(s) | Queue(s) |
|---|---|---|---|---|---|
| MSG-01 | `PostReconciliation` | command | Ledger.Contracts | Budgeting → Ledger | `sbq-ledger` |
| MSG-02 | `ReconciliationPosted` | event | Ledger.Contracts | Ledger → Budgeting | `sbq-budgeting` |
| MSG-03 | `ExecuteApprovedPlan` | command | Ledger.Contracts | Budgeting → Ledger | `sbq-ledger` |
| MSG-04 | `ApprovedPlanExecuted` / `ApprovedPlanExecutionFailed` | event | Ledger.Contracts | Ledger → Budgeting | `sbq-budgeting` |
| MSG-05 | `RegisterAccountOwner` / `UnregisterAccount` | command | Access.Contracts | Ledger → Access | `sbq-access` |
| MSG-06 | `UserRegistered` | event | Access.Contracts | Access → Ledger (seed categories), Forecasting (seed scenarios) | `sbq-ledger`, `sbq-forecasting` |
| MSG-07 | `MemberRemoved` | event | Access.Contracts | Access → Budgeting (flag rules, H8) | `sbq-budgeting` |

Investments, Integrations and Reporting send and receive no messages: they only answer queries or read.

## Aggregate → context (exit criterion: each aggregate in exactly one context)

| Aggregate | Context |
|---|---|
| Cycle (incl. reconciliation), Plan, RuleSet | Budgeting |
| Scenario, PlannedExpense | Forecasting |
| Institution, Account (incl. credit card attributes), Envelope, Movement, BalanceSnapshot, **Transfer**, Counterparty, Category | Ledger |
| Instrument, Holding, PortfolioGroup | Investments |
| UserProfile, AccountMembership (role, ownership %), AccountInvitation | Access |
| BankConnection, BrokerConnection, FxRate (cache), PriceQuote (cache) | Integrations |
| *(none: read models only)* | Reporting |

**Changes compared with the spec's §7.2**, for stage 5 to fold in:

- `AccountMember` and `AccountInvitation` move out of the Account aggregate into Access as `AccountMembership` and `AccountInvitation`, keyed by `AccountId` (CH3).
- **Transfer** lives in Ledger, not Budgeting (CH1).
- "Obligations and reviews" from the big picture has no context of its own. Subscriptions are rule metadata (Budgeting), loans are Receivable/Payable accounts (Ledger), and the card statement check is a read model. The reviews are read models in Reporting (CH2).

## Context → module mapping

Modular monolith, following Tempo and TaskHive (ADR-0003):

```
api/src/
  BuildingBlocks/Stashflow.SharedKernel      Money, Currency, ids, CycleLabel, Result types
  Modules/<Context>/Stashflow.<Context>.Domain | .Application | .Infrastructure | .Contracts
  Hosts/Stashflow.Api, Hosts/Stashflow.Migrations
```

| Module | Domain highlights | Owns SQL schema |
|---|---|---|
| Budgeting | `PlanEngine`, `TransferBatcher`, `Reconciler`, Cycle/Plan/RuleSet | `budgeting` |
| Forecasting | `Forecaster` (calls `IPlanSimulator`) | `forecasting` |
| Ledger | Movement posting, position projection, envelope debt rules, the Transfer lifecycle | `ledger` |
| Investments | Valuation, fill-underweight, drift | `investments` |
| Reporting | Query handlers only, no domain | none (reads through contracts) |
| Access | Membership, invitations | `access` |
| Integrations | ACL clients, caches, connections | `integrations` |

Architecture tests enforce that a module reaches another module only through its `Contracts`, and only in the directions in the table above.

## Decisions (context hotspots)

Resolved on 2026-12-06. The owner approved CH2–CH4 as proposed. For CH1, the owner asked for the by-the-book method; the analysis below was presented and points one way.

| # | Question | Resolution |
|---|---|---|
| CH1 | Where does **Transfer** live? | **Ledger**, with Budgeting keeping **TransferInstruction** in its plan. See the analysis below. |
| CH2 | Do subscriptions, loans and card checks need their **own context**? | **No.** Each one is data that's already owned elsewhere: subscriptions are rule metadata (Budgeting), loans are Receivable/Payable accounts (Ledger), and the card has its own attributes (Ledger). The reviews are Reporting read models. |
| CH3 | Is sharing (**membership, ownership %**) part of Account or its own context? | **Its own context, Access**, upstream of every module, so Ledger doesn't become everyone's dependency. |
| CH4 | Is **Forecasting** its own context or part of Budgeting? | **Its own context**, conformist to Budgeting's plan engine (R10), which guarantees that "forecast = what the rules would do". |

### CH1 analysis: standard boundary heuristics applied to Transfer

| Heuristic (source) | Applied to Transfer | Points to |
|---|---|---|
| **Language**: one meaning per term inside a context (Evans, *Domain-Driven Design*) | "Transfer" means a *proposed* batched line in a plan, and also a *real* bank transfer with a lifecycle. Two meanings make two concepts: `TransferInstruction` and `Transfer`. | Split the concept |
| **Analysis pattern**: Proposed vs Implemented Action (Fowler, *Analysis Patterns*) | The instruction is the proposed action and belongs with the plan. The Transfer is the implemented action and belongs where actions are recorded. | Ledger |
| **Invariants / consistency boundary** (Vernon, *Effective Aggregate Design*) | Its state changes must post balanced movements through In-transit, and "waiting for funds" needs positions. No Plan rule depends on Transfer state once the plan is immutable. | Ledger |
| **Follow the policies** (Brandolini, design-level EventStorming) | Every Transfer event triggers a policy that posts a Movement (Ledger). None goes to Plan. | Ledger |
| **Who changes it and why** (Khononov, *Learning Domain-Driven Design*) | It's executed over days, often from iOS. It's created by plan approval, by expense offers (Ledger) and by hand, so only one of its three creators is Budgeting. | Ledger |
| **Dependency direction**: keep the context map acyclic | In Budgeting, Ledger's expense offers would have to call Budgeting, which is a cycle. In Ledger, Budgeting → Ledger `CreateTransfers` (R7) runs one way. | Ledger |

An Aggregate Design Canvas for Transfer (DDD Crew) is planned for stage 5, as the formal record of its lifecycle and invariants.
