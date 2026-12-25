# Stashflow: Solution plan

**Date**: 2026-12-06
**Status**: approved by the owner (2026-12-06).
**Pipeline stage**: 5 of 7 (`agentic-development/docs/plan.md` §6)
**Input**: approved stages 2–4 (`../eventstorming/`, `../contexts/`), design spec, ADR-0001–0003
**Companions**: [`test-scenarios.md`](test-scenarios.md) (Given/When/Then), [`aggregates/transfer.md`](aggregates/transfer.md) (Aggregate Design Canvas)

Every command, query and contract below has an **ID**. Stage 6 stories reference these IDs, and test scenarios reference them too. That's the traceability chain: spec feature → event → command ID → story → test.

---

## 1. Code layout

Following ADR-0003 and the Tempo/TaskHive layout:

```
stashflow/
  api/
    Stashflow.slnx, Directory.Build.props, Directory.Packages.props, global.json (.NET 11)
    src/
      BuildingBlocks/
        Stashflow.SharedKernel/        Money, Currency, ids (UUIDv7), CycleLabel, Result, DomainEvent,
        Stashflow.Messaging/           message envelope, outbox + inbox (EF configs), outbox dispatcher, receiver host,
                                       transport port + adapters: Azure Service Bus, in-memory (ADR-0004)
      Modules/
        Access/        Stashflow.Access.{Domain,Application,Infrastructure,Contracts}
        Integrations/  Stashflow.Integrations.{Domain,Application,Infrastructure,Contracts}
        Ledger/        Stashflow.Ledger.{Domain,Application,Infrastructure,Contracts}
        Investments/   Stashflow.Investments.{Domain,Application,Infrastructure,Contracts}
        Budgeting/     Stashflow.Budgeting.{Domain,Application,Infrastructure,Contracts}
        Forecasting/   Stashflow.Forecasting.{Domain,Application,Infrastructure,Contracts}
        Reporting/     Stashflow.Reporting.{Application,Infrastructure}   (no Domain, no Contracts consumers)
      Hosts/
        Stashflow.Api/                 minimal APIs per module (endpoint groups), auth, OpenAPI, ProblemDetails
        Stashflow.Migrations/          applies module migrations in order (§4.3)
    tests/
      Stashflow.<Module>.Domain.Tests  unit: aggregates, PlanEngine golden tests, Forecaster
      Stashflow.Api.Tests              integration: endpoints on Testcontainers SQL Server, tenant isolation
      Stashflow.Architecture.Tests     module boundaries and allowed edges (ADR-0003)
      Stashflow.Integrations.Contract.Tests  vendor fixtures (sanitized)
  web/          React + TypeScript (Vite), MSAL.js, TanStack Query, ECharts; OpenAPI-generated client
  ios/          SwiftUI, MSAL; OpenAPI-generated client (F19 only)
  e2e/          Playwright
  infra/main/   Terraform (§5), CI-only
  .github/workflows/  api.yml, web.yml, terraform.yml, ios.yml (build/test only)
  docs/
```

**Conventions**:
- **Domain folders**: value objects go in `Domain/ValueObjects/`, entities and aggregates in `Domain/Entities/`, with namespaces matching the folders. This applies to SharedKernel and to every module's Domain project.
- **Requests**: one handler per command or query (`<Verb><Noun>Handler`) in Application, called from the module's endpoint group.
- **Domain events**: raised by aggregates and dispatched in-process, inside the module's transaction, to handlers in the **same module** (the stage-3 policies).
- **Cross-module effects** are **integration messages** (§4.2): a command or event written to the module's **outbox** in the same transaction, then sent by the dispatcher to Service Bus and processed by the receiver with **inbox** deduplication (ADR-0004). **Cross-module reads** are synchronous `Contracts` queries. A transaction never spans two modules' schemas.
- **Errors**: domain errors map to `ProblemDetails` (400 validation, 403 access, 404, 409 invariant/state conflict).
- **Concurrency**: every aggregate has a `rowversion` concurrency token. A stale write returns 409.

## 2. Aggregates → entities and tables

Ids are `Guid` v7. Money is `decimal(19,4)` + `char(3)` currency. Every tenant-owned row has `OwnerUserId`, and account-scoped rows are filtered by the access set (§1, spec §7.1).

