using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Domain.ValueObjects;

// The Entra External ID object id (oid) of the signed-in user.
public sealed record UserId
{
    private UserId(Guid value) => Value = value;

    public Guid Value { get; }

    public static Result<UserId> Create(Guid value) =>
        value == Guid.Empty ? SharedKernelErrors.EmptyUserId : new UserId(value);

    public override string ToString() => Value.ToString();
}
