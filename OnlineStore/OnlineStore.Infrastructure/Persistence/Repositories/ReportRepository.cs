using Dapper;
using Npgsql;
using OnlineStore.Application.Reports;
using OnlineStore.Application.Reports.Dtos;

namespace OnlineStore.Infrastructure.Persistence.Repositories;

public sealed class ReportRepository(
    NpgsqlDataSource dataSource) : IReportRepository
{
    public async Task<IReadOnlyList<TopCustomerDto>> GetTopCustomersAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        int top,
        CancellationToken ct)
    {
        const string sql = """
            SELECT
                c.id AS "CustomerId",
                c.first_name AS "FirstName",
                c.last_name AS "LastName",
                SUM(oi.quantity * oi.unit_price) AS "TotalRevenue"
            FROM customers AS c
            INNER JOIN orders AS o ON o.customer_id = c.id
            INNER JOIN order_items AS oi ON oi.order_id = o.id
            WHERE o.created_at >= @From
              AND o.created_at < @To
            GROUP BY c.id
            ORDER BY "TotalRevenue" DESC, c.id
            LIMIT @Top;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);

        var command = new CommandDefinition(
            sql,
            new
            {
                From = from,
                To = to,
                Top = top
            },
            cancellationToken: ct
        );

        var result = await connection.QueryAsync<TopCustomerDto>(command);

        return result.ToList();
    }
}