| Module (schema) | Aggregate root → table | Owned entities → tables | Notes |
|---|---|---|---|
| Access (`access`) | UserProfile → `user_profiles` | — | Id = Entra `oid` |
| | AccountMembership → `account_memberships` | — | **Shares only**: the members other than the owner. Unique (AccountId, UserId). The owner's share = 100% − Σ members |
| | AccountOwnership → `account_ownerships` | — | Registry fed by MSG-05 (`RegisterAccountOwner`). Used for owner-only checks (inviting, changing the split) |
| | AccountInvitation → `account_invitations` | — | `TokenHash`, `ExpiresAt`, single use |
| Integrations (`integrations`) | BankConnection → `bank_connections` | `bank_connection_links` | Consent expiry |
| | BrokerConnection → `broker_connections` | `broker_connection_links` | The token itself is in Key Vault; only its secret name is stored |
| | FxRate → `fx_rates` | — | PK (Currency, Date). Cache |
| | PriceQuote → `price_quotes` | — | PK (InstrumentId, Date). Cache |
| Ledger (`ledger`) | Institution → `institutions` | — | |
| | Account → `accounts` | card attributes as columns (nullable) | **OwnerUserId**, Type, Currency, ParentAccountId, IsTransferEndpoint, ValuationMode, CounterpartyId. Visible to the owner, or to members via `GetSharedWithMe` |
| | Envelope → `envelopes` | — | PaybackSource, IsProtected, IsSystemUnallocated |
| | Movement → `movements` | `movement_legs` | Leg node: `Account` (AccountId + EnvelopeId), `External`, `InTransit`. A check constraint plus the domain ensure Σ legs per currency = 0 |
| | *(projection)* → `positions` | — | (AccountId, EnvelopeId) → balance. Updated in the same transaction as each movement; rebuildable |
| | BalanceSnapshot → `balance_snapshots` | — | Unique (AccountId, AsOf). `IsUnchangedMark` |
| | Transfer → `transfers` | — | See `aggregates/transfer.md` |
| | Counterparty → `counterparties`; Category → `categories` | — | System categories are seeded per user |
| Investments (`investments`) | Instrument → `instruments` | — | |
| | Holding → `holdings` | — | Unique (AccountId, InstrumentId) |
| | PortfolioGroup → `portfolio_groups` | `portfolio_targets` | Σ target % = 100 |
| Budgeting (`budgeting`) | RuleSet → `rule_sets` | `rule_set_versions`, `rules` | A rule's `AmountSpec`, `DestinationSpec` and `Conditions` are JSON columns. Each rule has a stable **`RuleKey`** across versions (see §2.1) |
| | Cycle → `cycles` | `reconciliation_lines`, `reattributions` | Unique (OwnerUserId, Label). A filtered unique index allows at most one `Budgeting` per user |
| | Plan → `plans` | `plan_allocations`, `plan_one_offs`, `plan_overrides`, `plan_choices`, `transfer_instructions` | One per cycle. Read-only after approval. Execution status: Approved → Executing → Executed, or ExecutionFailed (process manager, §4.3) |
| | SubscriptionUsage → `subscription_usage` | — | Introduced in §2.1 |
| every sending module | — | `outbox_messages`, `outbox_message_destinations` | Message: MessageId, Type, SchemaVersion, Payload (JSON), CorrelationId, CausationId, OwnerUserId, OccurredAt, PublishAt. Destination (one row per queue): Queue, DispatchedAt, Attempts |
| every receiving module | — | `inbox_messages` | MessageId (PK), Type, ProcessedAt. Written in the same transaction as the handler's effects |
| Forecasting (`forecasting`) | Scenario → `scenarios` | assumptions as JSON | |
| | PlannedExpense → `planned_expenses` | — | |

### 2.1 Finding made while planning: subscription state vs immutable rule versions

The spec stores `LastUsedOn` and the review state on the rule itself. Published rule versions are immutable (H1), though, so marking a subscription *used* would need a new rule version every time. The fix:

