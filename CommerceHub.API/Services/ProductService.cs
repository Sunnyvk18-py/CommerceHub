using CommerceHub.API.DTOs;
using CommerceHub.API.Repositories;
using MongoDB.Bson;

namespace CommerceHub.API.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<bool> PatchStockAsync(string id, PatchStockRequest request)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new InvalidOperationException("Invalid product ID format.");

        var product = await _productRepository.GetByIdAsync(id);
        if (product == null)
            throw new KeyNotFoundException($"Product with ID '{id}' was not found.");

        if (request.Adjustment < 0 && Math.Abs(request.Adjustment) > product.StockQuantity)
            throw new InvalidOperationException("Adjustment would result in negative stock.");

        var success = await _productRepository.AdjustStockAsync(id, request.Adjustment);

        if (!success)
            throw new InvalidOperationException("Stock adjustment failed. Please retry.");

        return true;
    }
}
