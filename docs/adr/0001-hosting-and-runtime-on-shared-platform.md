# ADR-0001: Hosting and runtime on the shared portfolio platform

**Date**: 2026-12-03
**Status**: accepted
**Deciders**: Łukasz Kot (with Claude Code)
**Jira**: —

## Context

Stashflow has a .NET REST API used by a React web client and a limited SwiftUI iOS app (design spec §8). It has one real user today, and it's used in bursts: budgeting once a month (with transfers settling over the following days), plus occasional expense entries and report views. It should cost close to nothing while idle.

`platform` already provides:

- the shared Entra External ID tenant (platform ADR-0002);
- one shared Container Apps environment (platform ADR-0004);
- one shared Azure SQL logical server with a free-tier database per app (platform ADR-0005);
- per-app onboarding: resource group, Terraform state and CI identity (platform ADR-0007).

Unlike Meal Math, Stashflow has no reminders in v1. Its external data comes from:

- FX rates (NBP);
- after the MVP: bank balances (Enable Banking, PSD2), IBKR positions (Flex Web Service) and crypto prices (CoinGecko).

All of it is only needed during budgeting or when viewing reports.

## Decision

- **`stashflow-api`** runs as a container app in the shared environment, with `minReplicas = 0`.
  - REST only, JWT bearer only, and CORS restricted to the Static Web App's origin.
  - Connects to its free-tier database with its managed identity.
  - Data Protection keys aren't persisted: the API uses bearer tokens only, so nothing depends on them. Platform ADR-0004 leaves this to each .NET app. Revisit it if a feature starts using Data Protection, such as cookies or antiforgery (PA-413).
- **`stashflow-migrations`** is a manually triggered Container Apps Job with its own image, `stashflow-migrations`. CI starts it and waits for it to succeed before rolling out a new API revision, so migrations run inside Azure as platform ADR-0005 requires.
- **No scheduled jobs in v1.**
  - FX rates, prices, broker positions and bank balances are fetched **on demand**, when budgeting, a report or the forecast needs data that isn't cached yet. They're then stored (`FxRate`, `PriceQuote`, `Holding`, `BalanceSnapshot` as a prefill).
  - The database wakes only when the owner uses the app.
- **Key Vault** holds the integration credentials (IBKR Flex token, Enable Banking private key, CoinGecko key), read with the API's managed identity. It's created when the first integration lands.
- **Web**: React + Vite on Static Web Apps (Free), using MSAL.js.
- **iOS**: SwiftUI with MSAL. Online only, with a read-only cache of balances.
- **Images** are pushed to GHCR. Terraform runs only through CI, with app onboarding done through `platform` bootstrap (platform ADR-0007).

## Alternatives Considered

### Alternative 1: A scheduled job that pulls FX rates and prices daily
- **Pros**: data is always warm, and reports never wait on an external call.
- **Cons**: wakes the database every day for a monthly-use app. Uses the free vCore allowance for nothing. Adds another job to run and monitor.
- **Why not**: on-demand fetching with a cache gives the same results for a monthly workflow.

### Alternative 2: Azure Functions (the email-triage pattern)
- **Pros**: cheapest at low traffic.
- **Cons**: doesn't match the portfolio's container platform. Splits the hosting patterns.
- **Why not**: Tempo and Meal Math already set the container app pattern on the shared environment.

## Consequences

### Positive
- Costs nothing in compute while idle. Database usage stays far inside the free allowance.
- Same deployment shape as Tempo and Meal Math, so CI and Terraform can be reused.

### Negative
- Cold start (container plus database resume) on the first request after idle. That's acceptable for a monthly workflow, but noticeable on iOS quick expense entry.
- The first report over a long date range may need several NBP calls. Mitigated with NBP's date-range endpoint (one call per currency per range).

### Risks
- **NBP or price-source outage** during budgeting: fall back to the last cached rate, mark it as stale in the UI, and let the user enter a rate by hand.
- **Bank consent or Flex token expiry**: the connection is marked expired, the UI warns ahead of time, and entry falls back to manual. Sync is never on the critical path of budgeting.
