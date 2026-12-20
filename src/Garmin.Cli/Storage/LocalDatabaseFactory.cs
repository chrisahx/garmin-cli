using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Garmin.Cli.Storage;

/// <summary>
/// Design-time factory so <c>dotnet ef</c> can build the model and author compiled-in migrations
/// without running the application. The connection string is irrelevant for migration authoring.
/// </summary>
internal sealed class LocalDatabaseFactory : IDesignTimeDbContextFactory<LocalDatabase>
{
    public LocalDatabase CreateDbContext(string[] args)
    {
        DbContextOptions<LocalDatabase> options = new DbContextOptionsBuilder<LocalDatabase>()
            .UseSqlite("Data Source=design-time.db")
            .Options;
        return new LocalDatabase(options);
    }
}
