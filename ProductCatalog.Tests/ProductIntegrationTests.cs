using Npgsql;
using ProductCatalog.Services;
using System.Text.Json.Nodes;
using Xunit;

namespace ProductCatalog.Tests;

public sealed class ProductIntegrationTests : IClassFixture<InfrastructureFixture>, IDisposable
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly RedisCacheService _cache;
    private readonly ProductService _service;

    public ProductIntegrationTests(InfrastructureFixture infra)
    {
        _dataSource = new NpgsqlDataSourceBuilder(infra.PostgresConnectionString).Build();
        _cache = new RedisCacheService(infra.RedisConnectionString);
        _service = new ProductService(new ProductRepository(_dataSource), _cache);
        _cache.BumpVersionAsync().GetAwaiter().GetResult();
    }

    [Fact]
    public async Task GetProductsAsync_FirstCallLoadsFromDatabase_SecondCallComesFromCache()
    {
        var (first, firstFromCache) = await _service.GetProductsAsync("Электроника");
        var (second, secondFromCache) = await _service.GetProductsAsync("Электроника");

        Assert.False(firstFromCache);
        Assert.True(secondFromCache);
        Assert.Equal(first.Count, second.Count);
        Assert.Contains(first, p => p.Name == "Ноутбук ProBook 15");
    }

    [Fact]
    public async Task AddProduct_WithDynamicJsonAttributes_IsFoundByAttributeAndInvalidatesCache()
    {
        var attributes = new JsonObject
        {
            ["screen"] = "6.5",
            ["ram_gb"] = 8,
            ["nfc"] = true
        };

        await _service.AddAsync("Смартфон X", "Электроника", 45990m, attributes);

        var found = await _service.FindByAttributeAsync("ram_gb", "8");
        var smartphone = Assert.Single(found, p => p.Name == "Смартфон X");
        Assert.Equal(45990m, smartphone.Price);
        Assert.True(smartphone.Attributes["nfc"]!.GetValue<bool>());

        var (items, fromCache) = await _service.GetProductsAsync("Электроника");
        Assert.False(fromCache);
        Assert.Contains(items, p => p.Name == "Смартфон X");
    }

    public void Dispose()
    {
        _cache.Dispose();
        _dataSource.Dispose();
    }
}
