using Microsoft.Extensions.Logging;
using OnlineStore.Application.Common.Caching;
using OnlineStore.Application.Reports;
using OnlineStore.Application.Reports.Dtos;

namespace OnlineStore.Infrastructure.Persistence.Repositories;

public sealed class CachedReportRepository(
    IReportRepository inner,
    ICacheService cache,
    ILogger<CachedReportRepository> logger) : IReportRepository
{
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(5);

    public async Task<IReadOnlyList<TopCustomerDto>> GetTopCustomersAsync(
        DateOnly from,
        DateOnly to,
        int top,
        bool explain,
        CancellationToken ct)
    {
        if (explain)
        {
            return await inner.GetTopCustomersAsync(from, to, top, explain, ct);
        }

        var cacheKey = FormattableString.Invariant($"report:top-customers:{from:yyyy-MM-dd}:{to:yyyy-MM-dd}:{top}");

        var cached = await cache.GetAsync<List<TopCustomerDto>>(cacheKey, ct);
        if (cached is not null)
        {
            logger.LogInformation("Cache HIT: {Key}", cacheKey);
            return cached;
        }

        logger.LogInformation("Cache MISS: {Key}", cacheKey);

        var result = await inner.GetTopCustomersAsync(from, to, top, explain, ct);
        await cache.SetAsync(cacheKey, result, CacheExpiration, ct);

        return result;
    }
}
