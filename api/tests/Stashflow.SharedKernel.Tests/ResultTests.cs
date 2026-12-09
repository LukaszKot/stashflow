using Stashflow.SharedKernel.Results;

namespace Stashflow.SharedKernel.Tests;

public class ResultTests
{
    private static readonly Error Failure = new("test.failure", "Something failed.");

    [Fact]
    public void A_success_carries_its_value()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void A_failure_carries_its_error()
    {
        Result<int> result = Failure;

        Assert.True(result.IsFailure);
        Assert.Equal(Failure, result.Error);
    }

    [Fact]
    public void Reading_the_value_of_a_failure_is_a_bug()
    {
        Result<int> result = Failure;

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Reading_the_error_of_a_success_is_a_bug() =>
        Assert.Throws<InvalidOperationException>(() => Result.Success().Error);

    [Fact]
    public void A_result_without_a_value_succeeds_or_fails()
    {
        Assert.True(Result.Success().IsSuccess);
        Assert.Equal(Failure, Result.Failure(Failure).Error);
    }
}
