# ADR-0004: Cross-module writes through a transactional outbox and Azure Service Bus (Basic)

**Date**: 2026-12-06
**Status**: accepted
**Deciders**: Łukasz Kot (with Claude Code)
**Jira**: —

## Context

ADR-0003 makes Stashflow a modular monolith with one module per bounded context. Its first draft had modules change each other's data through **synchronous** contract calls inside one shared database transaction. For example, *Approve plan* made Budgeting call Ledger's `CreateTransfers` in the same transaction. That keeps the modules coupled at runtime and in their transactions: a module couldn't be moved out of the process later without rewriting those flows, and one module's failure rolls back another's.

The owner decided that modules communicate through the **outbox pattern and a message broker (Azure Service Bus)**. The owner also chose:

- **Scope**: commands and events that **change another module's data** go asynchronously. **Reads stay synchronous**, in-process, through `Contracts` queries.
- **Broker**: **Service Bus Basic**, in Stashflow's own namespace. Azure retail prices for West Europe, from the Azure Retail Prices API on 2026-12-06:
  - Basic: $0.05 per million operations, no base fee;
  - Standard: $10 a month base fee, 13M operations included.
  Basic has queues only: no topics, transactions, duplicate detection or sessions.

## Decision

### Messages

- **Two kinds**, both JSON with an envelope: `MessageId` (UUIDv7), `Type`, `SchemaVersion`, `CorrelationId`, `CausationId`, `OwnerUserId`, `OccurredAt`, `PublishAt`.
  - **Integration commands**, which ask a module to do something. They're defined in the **receiver's** `Contracts`. Example: `Ledger.Contracts.ExecuteApprovedPlan`.
  - **Integration events**, which say that something happened. They're defined in the **publisher's** `Contracts`. Example: `Ledger.Contracts.ApprovedPlanExecuted`.
- Either way, the message type lives in the **upstream** module's `Contracts`, so the dependency directions of the context map are unchanged.

### Outbox (sender side)

- Every module that sends has an `outbox_messages` table in its own schema. A message is written **in the same transaction** as the aggregate change that causes it.
- An **outbox dispatcher** (a hosted service in `Stashflow.Api`) sends pending messages to Service Bus:
  - right after the transaction commits, as a fast path;
  - plus a periodic sweep while the app is awake.
- Basic has no topics, so the dispatcher **routes** each message type to the queues of its receiving modules (a routing table in code) and records delivery per destination.
- **Scheduled delivery**: a message can be written with a future `PublishAt` (e.g. a reminder notification). It defaults to `OccurredAt`.
  - The dispatcher sends it right away as a Service Bus **scheduled message** (`ScheduledEnqueueTime`, available on Basic). The broker holds it and puts it on the queue when it's due.
  - The broker holds the delay rather than the outbox, because the app may be scaled to zero at that time. The KEDA rule wakes it when the message appears.
  - Scheduled messages aren't cancelled. Their handlers check state and skip a message that's no longer relevant.

### Queues and inbox (receiver side)

- There's **one queue per receiving module**: `sbq-access`, `sbq-ledger`, `sbq-budgeting`, `sbq-forecasting`. Modules with nothing to receive get no queue.
- Each receiver processes with peek-lock. Its handler records the `MessageId` in its own `inbox_messages` table **in the same transaction** as its effects, so a redelivered message is acknowledged without being applied twice. That's effectively-once processing without broker-side duplicate detection.
- Delivery attempts are capped at **10**, after which the message goes to the queue's dead-letter queue. A dead-letter count > 0 raises an alert.
- **No ordering is assumed.** Handlers are idempotent and check state, and multi-step flows are driven by a **process manager** that waits for the confirming event.

### Waking up

- The API scales to zero (ADR-0001). Messages are only produced during requests, so the dispatcher runs while the app is awake.
- To also wake the app for messages left in a queue (e.g. after a failure), the container app gets a **KEDA `azure-servicebus` scale rule** on the four queues. Whether that rule can authenticate with the managed identity, rather than a connection string, is to be verified in the infra ticket.

### Building block

- `Stashflow.Messaging` (BuildingBlocks) holds the envelope, outbox and inbox EF configurations, the dispatcher, the receiver host and a transport port with two adapters:
  - **Azure Service Bus**, for production and for integration tests against the Service Bus emulator;
  - **in-memory**, for fast tests.

## Alternatives Considered

### Alternative 1: Synchronous contract calls in one database transaction (ADR-0003's first draft)
- **Pros**: atomic, immediate, no infrastructure.
- **Cons**: modules are coupled at runtime and in their transactions; extracting a module later means rewriting every cross-module flow.
- **Why not**: the owner chose the outbox and a broker, so the boundaries hold at runtime too.

### Alternative 2: Service Bus Standard (topics)
- **Pros**: native publish/subscribe, duplicate detection, broker transactions.
- **Cons**: $10 a month base fee for an app that costs ≈ $0 otherwise.
- **Why not**: cost. Queues per receiver plus an inbox give the same guarantees at this scale. Moving to Standard later changes only the transport adapter and the routing table.

### Alternative 3: An outbox with an in-process dispatcher and no broker
- **Pros**: no Azure resource at all.
- **Cons**: no durable queue, retries or dead-lettering outside the database, and nothing to wake the app when work is pending. It isn't a real boundary if modules are ever split out.
- **Why not**: the owner asked for a message broker.

## Consequences

### Positive
- Modules are decoupled at runtime: a failing receiver doesn't roll back the sender's change, and messages are retried.
- Any module can move to its own process later without changing its messages.
- Every cross-module effect is traceable through `CorrelationId` and `CausationId`.

### Negative
- **Eventual consistency for the user**. After *Approve plan*, the Transfers appear once Ledger has processed the command, usually within seconds. The UI shows *executing…* until the confirming event arrives. Likewise, the draft plan appears after Ledger confirms the reconciliation movements.
- More moving parts: outbox and inbox tables per module, a dispatcher, a receiver host, process managers, a dead-letter alert.
- A Service Bus namespace to provision, and RBAC roles per identity.

### Risks
- **Lost messages**: prevented by the outbox (written atomically) and the sweep. Dead-lettered messages raise an alert, and there's a runbook to resubmit them after fixing the cause.
- **Poison messages from schema changes**: each message carries `SchemaVersion`, and receivers accept the current and previous versions during a rollout.
- **Scheduled messages expiring**: a message that is scheduled further out than the queue's default time-to-live expires before it's delivered. Each queue's TTL is set longer than the furthest `PublishAt` we use.
- **KEDA identity auth not supported**: fall back to a listen-only SAS connection string, stored as a Container Apps secret.
