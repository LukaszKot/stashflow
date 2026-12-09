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
    public static IEnumerable<string> Violations(IEnumerable<ProjectReference> references) =>
        references
            .Select(reference => Check(reference) is { } rule ? $"{reference.From} -> {reference.To}: {rule}" : null)
            .OfType<string>();

    private static string? Check(ProjectReference reference)
    {
        if (reference.From == SharedKernel)
        {
            return "SharedKernel depends on no module.";
        }

        // Hosts compose the modules; there are no rules for them.
        if (ModuleProject.Parse(reference.From) is not { } from || reference.To == SharedKernel)
        {
            return null;
        }

        if (from.Layer is "Domain" or "Contracts")
        {
            return $"{from.Layer} depends only on SharedKernel.";
        }

        if (ModuleProject.Parse(reference.To) is not { } to)
        {
            return null;
        }

        if (to.Module == from.Module)
        {
            return from.Layer == "Application" && to.Layer == "Infrastructure"
                ? "Application doesn't depend on Infrastructure."
                : null;
        }

        if (to.Layer != "Contracts")
        {
            return "Another module is reachable only through its Contracts.";
        }

        return AllowedUpstreams[from.Module].Contains(to.Module)
            ? null
            : $"{to.Module} isn't upstream of {from.Module} in the context map.";
    }

    private sealed record ModuleProject(string Module, string Layer)
    {
        public static ModuleProject? Parse(string projectName) =>
            projectName.Split('.') is ["Stashflow", var module, var layer]
                && AllowedUpstreams.ContainsKey(module)
                && Layers.Contains(layer)
                ? new ModuleProject(module, layer)
                : null;
    }
}
