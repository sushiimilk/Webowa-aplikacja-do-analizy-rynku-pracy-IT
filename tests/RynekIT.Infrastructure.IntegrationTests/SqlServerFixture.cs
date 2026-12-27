using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RynekIT.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace RynekIT.Infrastructure.IntegrationTests;

/// <summary>
/// Jeden kontener z SQL Serverem na wszystkie testy, z baza zalozona migracjami.
/// Nie ma nic wspolnego z lokalna baza z docker-compose: ma wlasny port i znika po testach.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    // ta sama wersja co w docker-compose.yml
    private readonly MsSqlContainer _container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU27-GDR2-ubuntu-22.04").Build();

    private string _connectionString = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        _connectionString = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = "RynekIT_Tests",
        }.ConnectionString;

        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_connectionString).Options);
}

[CollectionDefinition(Name)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SQL Server";
}
