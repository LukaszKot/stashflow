using Microsoft.Extensions.Hosting;

// Runs as the caj-stashflow-migrate Container Apps Job, which CI starts before
// each API rollout (ADR-0001). Each module brings its own DbContext with its
// own schema, applied in this order (solution-plan §4.3):
// Access → Integrations → Ledger → Investments → Budgeting → Forecasting.
// No module has a DbContext yet, so there is nothing to apply.
var builder = Host.CreateApplicationBuilder(args);

using var host = builder.Build();
