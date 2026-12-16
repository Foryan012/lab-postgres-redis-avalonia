using ProductCatalog.Models;
using System.Text.Json.Nodes;

namespace ProductCatalog.Services;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetByCategoryAsync(string? category, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> FindByAttributeAsync(string key, string value, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> FindByFilterAsync(JsonObject filter, CancellationToken ct = default);
    Task<long> InsertAsync(string name, string category, decimal price, JsonObject attributes, CancellationToken ct = default);
    Task UpdateAttributesAsync(long id, JsonObject attributes, CancellationToken ct = default);
    Task DeleteAsync(long id, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetCategoriesAsync(CancellationToken ct = default);
}
