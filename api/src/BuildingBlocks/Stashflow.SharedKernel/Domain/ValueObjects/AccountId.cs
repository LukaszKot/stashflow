using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Domain.ValueObjects;

public sealed record AccountId
{
    private AccountId(Guid value) => Value = value;

    public Guid Value { get; }

    public static Result<AccountId> Create(Guid value) =>
        value == Guid.Empty ? SharedKernelErrors.EmptyAccountId : new AccountId(value);

    public static AccountId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
