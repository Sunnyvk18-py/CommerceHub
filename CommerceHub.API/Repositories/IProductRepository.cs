using CommerceHub.API.Models;

namespace CommerceHub.API.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(string id);

    Task<bool> DecrementStockAsync(
        string productId,
        int quantity);

    Task<bool> AdjustStockAsync(
        string productId,
        int adjustment);
}
