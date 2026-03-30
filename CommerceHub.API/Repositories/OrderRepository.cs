using CommerceHub.API.Configuration;
using CommerceHub.API.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace CommerceHub.API.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly IMongoCollection<Order> _orders;

    public OrderRepository(IOptions<MongoDbSettings> settings)
    {
        var mongoSettings = settings.Value;
        var client = new MongoClient(mongoSettings.ConnectionString);
        var database = client.GetDatabase(mongoSettings.DatabaseName);
        _orders = database.GetCollection<Order>("orders");
    }

    public async Task<Order?> GetByIdAsync(string id)
    {
        return await _orders
            .Find(o => o.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<Order> CreateAsync(Order order)
    {
        await _orders.InsertOneAsync(order);
        return order;
    }

    public async Task<Order?> UpdateAsync(string id, Order updatedOrder)
    {
        return await _orders.FindOneAndReplaceAsync(
            o => o.Id == id,
            updatedOrder,
            new FindOneAndReplaceOptions<Order>
            {
                ReturnDocument = ReturnDocument.After
            });
    }
}
