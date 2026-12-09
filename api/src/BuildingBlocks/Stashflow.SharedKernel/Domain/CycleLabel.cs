using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Domain;

// One month of money, labelled with the month the income belongs to (spec §3).
public sealed record CycleLabel : IComparable<CycleLabel>
{
    private readonly DateOnly _firstDay;

    private CycleLabel(DateOnly firstDay) => _firstDay = firstDay;

    public int Year => _firstDay.Year;

    public int Month => _firstDay.Month;

    public static Result<CycleLabel> Create(string value) => throw new NotImplementedException();

    public CycleLabel Next() => throw new NotImplementedException();

    public CycleLabel Previous() => throw new NotImplementedException();

    public int CompareTo(CycleLabel? other) => throw new NotImplementedException();

    public static bool operator <(CycleLabel left, CycleLabel right) => left.CompareTo(right) < 0;

    public static bool operator >(CycleLabel left, CycleLabel right) => left.CompareTo(right) > 0;

    public static bool operator <=(CycleLabel left, CycleLabel right) => left.CompareTo(right) <= 0;

    public static bool operator >=(CycleLabel left, CycleLabel right) => left.CompareTo(right) >= 0;

    public override string ToString() => throw new NotImplementedException();
}
