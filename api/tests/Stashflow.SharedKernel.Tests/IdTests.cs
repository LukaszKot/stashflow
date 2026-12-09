using Stashflow.SharedKernel.Domain;
using Stashflow.SharedKernel.Domain.ValueObjects;

namespace Stashflow.SharedKernel.Tests;

public class IdTests
{
    [Fact]
    public void Empty_ids_fail()
    {
        Assert.Equal(SharedKernelErrors.EmptyAccountId, AccountId.Create(Guid.Empty).Error);
        Assert.Equal(SharedKernelErrors.EmptyEnvelopeId, EnvelopeId.Create(Guid.Empty).Error);
        Assert.Equal(SharedKernelErrors.EmptyUserId, UserId.Create(Guid.Empty).Error);
    }

    [Fact]
    public void Ids_are_equal_by_value()
    {
        var value = Guid.NewGuid();

        Assert.Equal(AccountId.Create(value).Value, AccountId.Create(value).Value);
        Assert.Equal(EnvelopeId.Create(value).Value, EnvelopeId.Create(value).Value);
        Assert.Equal(UserId.Create(value).Value, UserId.Create(value).Value);
        Assert.Equal(value, UserId.Create(value).Value.Value);
    }

    [Fact]
    public void New_ids_are_uuid_v7()
    {
        Assert.Equal(7, AccountId.New().Value.Version);
        Assert.Equal(7, EnvelopeId.New().Value.Version);
        Assert.NotEqual(AccountId.New(), AccountId.New());
    }
}
