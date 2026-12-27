using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace SkillSnap.Api.Caching;

public sealed class PortfolioCacheService
{
    public const string CacheStateItemKey = "SkillSnap.CacheState";

    private readonly IMemoryCache _cache;
    private readonly TimeSpan _duration;
    private long _generation;

    public PortfolioCacheService(IMemoryCache cache, IOptions<PortfolioCacheOptions> options)
    {
        _cache = cache;
        int seconds = options.Value.PortfolioSeconds <= 0 ? 30 : options.Value.PortfolioSeconds;
        _duration = TimeSpan.FromSeconds(seconds);
    }

    public async Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T?>> factory, HttpContext httpContext)
        where T : class
    {
        string qualifiedKey = Qualify(key);
        if (_cache.TryGetValue(qualifiedKey, out T? cached) && cached is not null)
        {
            httpContext.Items[CacheStateItemKey] = "HIT";
            return cached;
        }

        httpContext.Items[CacheStateItemKey] = "MISS";
        T? value = await factory();
        if (value is not null)
        {
            _cache.Set(qualifiedKey, value, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = _duration
            });
        }

        return value;
    }

    public void InvalidatePublicPortfolioData()
    {
        Interlocked.Increment(ref _generation);
    }

    private string Qualify(string key) => $"{Volatile.Read(ref _generation)}:{key}";
}
