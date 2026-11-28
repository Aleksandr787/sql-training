using Microsoft.EntityFrameworkCore;

namespace OnlineStore.Infrastructure.Persistence.Seeding;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        AppDbContext context,
        CancellationToken cancellationToken = default)
    {
        if (await context.Customers.AnyAsync(cancellationToken))
        {
            return;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "Persistence", "Seeding", "seed.sql");
        var sql = await File.ReadAllTextAsync(path, cancellationToken);
        
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}