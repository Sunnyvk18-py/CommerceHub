using CommerceHub.API.DTOs;
using CommerceHub.API.Events;
using CommerceHub.API.Messaging;
using CommerceHub.API.Models;
using CommerceHub.API.Repositories;
using MongoDB.Bson;

namespace CommerceHub.API.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly IMessagePublisher _publisher;

    public OrderService(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        IMessagePublisher publisher)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _publisher = publisher;
    }

    public async Task<OrderResponse> CheckoutAsync(CheckoutRequest request)
    {
        var orderItems = new List<OrderItem>();
        var consolidatedItems = request.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new CheckoutItemDto
            {
                ProductId = g.Key,
                Quantity = g.Sum(x => x.Quantity)
            })
            .ToList();

        foreach (var item in consolidatedItems)
        {
            var product = await _productRepository.GetByIdAsync(item.ProductId);
            if (product == null)
                throw new KeyNotFoundException(
                    $"Product with ID '{item.ProductId}' was not found.");

            if (product.StockQuantity < item.Quantity)
                throw new InvalidOperationException(
                    $"Insufficient stock for product '{item.ProductId}'.");

            var success = await _productRepository.DecrementStockAsync(
                item.ProductId,
                item.Quantity);

            if (!success)
                throw new InvalidOperationException(
                    $"Stock reservation failed for product '{item.ProductId}'. Please retry.");

            orderItems.Add(new OrderItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            });
        }

        var order = new Order
        {
            Items = orderItems,
            Status = "Confirmed",
            CreatedAt = DateTime.UtcNow
        };

        var createdOrder = await _orderRepository.CreateAsync(order);

        var orderCreatedEvent = new OrderCreatedEvent
        {
            OrderId = createdOrder.Id,
            Items = createdOrder.Items.Select(i => new OrderCreatedItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList(),
            TotalPrice = createdOrder.Items.Sum(i => i.UnitPrice * i.Quantity),
            Timestamp = DateTime.UtcNow
        };

        await _publisher.PublishAsync(orderCreatedEvent);

        return MapToResponse(createdOrder);
    }

    public async Task<OrderResponse> GetOrderByIdAsync(string id)
    {
        // Step 1 ? Validate id format
        if (!ObjectId.TryParse(id, out _))
            throw new InvalidOperationException($"'{id}' is not a valid order ID format.");

        // Step 2 ? Fetch order
        var order = await _orderRepository.GetByIdAsync(id);

        // Step 3 ? Check null
        if (order == null)
            throw new KeyNotFoundException($"Order with ID '{id}' was not found.");

        // Step 4 ? Map to response
        return MapToResponse(order);
    }

    private static OrderResponse MapToResponse(Order order)
    {
        return new OrderResponse
        {
            Id = order.Id,
            Status = order.Status,
            CreatedAt = order.CreatedAt,
            Items = order.Items.Select(i => new OrderItemResponse
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList(),
            TotalPrice = order.Items.Sum(i => i.UnitPrice * i.Quantity)
        };
    }

    public async Task<OrderResponse> UpdateOrderAsync(string id, UpdateOrderRequest request)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new InvalidOperationException($"'{id}' is not a valid order ID format.");

        var existingOrder = await _orderRepository.GetByIdAsync(id);
        if (existingOrder == null)
            throw new KeyNotFoundException($"Order with ID '{id}' was not found.");

        if (existingOrder.Status == "Shipped")
            throw new InvalidOperationException("Cannot update a Shipped order");

        var updatedItems = new List<OrderItem>();
        foreach (var item in request.Items)
        {
            var product = await _productRepository.GetByIdAsync(item.ProductId);
            if (product == null)
                throw new KeyNotFoundException($"Product with ID '{item.ProductId}' was not found.");

            updatedItems.Add(new OrderItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            });
        }

        existingOrder.Items = updatedItems;
        existingOrder.Status = request.Status;

        var updatedOrder = await _orderRepository.UpdateAsync(id, existingOrder);
        if (updatedOrder == null)
            throw new InvalidOperationException($"Failed to update order '{id}'.");

        return MapToResponse(updatedOrder);
    }
}
