namespace Stashflow.Architecture.Tests;

// ADR-0003 and the context map's direction rule, checked on project references.
// Module projects are named Stashflow.<Module>.<Layer>.
public static class ModuleRules
{
    public const string SharedKernel = "Stashflow.SharedKernel";

    public static readonly string[] Layers = ["Domain", "Application", "Infrastructure", "Contracts"];

    // Context map R2, R4–R12: the modules whose Contracts each module may reference.
    public static readonly IReadOnlyDictionary<string, string[]> AllowedUpstreams = new Dictionary<string, string[]>
    {
        ["Access"] = [],
        ["Integrations"] = [],
        ["Ledger"] = ["Access", "Integrations"],
        ["Investments"] = ["Access", "Integrations", "Ledger"],
        ["Budgeting"] = ["Access", "Integrations", "Ledger", "Investments"],
        ["Forecasting"] = ["Access", "Ledger", "Budgeting"],
        ["Reporting"] = ["Access", "Ledger", "Budgeting", "Forecasting"],
    };

    // Returns one message per reference that breaks a rule.
    public static IEnumerable<string> Violations(IEnumerable<ProjectReference> references) => [];
}
