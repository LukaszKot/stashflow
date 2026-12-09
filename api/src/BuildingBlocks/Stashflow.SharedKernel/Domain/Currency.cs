using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Domain;

public sealed record Currency
{
    private Currency(string code) => Code = code;

    public string Code { get; }

    public static Result<Currency> Create(string code) => throw new NotImplementedException();

    public override string ToString() => Code;
}
