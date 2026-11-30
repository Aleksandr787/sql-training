using System.Text.Json;
using Microsoft.Extensions.Logging;
using OnlineStore.Application.Common.Caching;
using StackExchange.Redis;

namespace OnlineStore.Infrastructure.Caching;

public sealed class RedisCacheService(
    IConnectionMultiplexer connection,
    ILogger<RedisCacheService> logger) : ICacheService
{
    private readonly IDatabase database = connection.GetDatabase();

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default) where T : class
    {
        ct.ThrowIfCancellationRequested();

        try
        {
            var value = await database.StringGetAsync(key).WaitAsync(ct);
            if (value.IsNull)
            {
                return null;
            }

            return JsonSerializer.Deserialize<T>(value.ToString());
        }
        catch (RedisException ex)
        {
            logger.LogWarning(ex, "Failed to read cache key {Key}", key);
            return null;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan expiration,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var json = JsonSerializer.Serialize(value);

        try
        {
            await database.StringSetAsync(key, json, expiration).WaitAsync(ct);
        }
        catch (RedisException ex)
        {
            logger.LogWarning(ex, "Failed to write cache key {Key}", key);
        }
    }

    public async Task<IReadOnlyList<string>> GetKeysAsync(string pattern, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var keys = new List<string>();
        try
        {
            foreach (var endpoint in connection.GetEndPoints())
            {
                var server = connection.GetServer(endpoint);
                if (!server.IsConnected || server.IsReplica)
                {
                    continue;
                }

                await foreach (var key in server
                    .KeysAsync(database: database.Database, pattern: pattern)
                    .WithCancellation(ct))
                {
                    keys.Add(key.ToString());
                }
            }
        }
        catch (RedisException ex)
        {
            logger.LogWarning(ex, "Failed to scan cache keys for pattern {Pattern}", pattern);
        }

        return keys;
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        try
        {
            await database.KeyDeleteAsync(key).WaitAsync(ct);
        }
        catch (RedisException ex)
        {
            logger.LogWarning(ex, "Failed to invalidate cache key {Key}", key);
        }
    }
}
