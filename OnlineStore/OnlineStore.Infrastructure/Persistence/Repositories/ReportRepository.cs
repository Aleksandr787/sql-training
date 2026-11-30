using Dapper;
using Microsoft.Extensions.Logging;
using Npgsql;
using OnlineStore.Application.Reports;
using OnlineStore.Application.Reports.Dtos;

namespace OnlineStore.Infrastructure.Persistence.Repositories;

public sealed class ReportRepository(
    NpgsqlDataSource dataSource,
    ILogger<ReportRepository> logger) : IReportRepository
{
    public async Task<IReadOnlyList<TopCustomerDto>> GetTopCustomersAsync(
        DateOnly from,
        DateOnly to,
        int top,
        bool explain,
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
              AND o.created_at < @ToExclusive
            GROUP BY c.id
            ORDER BY "TotalRevenue" DESC, c.id
            LIMIT @Top;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);

        var parameters = new
        {
            From = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            ToExclusive = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            Top = top
        };

        if (explain)
        {
            var explainCommand = new CommandDefinition(
                "EXPLAIN (ANALYZE, BUFFERS) " + sql,
                parameters,
                cancellationToken: ct);

            var plan = await connection.QueryAsync<string>(explainCommand);
            logger.LogInformation(
                "Top Customers execution plan:{NewLine}{ExecutionPlan}",
                Environment.NewLine,
                string.Join(Environment.NewLine, plan));
        }

        var command = new CommandDefinition(
            sql,
            parameters,
            cancellationToken: ct);

        var result = await connection.QueryAsync<TopCustomerDto>(command);

        return result.ToList();
    }
}
