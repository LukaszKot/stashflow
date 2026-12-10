namespace Stashflow.Architecture.Tests;

public class ModuleBoundaryTests
{
    private static readonly ProjectGraph Graph = ProjectGraph.Load();

    [Fact]
    public void Every_project_is_known_to_the_rules()
    {
        string[] hosts = ["Stashflow.Api", "Stashflow.Migrations"];
        var modules = ModuleRules.AllowedUpstreams.Keys.SelectMany(module => module == "Reporting"
            ? ["Stashflow.Reporting.Application", "Stashflow.Reporting.Infrastructure"]
            : ModuleRules.Layers.Select(layer => $"Stashflow.{module}.{layer}"));

        string[] expected = [ModuleRules.SharedKernel, "Stashflow.Messaging", .. hosts, .. modules];

        Assert.Equal(expected.Order(), Graph.Projects.Order());
    }

    [Fact]
    public void The_solution_follows_the_module_rules() =>
        Assert.Empty(ModuleRules.Violations(Graph.References));

    [Theory]
    [InlineData("Stashflow.Ledger.Application", "Stashflow.Budgeting.Contracts")]
    [InlineData("Stashflow.Access.Infrastructure", "Stashflow.Ledger.Contracts")]
    [InlineData("Stashflow.Budgeting.Application", "Stashflow.Ledger.Domain")]
    [InlineData("Stashflow.Budgeting.Infrastructure", "Stashflow.Ledger.Infrastructure")]
    [InlineData("Stashflow.Ledger.Domain", "Stashflow.Access.Contracts")]
    [InlineData("Stashflow.Ledger.Domain", "Stashflow.Ledger.Application")]
    [InlineData("Stashflow.Ledger.Contracts", "Stashflow.Access.Contracts")]
    [InlineData("Stashflow.Ledger.Contracts", "Stashflow.Ledger.Domain")]
    [InlineData("Stashflow.Ledger.Application", "Stashflow.Ledger.Infrastructure")]
    [InlineData("Stashflow.SharedKernel", "Stashflow.Ledger.Contracts")]
    [InlineData("Stashflow.SharedKernel", "Stashflow.Messaging")]
    [InlineData("Stashflow.Messaging", "Stashflow.Ledger.Contracts")]
    [InlineData("Stashflow.Ledger.Contracts", "Stashflow.Messaging")]
    [InlineData("Stashflow.Ledger.Domain", "Stashflow.Messaging")]
    public void A_forbidden_reference_is_reported(string from, string to) =>
        Assert.Single(ModuleRules.Violations([new ProjectReference(from, to)]));

    [Theory]
    [InlineData("Stashflow.Ledger.Application", "Stashflow.Access.Contracts")]
    [InlineData("Stashflow.Budgeting.Infrastructure", "Stashflow.Investments.Contracts")]
    [InlineData("Stashflow.Forecasting.Application", "Stashflow.Budgeting.Contracts")]
    [InlineData("Stashflow.Reporting.Application", "Stashflow.Forecasting.Contracts")]
    [InlineData("Stashflow.Ledger.Infrastructure", "Stashflow.Ledger.Application")]
    [InlineData("Stashflow.Ledger.Application", "Stashflow.Ledger.Domain")]
    [InlineData("Stashflow.Ledger.Domain", "Stashflow.SharedKernel")]
    [InlineData("Stashflow.Api", "Stashflow.Ledger.Infrastructure")]
    [InlineData("Stashflow.Messaging", "Stashflow.SharedKernel")]
    [InlineData("Stashflow.Ledger.Application", "Stashflow.Messaging")]
    [InlineData("Stashflow.Ledger.Infrastructure", "Stashflow.Messaging")]
    public void An_allowed_reference_passes(string from, string to) =>
        Assert.Empty(ModuleRules.Violations([new ProjectReference(from, to)]));
}
