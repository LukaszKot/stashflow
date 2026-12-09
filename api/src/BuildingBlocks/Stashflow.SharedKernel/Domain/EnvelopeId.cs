using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Domain;

public sealed record EnvelopeId
{
    private EnvelopeId(Guid value) => Value = value;

    public Guid Value { get; }

    public static Result<EnvelopeId> Create(Guid value) => throw new NotImplementedException();

    public static EnvelopeId New() => throw new NotImplementedException();

    public override string ToString() => Value.ToString();
}
