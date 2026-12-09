using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Domain;

public static class SharedKernelErrors
{
    public static readonly Error EmptyAccountId = new("account.empty", "An account id can't be empty.");

    public static readonly Error EmptyEnvelopeId = new("envelope.empty", "An envelope id can't be empty.");

    public static readonly Error EmptyUserId = new("user.empty", "A user id can't be empty.");

    public static readonly Error InvalidCurrency =
        new("currency.invalid", "A currency must be a three-letter ISO 4217 code, e.g. PLN.");

    public static readonly Error InvalidCycleLabel =
        new("cycle_label.invalid", "A cycle label must be a month in the form yyyy-MM, e.g. 2026-03.");
}
