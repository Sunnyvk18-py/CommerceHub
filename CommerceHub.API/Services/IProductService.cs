using CommerceHub.API.DTOs;

namespace CommerceHub.API.Services;

public interface IProductService
{
    Task<bool> PatchStockAsync(
        string id,
        PatchStockRequest request);
}
