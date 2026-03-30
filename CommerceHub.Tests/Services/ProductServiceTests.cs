using CommerceHub.API.DTOs;
using CommerceHub.API.Models;
using CommerceHub.API.Repositories;
using CommerceHub.API.Services;
using FluentAssertions;
using Moq;

namespace CommerceHub.Tests.Services;

[TestFixture]
public class ProductServiceTests
{
    private const string TestId = "64ab1234567890abcdef1234";

    private Mock<IProductRepository> _productRepoMock = null!;
    private ProductService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _productRepoMock = new Mock<IProductRepository>();
        _sut = new ProductService(_productRepoMock.Object);
    }

    [Test]
    public async Task PatchStockAsync_InvalidIdFormat_ThrowsInvalidOperationException()
    {
        Func<Task> act = () => _sut.PatchStockAsync("bad-id", new PatchStockRequest { Adjustment = 5 });

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task PatchStockAsync_ProductNotFound_ThrowsKeyNotFoundException()
    {
        _productRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((Product?)null);

        Func<Task> act = () => _sut.PatchStockAsync(TestId, new PatchStockRequest { Adjustment = 5 });

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Test]
    public async Task PatchStockAsync_NegativeAdjustmentExceedsStock_ThrowsInvalidOperationException()
    {
        var product = new Product
        {
            Id = TestId,
            Name = "Test Product",
            Price = 5m,
            StockQuantity = 3
        };

        _productRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(product);

        Func<Task> act = () => _sut.PatchStockAsync(TestId, new PatchStockRequest { Adjustment = -10 });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*negative*");
    }

    [Test]
    public async Task PatchStockAsync_ValidPositiveAdjustment_ReturnsTrue()
    {
        var product = new Product
        {
            Id = TestId,
            Name = "Test Product",
            Price = 5m,
            StockQuantity = 5
        };

        _productRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(product);

        _productRepoMock
            .Setup(r => r.AdjustStockAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync(true);

        var result = await _sut.PatchStockAsync(TestId, new PatchStockRequest { Adjustment = 10 });

        result.Should().BeTrue();
    }

    [Test]
    public async Task PatchStockAsync_AdjustStockReturnsFalse_ThrowsInvalidOperationException()
    {
        var product = new Product
        {
            Id = TestId,
            Name = "Test Product",
            Price = 5m,
            StockQuantity = 10
        };

        _productRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(product);

        _productRepoMock
            .Setup(r => r.AdjustStockAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync(false);

        Func<Task> act = () => _sut.PatchStockAsync(TestId, new PatchStockRequest { Adjustment = 5 });

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
