using CommerceHub.API.DTOs;

namespace CommerceHub.API.Services;

public interface IOrderService
{
    Task<OrderResponse> CheckoutAsync(CheckoutRequest request);

    Task<OrderResponse> GetOrderByIdAsync(string id);

    Task<OrderResponse> UpdateOrderAsync(
        string id,
        UpdateOrderRequest request);
}
