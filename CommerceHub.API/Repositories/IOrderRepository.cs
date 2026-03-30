using CommerceHub.API.Models;

namespace CommerceHub.API.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(string id);

    Task<Order> CreateAsync(Order order);

    Task<Order?> UpdateAsync(
        string id,
        Order updatedOrder);
}