- Rules get a stable **`RuleKey`** that's carried across versions. It's also what plan overrides and choices reference.
- Review state moves to a small **SubscriptionUsage** aggregate in Budgeting: `RuleKey`, `LastUsedOn`, `SnoozedUntil`.
- **Cancel** publishes a new rule set version automatically, with `activeTo = today` on that rule. That's the only rule edit a review makes.

This adds an aggregate to Budgeting. The stage 4 context map isn't affected, since it stays inside Budgeting.

## 3. Commands, queries and endpoints

REST under `/api/v1`. The user is always taken from the token. **(C)** = command, **(Q)** = query, **(P)** = a policy or contract call with no HTTP endpoint.

### 3.1 Access

| ID | Command / query | Endpoint |
|---|---|---|
| ACC-01 | (C) Invite member | `POST /accounts/{accountId}/invitations` |
| ACC-02 | (C) Accept invitation | `POST /invitations/{token}/accept` |
| ACC-03 | (C) Change member role / ownership split | `PUT /accounts/{accountId}/members` (whole split, so Σ = 100% is atomic) |
| ACC-04 | (C) Remove member | `DELETE /accounts/{accountId}/members/{userId}` |
| ACC-Q1 | (Q) Me, members of an account | `GET /me`, `GET /accounts/{accountId}/members` |
| ACC-P1 | (P) `IAccessQueries.GetSharedWithMe`, `GetOwnershipShares` | query contract (R2) |
| ACC-M1 | (M) Handle `RegisterAccountOwner` / `UnregisterAccount` (MSG-05) | `sbq-access` |

### 3.2 Integrations

| ID | Command / query | Endpoint |
|---|---|---|
| INT-01 | (C) Start bank connection (Enable Banking auth) | `POST /connections/bank` → redirect URL |
| INT-02 | (C) Complete bank connection | `GET /connections/bank/callback` |
| INT-03 | (C) Link external accounts | `PUT /connections/bank/{id}/links` |
| INT-04 | (C) Disconnect / reconnect | `DELETE /connections/bank/{id}`, `POST /connections/bank/{id}/reconnect` |
| INT-05 | (C) Register IBKR Flex token + query | `POST /connections/broker` |
| INT-06 | (C) Link broker accounts | `PUT /connections/broker/{id}/links` |
| INT-Q1 | (Q) Connections with expiry | `GET /connections` |
| INT-P1–P4 | (P) `IFxRates`, `IBalancePrefill`, `IPrices`, `IHoldingsSync` | contracts (R4–R6) |

### 3.3 Ledger

| ID | Command / query | Endpoint |
|---|---|---|
| LED-01 | (C) Add / edit / archive institution | `POST/PUT/DELETE /institutions[/{id}]` |
| LED-02 | (C) Open / edit / archive account | `POST/PUT/DELETE /accounts[/{id}]` |
| LED-03 | (C) Create / edit / archive envelope | `POST/PUT/DELETE /envelopes[/{id}]` |
| LED-04 | (C) Set payback source | `PUT /envelopes/{id}/payback-source` |
| LED-05 | (C) Manage counterparties, categories | `POST/PUT/DELETE /counterparties`, `/categories` |
| LED-06 | (C) Record inflow | `POST /movements/inflows` |
| LED-07 | (C) Record expense (split, receivable parts) | `POST /movements/expenses` → 201 + **transfer offers** (payback now, cover) |
| LED-08 | (C) Correct expense | `POST /movements/{id}/corrections` |
| LED-09 | (C) Move between envelopes | `POST /movements/envelope-moves` |
| LED-10 | (C) Record balance snapshot / mark unchanged | `PUT /accounts/{id}/snapshots/{asOf}` `{ balance }` or `{ unchanged: true }` |
| LED-11 | (C) Create transfer (by hand, or by accepting an offer) | `POST /transfers` `{ origin: manual \| expense, expenseId?, … }` |
| LED-12 | (C) Initiate transfer | `POST /transfers/{id}/initiate` `{ actualAmount? }` |
| LED-13 | (C) Settle transfer | `POST /transfers/{id}/settle` `{ arrivedAmount? }` |
| LED-14 | (C) Initiate and settle (instant) | `POST /transfers/{id}/complete` |
| LED-15 | (C) Skip transfer | `POST /transfers/{id}/skip` |
| LED-16 | (C) Reverse transfer | `POST /transfers/{id}/reverse` |
| LED-17 | (C) Mark payment paid | `POST /transfers/{id}/pay` `{ amount? }` |
| LED-Q1 | (Q) Accounts, envelopes, positions (`?asOf`), movements (`?from&to`), envelope debts, open transfers (checklist with *ready / waiting for funds*), in-transit warnings | `GET /accounts`, `/envelopes`, `/positions`, `/movements`, `/envelope-debts`, `/transfers?status=open`, `/transfers/warnings` |
| LED-P1 | (P) `ILedgerQueries` (positions at date, movements since, debts, in transit, account graph, open transfers) | contract (R7, R8, R11, R12) |
| LED-M1 | (M) Handle `PostReconciliation` (MSG-01) → post movements → publish `ReconciliationPosted` (MSG-02) | `sbq-ledger` |
| LED-M2 | (M) Handle `ExecuteApprovedPlan` (MSG-03) → create Transfers (idempotent per instruction id) + post envelope moves → publish `ApprovedPlanExecuted`, or `ApprovedPlanExecutionFailed` with reasons (MSG-04) | `sbq-ledger` |
| LED-M3 | (M) Handle `UserRegistered` (MSG-06) → seed system categories | `sbq-ledger` |

