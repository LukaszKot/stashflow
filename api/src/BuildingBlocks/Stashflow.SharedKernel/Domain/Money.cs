namespace Stashflow.SharedKernel.Domain;

// Arithmetic and comparisons need the same currency on both sides; mixing
// currencies is a bug, so it throws. Nothing rounds here (spec §7.3).
public sealed record Money(decimal Amount, Currency Currency)
{
    public static Money Zero(Currency currency) => throw new NotImplementedException();

    public static Money operator +(Money left, Money right) => throw new NotImplementedException();

    public static Money operator -(Money left, Money right) => throw new NotImplementedException();

    public static Money operator -(Money money) => throw new NotImplementedException();

    public static bool operator <(Money left, Money right) => throw new NotImplementedException();

    public static bool operator >(Money left, Money right) => throw new NotImplementedException();

    public static bool operator <=(Money left, Money right) => throw new NotImplementedException();

    public static bool operator >=(Money left, Money right) => throw new NotImplementedException();
}
