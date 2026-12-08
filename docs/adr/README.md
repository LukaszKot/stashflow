# Architecture Decision Records

Nygard format (Title/Status/Context/Decision/Consequences), following `platform`'s `docs/adr/template.md` (copied here as `template.md`). Every ADR is written with `Status: proposed`. Only the user marks one `accepted`, `deprecated`, or `superseded by ADR-NNNN`.

Stashflow builds on `platform`'s ADRs: shared tenant ADR-0002, Container Apps environment ADR-0004, SQL server ADR-0005 and per-app onboarding ADR-0007. Those numbers refer to `platform`, not to this list.

| ADR | Title | Status | Date | Jira |
|-----|-------|--------|------|------|
| [0001](0001-hosting-and-runtime-on-shared-platform.md) | Hosting and runtime on the shared portfolio platform | accepted | 2026-12-03 | — |
| [0002](0002-envelope-ledger-and-shared-plan-engine.md) | Envelope ledger with positions, and one pure plan engine for budgeting and forecast | accepted | 2026-12-03 | — |
| [0003](0003-modular-monolith-per-bounded-context.md) | Modular monolith, one module per bounded context | accepted | 2026-12-06 | — |
| [0004](0004-module-messaging-outbox-service-bus.md) | Cross-module writes through a transactional outbox and Azure Service Bus (Basic) | accepted | 2026-12-06 | — |