### 3.4 Investments

| ID | Command / query | Endpoint |
|---|---|---|
| INV-01 | (C) Add / edit instrument | `POST/PUT /instruments[/{id}]` |
| INV-02 | (C) Set holding quantity | `PUT /accounts/{accountId}/holdings/{instrumentId}` |
| INV-03 | (C) Sync holdings from broker | `POST /accounts/{accountId}/holdings/sync` |
| INV-04 | (C) Create portfolio group / set targets | `POST/PUT /portfolio-groups[/{id}]` |
| INV-Q1 | (Q) Allocation vs target, rebalance suggestions | `GET /portfolio-groups/{id}/allocation`, `/rebalance-suggestions` |
| INV-P1 | (P) `IValuations.GetAccountValues`, `IPortfolioQueries.GetAllocationState` | contract (R9) |

### 3.5 Budgeting

| ID | Command / query | Endpoint |
|---|---|---|
| BUD-01 | (C) Start budgeting | `POST /cycles` `{ label }` |
| BUD-02 | (Q) Proposed balances (prefill + valuations) | `GET /cycles/{label}/proposed-balances` |
| BUD-03 | (C) Confirm balances | `POST /cycles/{label}/balances/confirm` |
| BUD-04 | (P) Propose reconciliation (on BUD-03) | — |
| BUD-05 | (C) Reattribute difference | `PUT /cycles/{label}/reconciliation/reattributions` |
| BUD-06 | (C) Accept reconciliation | `POST /cycles/{label}/reconciliation/accept` |
| BUD-07 | (P) Compute draft plan (on MSG-02, see BUD-M1) | — |
| BUD-08 | (C) Add / remove one-off item | `POST/DELETE /cycles/{label}/plan/one-offs[/{id}]` |
| BUD-09 | (C) Override allocation | `PUT /cycles/{label}/plan/overrides/{ruleKey}` |
| BUD-10 | (C) Resolve choice (shortfall / debt / payback) | `PUT /cycles/{label}/plan/choices/{choiceId}` |
| BUD-11 | (C) Approve plan | `POST /cycles/{label}/plan/approve` |
| BUD-12 | (C) Discard plan | `POST /cycles/{label}/plan/discard` |
| BUD-13 | (C) Create rule set / draft version (copy of latest) | `POST /rulesets`, `POST /rulesets/{id}/versions` |
| BUD-14 | (C) Edit draft version (rules, order) | `PUT /rulesets/{id}/versions/{vid}` |
| BUD-15 | (C) Publish version | `POST /rulesets/{id}/versions/{vid}/publish` `{ effectiveFrom }` |
| BUD-16 | (Q) Dry run | `POST /rulesets/{id}/versions/{vid}/dry-run` `{ label }` |
| BUD-17 | (C) Subscription used / snooze / cancel | `POST /subscriptions/{ruleKey}/used \| snooze \| cancel` |
| BUD-Q1 | (Q) Cycles, cycle detail with reconciliation worksheet, plan per account, rule order view | `GET /cycles[/{label}]`, `/cycles/{label}/plan`, `/rulesets/{id}/versions/{vid}` |
| BUD-P1 | (P) `IPlanSimulator.Simulate`, `IRuleTimeline.Get` | query contract (R10) |
| BUD-M1 | (M) Handle `ReconciliationPosted` (MSG-02) → close the previous cycle → BUD-07 | `sbq-budgeting` |
| BUD-M2 | (M) Handle `ApprovedPlanExecuted` / `ApprovedPlanExecutionFailed` (MSG-04) → plan *Executed* + cycle *Open*, or *ExecutionFailed* | `sbq-budgeting` |
| BUD-M3 | (M) Handle `MemberRemoved` (MSG-07) → disable and flag rules | `sbq-budgeting` |
| BUD-18 | (C) Retry plan execution (re-sends MSG-03, same id) | `POST /cycles/{label}/plan/retry-execution` |

