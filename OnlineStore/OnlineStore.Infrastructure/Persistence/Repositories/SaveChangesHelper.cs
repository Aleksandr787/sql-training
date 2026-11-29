using Microsoft.EntityFrameworkCore;
using Npgsql;
using OnlineStore.Application.Common;

namespace OnlineStore.Infrastructure.Persistence.Repositories;

internal static class SaveChangesHelper
{
    public static async Task SaveAsync(AppDbContext context, CancellationToken ct)
    {
        try
        {
            await context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ResourceConflictException("The record was changed or removed by another request.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg &&
            (pg.SqlState == PostgresErrorCodes.ForeignKeyViolation ||
             pg.SqlState == PostgresErrorCodes.UniqueViolation))
        {
            throw new ResourceConflictException("The operation conflicts with existing database records.");
        }
    }
}
