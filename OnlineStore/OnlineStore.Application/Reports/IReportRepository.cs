using OnlineStore.Application.Reports.Dtos;

namespace OnlineStore.Application.Reports;

public interface IReportRepository
{
    Task<IReadOnlyList<TopCustomerDto>> GetTopCustomersAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        int top,
        CancellationToken ct);
}
