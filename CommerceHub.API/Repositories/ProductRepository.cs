using CommerceHub.API.Configuration;
using CommerceHub.API.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace CommerceHub.API.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly IMongoCollection<Product> _products;

    public ProductRepository(IOptions<MongoDbSettings> settings)
    {
        var mongoSettings = settings.Value;
        var client = new MongoClient(mongoSettings.ConnectionString);
        var database = client.GetDatabase(mongoSettings.DatabaseName);
        _products = database.GetCollection<Product>("products");
    }

    public async Task<Product?> GetByIdAsync(string id)
    {
        return await _products
            .Find(p => p.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> DecrementStockAsync(string productId, int quantity)
    {
        var filter = Builders<Product>.Filter.And(
            Builders<Product>.Filter.Eq(p => p.Id, productId),
            Builders<Product>.Filter.Gte(p => p.StockQuantity, quantity)
        );

        var update = Builders<Product>.Update
            .Inc(p => p.StockQuantity, -quantity);

        var result = await _products.FindOneAndUpdateAsync(
            filter,
            update
        );

        return result != null;
    }

    public async Task<bool> AdjustStockAsync(string productId, int adjustment)
    {
        Product? result;

        if (adjustment < 0)
        {
            result = await _products.FindOneAndUpdateAsync(
                Builders<Product>.Filter.And(
                    Builders<Product>.Filter.Eq(p => p.Id, productId),
                    Builders<Product>.Filter.Gte(p => p.StockQuantity, Math.Abs(adjustment))
                ),
                Builders<Product>.Update.Inc(p => p.StockQuantity, adjustment)
            );
        }
        else
        {
            result = await _products.FindOneAndUpdateAsync(
                Builders<Product>.Filter.Eq(p => p.Id, productId),
                Builders<Product>.Update.Inc(p => p.StockQuantity, adjustment)
            );
        }

        return result != null;
    }
}
