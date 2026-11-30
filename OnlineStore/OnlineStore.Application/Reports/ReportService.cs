using OnlineStore.Application.Common;
using OnlineStore.Application.Reports.Dtos;

namespace OnlineStore.Application.Reports;

public sealed class ReportService(IReportRepository repository) : IReportService
{
    public async Task<IReadOnlyList<TopCustomerDto>> GetTopCustomersAsync(
        DateOnly from,
        DateOnly to,
        int top,
        bool explain,
        CancellationToken ct)
    {
        if (from > to)
        {
            throw new InvalidRequestException("From date must not be greater than To date.");
        }

        if (to == DateOnly.MaxValue)
        {
            throw new InvalidRequestException("Invalid To date.");
        }

        if (top < 1 || top > 300)
        {
            throw new InvalidRequestException("Top must be between 1 and 300.");
        }

        var fromUtc = new DateTimeOffset(
            from.ToDateTime(TimeOnly.MinValue),
            TimeSpan.Zero);

        var toUtc = new DateTimeOffset(
            to.AddDays(1).ToDateTime(TimeOnly.MinValue),
            TimeSpan.Zero);

        return await repository.GetTopCustomersAsync(fromUtc, toUtc, top, explain, ct);
    }
}
