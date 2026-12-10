using Microsoft.Data.SqlClient;

using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(Stashflow.Messaging.Tests.Infrastructure.SqlServerFixture))]

namespace Stashflow.Messaging.Tests.Infrastructure;

public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU28-GDR1-ubuntu-22.04").Build();

    public string NewDatabase() =>
        new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = $"messaging_{Guid.NewGuid():N}",
        }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
