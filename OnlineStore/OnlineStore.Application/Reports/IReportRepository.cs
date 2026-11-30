using OnlineStore.Application.Reports.Dtos;

namespace OnlineStore.Application.Reports;

public interface IReportRepository
{
    Task<IReadOnlyList<TopCustomerDto>> GetTopCustomersAsync(
        DateOnly from,
        DateOnly to,
        int top,
        bool explain,
        CancellationToken ct);
}
