namespace Stashflow.Architecture.Tests;

public static class ModuleRules
{
    public const string SharedKernel = "Stashflow.SharedKernel";

    public const string Messaging = "Stashflow.Messaging";

    public static readonly string[] Layers = ["Domain", "Application", "Infrastructure", "Contracts"];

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

        if (reference.From == Messaging)
        {
            return reference.To == SharedKernel ? null : "Messaging depends only on SharedKernel.";
        }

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