### 3.6 Forecasting

| ID | Command / query | Endpoint |
|---|---|---|
| FC-01 | (C) Define / adjust scenario | `POST/PUT/DELETE /scenarios[/{id}]` |
| FC-02 | (C) Schedule planned expense | `POST/PUT/DELETE /planned-expenses[/{id}]` |
| FC-M1 | (M) Handle `UserRegistered` (MSG-06) → seed default scenarios | `sbq-forecasting` |
| FC-Q1 | (Q) Run forecast | `POST /forecast` `{ scenarioIds[], horizonMonths }`. Uses POST because of the request body; it's side-effect free and cached by input hash |

### 3.7 Reporting (queries only)

| ID | Query | Endpoint |
|---|---|---|
| REP-Q1 | Dashboard tiles | `GET /reports/dashboard` |
| REP-Q2 | Cash flow per cycle | `GET /reports/cashflow?from&to` |
| REP-Q3 | Sankey | `GET /reports/sankey?cycle&view=physical\|envelope` |
| REP-Q4 | Net worth / balances over time | `GET /reports/net-worth?from&to&household` |
| REP-Q5 | Envelope status | `GET /reports/envelopes?from&to` |
| REP-Q6 | Spending | `GET /reports/spending?from&to` |
| REP-Q7 | Reviews: subscriptions, loans, card statement | `GET /reports/reviews` |
| REP-Q8 | Forecast fan (via Forecasting) | `GET /reports/forecast?accountId\|envelopeId&until` |

Every report supports `Accept: text/csv`.

## 4. Events, messages and data flow

**(M)** = a message handler (ADR-0004). Message IDs (MSG-xx) are as in `../contexts/context-map.md` *Messages*.

### 4.1 Domain events (in-module, dispatched in the module's transaction)

