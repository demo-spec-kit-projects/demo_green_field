using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Integration.Fixtures;

public sealed class TestDatabaseFixture : IAsyncLifetime
{
    public AppDbContext? Db { get; private set; }

    public async Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Default");
        if (string.IsNullOrWhiteSpace(connection)) return;
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options;
        Db = new AppDbContext(options, new TenantScopeContext());
        await Db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (Db is not null) await Db.DisposeAsync();
    }
}
