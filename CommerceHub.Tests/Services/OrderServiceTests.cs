using CommerceHub.API.DTOs;
using CommerceHub.API.Events;
using CommerceHub.API.Messaging;
using CommerceHub.API.Models;
using CommerceHub.API.Repositories;
using CommerceHub.API.Services;
using FluentAssertions;
using Moq;

namespace CommerceHub.Tests.Services;

[TestFixture]
public class OrderServiceTests
{
    private const string TestId = "64ab1234567890abcdef1234";

    private Mock<IOrderRepository> _orderRepoMock = null!;
    private Mock<IProductRepository> _productRepoMock = null!;
    private Mock<IMessagePublisher> _publisherMock = null!;
    private OrderService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _orderRepoMock = new Mock<IOrderRepository>();
        _productRepoMock = new Mock<IProductRepository>();
        _publisherMock = new Mock<IMessagePublisher>();
        _sut = new OrderService(
            _orderRepoMock.Object,
            _productRepoMock.Object,
            _publisherMock.Object);
    }

    [Test]
    public async Task CheckoutAsync_ValidRequest_ReturnsConfirmedOrder()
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
            .Setup(r => r.DecrementStockAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync(true);

        _orderRepoMock
            .Setup(r => r.CreateAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) => { o.Id = TestId; return o; });

        _publisherMock
            .Setup(p => p.PublishAsync(It.IsAny<OrderCreatedEvent>()))
            .Returns(Task.CompletedTask);

        var request = new CheckoutRequest
        {
            Items = new List<CheckoutItemDto>
            {
                new() { ProductId = TestId, Quantity = 2 }
            }
        };

        var result = await _sut.CheckoutAsync(request);

        result.Status.Should().Be("Confirmed");
        result.TotalPrice.Should().Be(10m);
        result.Items.Should().HaveCount(1);
    }

    [Test]
    public async Task CheckoutAsync_ProductNotFound_ThrowsKeyNotFoundException()
    {
        _productRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((Product?)null);

        var request = new CheckoutRequest
        {
            Items = new List<CheckoutItemDto>
            {
                new() { ProductId = TestId, Quantity = 1 }
            }
        };

        Func<Task> act = () => _sut.CheckoutAsync(request);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Test]
    public async Task CheckoutAsync_InsufficientStock_ThrowsInvalidOperationException()
    {
        var product = new Product
        {
            Id = TestId,
            Name = "Test Product",
            Price = 5m,
            StockQuantity = 1
        };

        _productRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(product);

        var request = new CheckoutRequest
        {
            Items = new List<CheckoutItemDto>
            {
                new() { ProductId = TestId, Quantity = 5 }
            }
        };

        Func<Task> act = () => _sut.CheckoutAsync(request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Insufficient*");
    }

    [Test]
    public async Task CheckoutAsync_DecrementReturnsFalse_ThrowsInvalidOperationException()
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
            .Setup(r => r.DecrementStockAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync(false);

        var request = new CheckoutRequest
        {
            Items = new List<CheckoutItemDto>
            {
                new() { ProductId = TestId, Quantity = 2 }
            }
        };

        Func<Task> act = () => _sut.CheckoutAsync(request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*failed*");
    }

    [Test]
    public async Task CheckoutAsync_OnSuccess_PublishesOrderCreatedEventOnce()
    {
        OrderCreatedEvent? publishedEvent = null;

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
            .Setup(r => r.DecrementStockAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync(true);

        _orderRepoMock
            .Setup(r => r.CreateAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) => { o.Id = TestId; return o; });

        _publisherMock
            .Setup(p => p.PublishAsync(It.IsAny<OrderCreatedEvent>()))
            .Callback<OrderCreatedEvent>(evt => publishedEvent = evt)
            .Returns(Task.CompletedTask);

        var request = new CheckoutRequest
        {
            Items = new List<CheckoutItemDto>
            {
                new() { ProductId = TestId, Quantity = 1 }
            }
        };

        await _sut.CheckoutAsync(request);

        _publisherMock.Verify(
            p => p.PublishAsync(It.IsAny<OrderCreatedEvent>()),
            Times.Once);

        publishedEvent.Should().NotBeNull();
        publishedEvent!.OrderId.Should().NotBeNullOrEmpty();
        publishedEvent.Items.Should().HaveCount(request.Items.Count);

        var evtItem = publishedEvent.Items[0];
        evtItem.ProductId.Should().Be(TestId);
        evtItem.Quantity.Should().Be(1);
        evtItem.UnitPrice.Should().Be(product.Price);

        publishedEvent.TotalPrice.Should().Be(evtItem.UnitPrice * evtItem.Quantity);
        publishedEvent.Timestamp.Should().NotBe(default(DateTime));
    }

    [Test]
    public async Task GetOrderByIdAsync_ValidId_ReturnsOrderResponse()
    {
        var order = new Order
        {
            Id = TestId,
            Status = "Confirmed",
            CreatedAt = DateTime.UtcNow,
            Items = new List<OrderItem>
            {
                new() { ProductId = TestId, Quantity = 1, UnitPrice = 5m }
            }
        };

        _orderRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(order);

        var result = await _sut.GetOrderByIdAsync(TestId);

        result.Should().NotBeNull();
        result.Id.Should().Be(TestId);
    }

    [Test]
    public async Task GetOrderByIdAsync_InvalidIdFormat_ThrowsInvalidOperationException()
    {
        Func<Task> act = () => _sut.GetOrderByIdAsync("not-valid");

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task GetOrderByIdAsync_OrderNotFound_ThrowsKeyNotFoundException()
    {
        _orderRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((Order?)null);

        Func<Task> act = () => _sut.GetOrderByIdAsync(TestId);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Test]
    public async Task UpdateOrderAsync_ShippedOrder_ThrowsInvalidOperationException()
    {
        var order = new Order
        {
            Id = TestId,
            Status = "Shipped",
            CreatedAt = DateTime.UtcNow,
            Items = new List<OrderItem>()
        };

        _orderRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(order);

        var request = new UpdateOrderRequest
        {
            Items = new List<CheckoutItemDto>
            {
                new() { ProductId = TestId, Quantity = 1 }
            }
        };

        Func<Task> act = () => _sut.UpdateOrderAsync(TestId, request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Shipped*");
    }

    [Test]
    public async Task UpdateOrderAsync_OrderNotFound_ThrowsKeyNotFoundException()
    {
        _orderRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((Order?)null);

        var request = new UpdateOrderRequest
        {
            Items = new List<CheckoutItemDto>
            {
                new() { ProductId = TestId, Quantity = 1 }
            }
        };

        Func<Task> act = () => _sut.UpdateOrderAsync(TestId, request);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }
}
