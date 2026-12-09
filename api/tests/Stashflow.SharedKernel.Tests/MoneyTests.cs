using Stashflow.SharedKernel.Domain.ValueObjects;

namespace Stashflow.SharedKernel.Tests;

public class MoneyTests
{
    private static readonly Currency Pln = Currency.Create("PLN").Value;
    private static readonly Currency Eur = Currency.Create("EUR").Value;

    public static TheoryData<string> Operators => new("+", "-", "<", ">", "<=", ">=");

    [Theory]
    [MemberData(nameof(Operators))]
    public void Mixing_currencies_throws(string op) =>
        Assert.Throws<InvalidOperationException>(() => Apply(op, new Money(10m, Pln), new Money(10m, Eur)));

    [Fact]
    public void Adding_keeps_the_currency() =>
        Assert.Equal(new Money(12.75m, Pln), new Money(10.50m, Pln) + new Money(2.25m, Pln));

    [Fact]
    public void Subtracting_can_go_below_zero() =>
        Assert.Equal(new Money(-800m, Pln), new Money(200m, Pln) - new Money(1000m, Pln));

    [Fact]
    public void Negating_flips_the_sign() =>
        Assert.Equal(new Money(-5.25m, Eur), -new Money(5.25m, Eur));

    [Fact]
    public void Amounts_in_the_same_currency_compare()
    {
        var less = new Money(9.99m, Pln);
        var more = new Money(10m, Pln);

        Assert.True(less < more);
        Assert.True(more > less);
        Assert.True(less <= new Money(9.99m, Pln));
        Assert.True(more >= new Money(10m, Pln));
        Assert.False(more < less);
    }

    [Fact]
    public void Zero_is_zero_in_the_given_currency() =>
        Assert.Equal(new Money(0m, Eur), Money.Zero(Eur));

    [Fact]
    public void Money_is_equal_by_value_regardless_of_scale() =>
        Assert.Equal(new Money(10m, Pln), new Money(10.00m, Pln));

    [Fact]
    public void Nothing_is_rounded() =>
        Assert.Equal(0.0001m, (new Money(0.00005m, Pln) + new Money(0.00005m, Pln)).Amount);

    private static object Apply(string op, Money left, Money right) => op switch
    {
        "+" => left + right,
        "-" => left - right,
        "<" => left < right,
        ">" => left > right,
        "<=" => left <= right,
        ">=" => left >= right,
        _ => throw new ArgumentOutOfRangeException(nameof(op), op, null),
    };
}
