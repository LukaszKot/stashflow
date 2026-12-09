using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Domain;

public sealed record AccountId
{
    private AccountId(Guid value) => Value = value;

    public Guid Value { get; }

    public static Result<AccountId> Create(Guid value) => throw new NotImplementedException();

    public static AccountId New() => throw new NotImplementedException();

    public override string ToString() => Value.ToString();
}
