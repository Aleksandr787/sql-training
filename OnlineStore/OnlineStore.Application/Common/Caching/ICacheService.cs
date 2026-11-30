namespace OnlineStore.Application.Common.Caching;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default) where T : class;

    Task SetAsync<T>(
        string key,
        T value,
        TimeSpan expiration,
        CancellationToken ct = default
    );

    Task<IReadOnlyList<string>> GetKeysAsync(string pattern, CancellationToken ct = default);

    Task RemoveAsync(string key, CancellationToken ct = default);
}