| Module | Event → handler (stage-3 policy) |
|---|---|
| Ledger | `ExpenseRecorded` → build transfer offers (returned in LED-07's response, not stored) · `TransferInitiated` → post transfer out · `TransferSettled` → post transfer in · `TransferReversed` → post reversal · `PaymentMade` → post expense · `AccountOpened` / `AccountArchived` → outbox MSG-05 |
| Budgeting | `BalancesConfirmed` → propose reconciliation · `ReconciliationAccepted` → outbox MSG-01 · `RuleSetVersionPublished` → recalculate the draft plan if one exists and the version is in effect · `PlanApproved` → outbox MSG-03 · `PlanDiscarded` → open the cycle |
| Access | `UserRegistered` → outbox MSG-06 · `MemberRemoved` → outbox MSG-07 |

### 4.2 Integration messages

| ID | Message | Outbox of | Queue(s) | Handler |
|---|---|---|---|---|
| MSG-01 | `PostReconciliation` (cycle, lines, reattributions) | Budgeting | `sbq-ledger` | LED-M1 |
| MSG-02 | `ReconciliationPosted` | Ledger | `sbq-budgeting` | BUD-M1 |
| MSG-03 | `ExecuteApprovedPlan` (plan id, transfer instructions, payments, envelope moves) | Budgeting | `sbq-ledger` | LED-M2 |
| MSG-04 | `ApprovedPlanExecuted` / `ApprovedPlanExecutionFailed` | Ledger | `sbq-budgeting` | BUD-M2 |
| MSG-05 | `RegisterAccountOwner` / `UnregisterAccount` | Ledger | `sbq-access` | ACC-M1 |
| MSG-06 | `UserRegistered` | Access | `sbq-ledger`, `sbq-forecasting` | LED-M3, FC-M1 |
| MSG-07 | `MemberRemoved` | Access | `sbq-budgeting` | BUD-M3 |

Each message type is defined in the **upstream** module's `Contracts` (context-map *Direction rule*). Contract DTOs and messages reference only SharedKernel types (architecture tests).

### 4.3 Process managers (Budgeting)

| Flow | Steps | What the user sees |
|---|---|---|
| **Close the previous cycle** | BUD-06 *Accept reconciliation* → cycle `ReconciliationAccepted` + MSG-01 → Ledger posts (LED-M1) → MSG-02 → **BUD-M1**: previous cycle *Closed* → compute the draft plan (BUD-07) | "Posting reconciliation…", usually under a few seconds |
| **Execute the approved plan** | BUD-11 *Approve plan* → plan `Approved`/`Executing` + MSG-03 → Ledger creates Transfers and envelope moves (LED-M2) → MSG-04 → **BUD-M2**: plan `Executed` + cycle *Open*, or `ExecutionFailed` with reasons (e.g. an account archived since the plan was computed) | "Creating transfers…", then the checklist. On failure: the reasons and *Retry* (re-sends MSG-03 with the same id; idempotent) |
| **Member removed** | MSG-07 → **BUD-M3**: disable and flag the removed member's rules that target the account | A flag in the rule order view |

Plus **FC-M1**: handle `UserRegistered` (MSG-06) → seed the three default scenarios.

### 4.4 Delivery guarantees

- At least once from outbox to queue, and effectively once in effect, thanks to the inbox. Handlers check state, so they're idempotent (e.g. a Transfer is unique per `TransferInstructionId`).
- No ordering is assumed between messages. Each flow above waits for its confirming event.
- After 10 delivery attempts a message goes to the dead-letter queue, and an alert fires. The runbook covers inspecting the message, fixing the cause and resubmitting.

### 4.3 Migrations

- One EF Core `DbContext` per module, with its own schema and its own `__EFMigrationsHistory` table in that schema.
- `Stashflow.Migrations` applies them in order: **Access → Integrations → Ledger → Investments → Budgeting → Forecasting**. There are no cross-schema foreign keys, so the order only matters for seed data.
- **Seed data**, per user on first sign-in (Access raises `UserRegistered`, MSG-06):
  - system categories;
  - the *Unallocated* envelope for each new account (Ledger handles that on account creation);
  - the three default scenarios.
- Migrations run as the `id-stashflow-migrations` identity, which platform adds to `db_owner` (PA-409). Platform gives the API identity a database user with no roles, so Access's first migration grants it `db_datareader` + `db_datawriter` + `EXECUTE` (platform ADR-0005, PA-417). The migration skips the grants when that user doesn't exist (local and test databases).

## 5. Infrastructure

### 5.1 `stashflow/infra/main` (Terraform, CI-only, same pattern as Tempo)

| Resource | Name | When | Notes |
|---|---|---|---|
| Resource group (data) | `rg-stashflow` | phase 1 | Created by platform bootstrap |
| User-assigned identities | `id-stashflow-api`, `id-stashflow-migrations` | phase 1 | Database users created by platform (§5.2) |
| Container app | `ca-stashflow-api` | phase 1 | Shared environment, min 0 / max 1 replica, 0.25 vCPU / 0.5 GiB, ingress HTTPS on 8080, image `ghcr.io/lukaszkot/stashflow-api` (Terraform sets the first image only) |
| Container Apps Job | `caj-stashflow-migrate` | phase 1 | Manual trigger, image `stashflow-migrations`, started by CI before each rollout |
| Application Insights | `appi-stashflow` | phase 1 | Workspace-based on platform's shared Log Analytics. Sampling on, 30-day retention |
| Static Web App | `stapp-stashflow` | phase 1 | Free plan |
| Service Bus namespace (**Basic**) | `sb-stashflow-<suffix>` | phase 1 | Queues `sbq-access`, `sbq-ledger`, `sbq-budgeting`, `sbq-forecasting` (max delivery 10, dead-lettering on expiry, Basic's maximum TTL of 14 days, counted from `PublishAt` for scheduled messages). Local auth disabled; RBAC only: the API identity gets *Azure Service Bus Data Sender* + *Data Receiver* on the namespace (ADR-0004) |
| Container app scale rule | KEDA `azure-servicebus` on the 4 queues | phase 1 | Wakes the API when messages are waiting. Authenticated with the API's managed identity (verified in PA-413). Plus an explicit `http` rule, because Container Apps drops its default one when an app has any other rule |
| App registrations (azuread, External ID tenant) | `Stashflow API` (exposes `access_as_user`), `Stashflow Web` (SPA redirect URIs), `Stashflow iOS` (public client) | phase 1 | Same approach as Tempo: registered from this repo against the shared tenant |
| Key Vault | `kv-stashflow-<suffix>` | **phase 5** (first integration) | RBAC mode. The API identity gets *Key Vault Secrets User* |
| Alerts | Action group `ag-stashflow` (email to the owner) + metric alerts: API 5xx > 0 over 15 min; migration job execution failed; **Service Bus dead-lettered messages > 0** | phase 1 | Metric alerts, not log-search alerts, for cost |

### 5.2 Changes in `platform` (separate PRs, low autonomy per platform CLAUDE.md)

1. `infra/bootstrap`: add `stashflow` to the `apps` list. This creates the resource group, the state container and the CI identity (ADR-0007). The owner applies it locally.
2. `infra/main`:
   - the `stashflow` free-tier database on the shared SQL server;
   - database users: `id-stashflow-migrations` (`db_owner`), `id-stashflow-api` (no roles; Stashflow's first migration grants them, §4.3) and the owner (read-only);
   - grants in `app_grants.tf` on the Container Apps environment and the Log Analytics workspace.
3. `workspace.dsl`: the C4 delta below.
4. GitHub settings in `stashflow`, following Tempo's README table: client, tenant and subscription ids, state and environment ids.

### 5.3 C4 delta for `platform/workspace.dsl`

```
stashflow = softwareSystem "Stashflow" "Personal money flows: rules-based monthly budgeting, ledger with envelopes, transfers, forecast. Web and iPhone clients." "App" {
    stashflowWeb = container "Web app" "Budgeting, rules, reports." "React, MSAL, ECharts, Azure Static Web Apps (Free)" "WebApp"
    stashflowIos = container "iPhone app" "Quick expense, balances, transfer checklist." "SwiftUI, MSAL" "MobileApp"
    stashflowApi = container "API" "Modular monolith: Access, Integrations, Ledger, Investments, Budgeting, Forecasting, Reporting. Scales to zero." "ASP.NET Core (.NET 11), container app"
    stashflowMigrate = container "Migrations job" "Applies module migrations before each rollout." "Container Apps Job"
    stashflowDb = container "Database" "One schema per module." "Azure SQL free-tier serverless database" "Database"
    stashflowSb = container "Service Bus" "Module messaging: one queue per receiving module (outbox → queue → inbox)." "Azure Service Bus Basic" "Infrastructure"
    stashflowKv = container "Key Vault" "Integration credentials (Flex token, Enable Banking key, CoinGecko key)." "Azure Key Vault" "Infrastructure"
}
nbp = softwareSystem "NBP API" "FX mid rates." "External"
enableBanking = softwareSystem "Enable Banking" "PSD2 balances, restricted mode." "External"
ibkrFlex = softwareSystem "IBKR Flex Web Service" "Broker positions and prices." "External"
coinGecko = softwareSystem "CoinGecko" "Crypto prices." "External"

user -> stashflowWeb "Uses"
user -> stashflowIos "Uses"
stashflowWeb -> identityTenant "Authenticates users via" "MSAL"
stashflowIos -> identityTenant "Authenticates users via" "MSAL"
stashflowApi -> identityTenant "Validates access tokens issued by"
stashflowWeb -> stashflowApi "Calls" "HTTPS, bearer token"
stashflowIos -> stashflowApi "Calls" "HTTPS, bearer token"
stashflowApi -> stashflowDb "Reads from and writes to" "EF Core, managed identity"
stashflowMigrate -> stashflowDb "Migrates" "EF Core, managed identity"
stashflowApi -> stashflowKv "Reads secrets from" "managed identity"
stashflowApi -> stashflowSb "Sends and receives module messages via" "AMQP, managed identity"
stashflowApi -> nbp "Fetches FX rates from" "HTTPS"
stashflowApi -> enableBanking "Fetches balances from" "HTTPS"
stashflowApi -> ibkrFlex "Fetches positions from" "HTTPS"
stashflowApi -> coinGecko "Fetches prices from" "HTTPS"
stashflowApi -> sharedCompute "Runs on"
stashflowDb -> sharedData "Hosted on"
stashflowApi -> ghcr "Container image pulled from"
```

Plus a `container stashflow "StashflowContainers"` view.

### 5.4 Cost impact

Unit prices are from the Azure Retail Prices API (West Europe and Poland Central, checked 2026-12-24 in PA-413). The monthly amounts are estimates for one user.

| Item | Expected monthly cost | Why |
|---|---|---|
| Container app + job | ~0 | Scales to zero; one user, a few sessions a month, within the free monthly grant |
| SQL database | 0 | Free-tier database (platform ADR-0005); the database wakes only on use |
| Static Web App | 0 | Free plan |
| Application Insights | ~0 | Low volume. The first 5 GB a month are free, then $2.99 per GB, shared with everything else on that allowance |
| Key Vault (phase 5+) | < $0.10 | A handful of secret reads a month |
| Service Bus Basic | ≤ $0.02 | $0.05 per million operations, no base fee. KEDA checks four queues every 30 seconds, about 350,000 checks a month if they're billed; messages add thousands |
| Metric alerts (3) | $0–0.30 | The first 10 monitored metrics are free, then $0.10 each |
| **Total** | **≈ $0–1 / month** | |

## 6. ADRs

- **ADR-0003** (proposed, stage 4) covers the module structure. It was amended so that writes between modules are asynchronous.
- **ADR-0004** (proposed, stage 5, the owner's decision) covers cross-module writes through a transactional outbox and Azure Service Bus Basic, with an inbox and process managers.
- The other decisions here (schema per module, `RuleKey` and SubscriptionUsage, the account ownership registry) are local design choices recorded in this plan.

## 7. Test strategy

| Layer | Tool | What | Gate |
|---|---|---|---|
| Domain unit | xUnit | Aggregates' invariants. **PlanEngine golden tests**: the §4 case study and the loop case. TransferBatcher. Forecaster consistency. Fill-underweight. Ledger property test: a projection rebuild equals the incremental projection | Every PR |
| Integration | xUnit + Testcontainers (SQL Server) + WebApplicationFactory, with the **in-memory transport** | Every endpoint. **Tenant isolation per endpoint** (user A vs user B). Viewer can't write. Outbox written atomically with the change. Inbox deduplication under redelivery. Process managers (§4.3) | Every PR |
| Messaging | Testcontainers + **Azure Service Bus emulator** | The transport adapter end to end: dispatch → queue → receive → inbox, dead-lettering after max delivery | Every PR (emulator availability to verify in the first ticket) |
| Architecture | xUnit over the `ProjectReference` graph in the csproj files (not NetArchTest: the compiler drops unused references, so an added but unused reference wouldn't show in the assemblies) | ADR-0003 rules and the allowed context-map edges | Every PR |
| Contract | xUnit with recorded fixtures | Integrations ACL against sanitized vendor responses | Every PR |
| End to end | Playwright (`e2e/`) | The budgeting happy path (start → balances → reconcile → review → approve → initiate → settle), expense with a payback offer, a shared account | Merge to main |
| iOS | XCTest (light) | Quick-expense form validation, checklist state mapping | iOS workflow |

The **Given/When/Then scenarios** derived from the stage 3 commands and invariants are in [`test-scenarios.md`](test-scenarios.md). They become the failing tests that stage 7 starts each story with.

## 8. Changes folded into the design spec

- §7.1/§7.2: membership and invitations moved to Access; Transfer in Ledger; `RuleKey` and SubscriptionUsage.
- §9: points to ADR-0003 and this plan's §1 layout.
