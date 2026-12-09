using System.Globalization;

using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Domain.ValueObjects;

// One month of money, labelled with the month the income belongs to (spec §3).
public sealed record CycleLabel : IComparable<CycleLabel>
{
    private const string Format = "yyyy-MM";

    private readonly DateOnly _firstDay;

    private CycleLabel(DateOnly firstDay) => _firstDay = firstDay;

    public int Year => _firstDay.Year;

    public int Month => _firstDay.Month;

    public static Result<CycleLabel> Create(string value) =>
        DateOnly.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var firstDay)
            ? new CycleLabel(firstDay)
            : SharedKernelErrors.InvalidCycleLabel;

    public CycleLabel Next() => new(_firstDay.AddMonths(1));

    public CycleLabel Previous() => new(_firstDay.AddMonths(-1));

    public int CompareTo(CycleLabel? other) => other is null ? 1 : _firstDay.CompareTo(other._firstDay);

    public static bool operator <(CycleLabel left, CycleLabel right) => left.CompareTo(right) < 0;

    public static bool operator >(CycleLabel left, CycleLabel right) => left.CompareTo(right) > 0;

    public static bool operator <=(CycleLabel left, CycleLabel right) => left.CompareTo(right) <= 0;

    public static bool operator >=(CycleLabel left, CycleLabel right) => left.CompareTo(right) >= 0;

    public override string ToString() => _firstDay.ToString(Format, CultureInfo.InvariantCulture);
}
