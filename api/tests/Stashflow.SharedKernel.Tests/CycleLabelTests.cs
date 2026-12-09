using Stashflow.SharedKernel.Domain;
using Stashflow.SharedKernel.Domain.ValueObjects;

namespace Stashflow.SharedKernel.Tests;

public class CycleLabelTests
{
    [Fact]
    public void A_month_is_a_cycle_label()
    {
        var label = Label("2026-03");

        Assert.Equal(2026, label.Year);
        Assert.Equal(3, label.Month);
        Assert.Equal("2026-03", label.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("2026-13")]
    [InlineData("2026-00")]
    [InlineData("2026-3")]
    [InlineData("26-03")]
    [InlineData("2026-03-01")]
    [InlineData("March 2026")]
    public void Anything_else_fails(string value) =>
        Assert.Equal(SharedKernelErrors.InvalidCycleLabel, CycleLabel.Create(value).Error);

    [Theory]
    [InlineData("2026-03", "2026-04")]
    [InlineData("2026-12", "2027-01")]
    public void Next_is_the_following_month(string label, string next)
    {
        Assert.Equal(Label(next), Label(label).Next());
        Assert.Equal(Label(label), Label(next).Previous());
    }

    [Fact]
    public void Labels_are_ordered_by_month()
    {
        Assert.True(Label("2026-03") < Label("2026-04"));
        Assert.True(Label("2026-12") < Label("2027-01"));
        Assert.True(Label("2027-01") > Label("2026-12"));
        Assert.True(Label("2026-03") <= Label("2026-03"));
        Assert.True(Label("2026-03") >= Label("2026-03"));
    }

    [Fact]
    public void Labels_are_equal_by_month() =>
        Assert.Equal(Label("2026-03"), Label("2026-03"));

    private static CycleLabel Label(string value) => CycleLabel.Create(value).Value;
}
