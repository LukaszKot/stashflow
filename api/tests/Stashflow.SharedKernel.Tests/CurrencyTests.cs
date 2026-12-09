using Stashflow.SharedKernel.Domain;
using Stashflow.SharedKernel.Domain.ValueObjects;

namespace Stashflow.SharedKernel.Tests;

public class CurrencyTests
{
    [Fact]
    public void A_three_letter_code_is_a_currency() =>
        Assert.Equal("PLN", Currency.Create("PLN").Value.Code);

    [Theory]
    [InlineData("")]
    [InlineData("pln")]
    [InlineData("PL")]
    [InlineData("PLNX")]
    [InlineData(" PLN")]
    [InlineData("P1N")]
    public void Anything_else_fails(string code) =>
        Assert.Equal(SharedKernelErrors.InvalidCurrency, Currency.Create(code).Error);

    [Fact]
    public void Currencies_are_equal_by_code() =>
        Assert.Equal(Currency.Create("EUR").Value, Currency.Create("EUR").Value);
}
