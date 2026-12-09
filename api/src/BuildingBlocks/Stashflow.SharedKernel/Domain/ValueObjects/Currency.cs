using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Domain.ValueObjects;

public sealed record Currency
{
    private Currency(string code) => Code = code;

    public string Code { get; }

    public static Result<Currency> Create(string code) =>
        code is [>= 'A' and <= 'Z', >= 'A' and <= 'Z', >= 'A' and <= 'Z']
            ? new Currency(code)
            : SharedKernelErrors.InvalidCurrency;

    public override string ToString() => Code;
}
