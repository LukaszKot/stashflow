# ADR-0003: Modular monolith, one module per bounded context

**Date**: 2026-12-06
**Status**: accepted
**Deciders**: Łukasz Kot (with Claude Code)
**Jira**: —

## Context

Stage 4 of the design pipeline (`docs/design/contexts/context-map.md`) splits Stashflow into seven bounded contexts: Budgeting, Forecasting, Ledger, Investments, Reporting, Access and Integrations. Their relationships are one-directional: no cycles, with Ledger, Access and Integrations upstream. ADR-0001 settles hosting (one container app that scales to zero) but not how the code is organised. Tempo (Tempo ADR-0002) and TaskHive (TaskHive ADR-0001) already use a modular monolith with per-module `Domain`, `Application`, `Infrastructure` and `Contracts` projects, enforced by architecture tests.

## Decision

- The API is a **modular monolith** with the same layout as Tempo and TaskHive:
  - `api/src/Modules/<Context>/Stashflow.<Context>.Domain | .Application | .Infrastructure | .Contracts`, one module per bounded context;
  - `api/src/BuildingBlocks/Stashflow.SharedKernel`: the published language's value types (`Money`, `Currency`, ids, `CycleLabel`);
  - two hosts: `Stashflow.Api` (the container app) and `Stashflow.Migrations` (the manually triggered job, ADR-0001).
- **Communication between modules**, only in the directions of the context map:
  - **Reads** are synchronous, in-process queries through the upstream module's `Contracts`.
  - **Writes to another module's data** are asynchronous integration commands and events, sent through a **transactional outbox** and **Azure Service Bus** (ADR-0004). Each module commits only its own schema in a transaction. There are no transactions across modules.
- **One database** (ADR-0005 in `platform`), with **one SQL schema per module** that owns data (`budgeting`, `forecasting`, `ledger`, `investments`, `access`, `integrations`). There are no foreign keys across schemas; references across modules are ids from the shared kernel. Reporting owns no schema and reads through contracts.
- **Architecture tests** enforce that:
  - Domain depends only on SharedKernel;
  - Application doesn't depend on Infrastructure;
  - a module references another module only through its `Contracts`, and only along an allowed edge of the context map;
  - SharedKernel depends on no module.

## Alternatives Considered

### Alternative 1: One layered Domain/Application/Infrastructure set (the spec's §9 draft)
- **Pros**: fewer projects.
- **Cons**: the context boundaries would exist only on paper. Nothing would stop Budgeting reaching into Ledger's internals.
- **Why not**: stage 4 exists to make the boundaries enforceable, and the portfolio already has the modular pattern.

### Alternative 2: Synchronous writes across modules in one shared transaction
- **Pros**: atomic and immediate, with no broker.
- **Cons**: modules coupled at runtime and in their transactions.
- **Why not**: superseded by ADR-0004 (the owner's decision, 2026-12-06): writes go through an outbox and Service Bus.

### Alternative 3: Separate services per context
- **Why not**: same reasons as Tempo ADR-0002: more container apps, images and cold starts for one user.

## Consequences

### Positive
- The bounded contexts are visible in the solution and enforced by the build.
- Patterns, tests and CI carry over from Tempo and TaskHive.
- Every transaction stays within one module's schema, so modules can later be split out (ADR-0004).

### Negative
- About 28 projects (7 modules × 4) plus building blocks and hosts.
- Cross-module effects are eventually consistent (ADR-0004).

### Risks
- **Contracts drifting into a shared domain model**: keep contracts as DTOs and ids, never domain entities. Architecture tests check that Contracts reference only SharedKernel.
- **Schema-per-module with EF Core migrations**: each module has its own migrations history table in its schema, and the Migrations host applies them in dependency order (Access, Integrations, Ledger, Investments, Budgeting, Forecasting).
