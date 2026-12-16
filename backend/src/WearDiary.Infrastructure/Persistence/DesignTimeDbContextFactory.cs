using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WearDiary.Infrastructure.Persistence;

/// <summary>
/// Enables EF Core CLI tooling (dotnet ef migrations) without hardcoding secrets.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<WearDiaryDbContext>
{
    public WearDiaryDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings__DefaultConnection environment variable must be set for design-time migrations.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<WearDiaryDbContext>();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "public"));

        return new WearDiaryDbContext(optionsBuilder.Options);
    }
}
