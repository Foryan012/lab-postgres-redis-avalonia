namespace ProductCatalog.Services;

public interface IRedisCacheService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null);
    Task<long> GetVersionAsync();
    Task<long> BumpVersionAsync();
}
