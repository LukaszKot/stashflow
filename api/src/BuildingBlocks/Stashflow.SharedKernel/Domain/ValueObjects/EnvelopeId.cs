using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Domain.ValueObjects;

public sealed record EnvelopeId
{
    private EnvelopeId(Guid value) => Value = value;

    public Guid Value { get; }

    public static Result<EnvelopeId> Create(Guid value) =>
        value == Guid.Empty ? SharedKernelErrors.EmptyEnvelopeId : new EnvelopeId(value);

    public static EnvelopeId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
