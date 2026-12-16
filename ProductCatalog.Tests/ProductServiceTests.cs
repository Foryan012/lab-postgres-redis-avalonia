using Moq;
using ProductCatalog.Models;
using ProductCatalog.Services;
using System.Text.Json.Nodes;
using Xunit;

namespace ProductCatalog.Tests;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _repository = new();
    private readonly Mock<IRedisCacheService> _cache = new();
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _service = new ProductService(_repository.Object, _cache.Object);
    }

    [Fact]
    public async Task GetProductsAsync_CacheHit_ReturnsCachedItemsWithoutRepositoryCall()
    {
        var category = "Электроника";
        var cached = new List<Product>
        {
            new()
            {
                Id = 1,
                Name = "Ноутбук",
                Category = category,
                Price = 89990m,
                Attributes = new JsonObject { ["ram_gb"] = 16 }
            }
        };
        _cache.Setup(c => c.GetVersionAsync()).ReturnsAsync(3);
        _cache.Setup(c => c.GetAsync<List<Product>>("lab:products:v3:category:Электроника"))
              .ReturnsAsync(cached);

        var (items, fromCache) = await _service.GetProductsAsync(category);

        Assert.True(fromCache);
        Assert.Single(items);
        Assert.Equal("Ноутбук", items[0].Name);
        _repository.Verify(
            r => r.GetByCategoryAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetProductsAsync_CacheMiss_LoadsFromRepositoryAndStoresInCache()
    {
        var category = "Одежда";
        var dbItems = new List<Product>
        {
            new() { Id = 2, Name = "Кроссовки", Category = category, Price = 6490m }
        };
        _cache.Setup(c => c.GetVersionAsync()).ReturnsAsync(0);
        _cache.Setup(c => c.GetAsync<List<Product>>(It.IsAny<string>()))
              .ReturnsAsync((List<Product>?)null);
        _cache.Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<List<Product>>(), It.IsAny<TimeSpan?>()))
              .Returns(Task.CompletedTask);
        _repository.Setup(r => r.GetByCategoryAsync(category, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(dbItems);

        var (items, fromCache) = await _service.GetProductsAsync(category);

        Assert.False(fromCache);
        Assert.Single(items);
        Assert.Equal("Кроссовки", items[0].Name);
        _cache.Verify(
            c => c.SetAsync("lab:products:v0:category:Одежда", It.IsAny<List<Product>>(), It.IsAny<TimeSpan?>()),
            Times.Once);
    }

    [Fact]
    public async Task AddAsync_InsertsProductAndInvalidatesCacheVersion()
    {
        var attributes = new JsonObject { ["color"] = "чёрный" };
        _repository.Setup(r => r.InsertAsync("Футболка", "Одежда", 1990m, attributes, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(10);

        await _service.AddAsync("Футболка", "Одежда", 1990m, attributes);

        _repository.Verify(
            r => r.InsertAsync("Футболка", "Одежда", 1990m, attributes, It.IsAny<CancellationToken>()),
            Times.Once);
        _cache.Verify(c => c.BumpVersionAsync(), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DeletesProductAndInvalidatesCacheVersion()
    {
        await _service.DeleteAsync(42);

        _repository.Verify(r => r.DeleteAsync(42, It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.BumpVersionAsync(), Times.Once);
    }
}
