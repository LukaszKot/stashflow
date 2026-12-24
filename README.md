# Stashflow

Stashflow models personal (and sole-trader) money as a graph of accounts, envelopes and money flows. Each monthly cycle starts with budgeting: you enter balances, Stashflow applies your flow rules to the whole graph, you review and approve the plan, and it gives you a short, batched list of bank transfers. On top of that ledger it adds reports (Sankey cash flow, net worth, envelopes) and a forecast.

## Design

- [Design spec](docs/design-spec.md)
- [Architecture decision records](docs/adr/README.md)
- [Solution plan](docs/design/solution/solution-plan.md)
- [Test scenarios](docs/design/solution/test-scenarios.md)
- [Context map](docs/design/contexts/context-map.md)

## Build and test

The API is a .NET 11 modular monolith in [`api/`](api) (layout in [ADR-0003](docs/adr/0003-modular-monolith-per-bounded-context.md)). The tests need Docker: they start SQL Server and the Azure Service Bus emulator with Testcontainers.

```sh
cd api
dotnet build
dotnet test
dotnet format --verify-no-changes
```

## Infrastructure

Terraform in [`infra/main/`](infra/main), applied only by GitHub Actions. See [infra/README.md](infra/README.md).

## License

[MIT](LICENSE)
