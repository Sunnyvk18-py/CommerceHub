using CommerceHub.API.DTOs;
using CommerceHub.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace CommerceHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpPatch("{id}/stock")]
    public async Task<IActionResult> PatchStock(string id, [FromBody] PatchStockRequest request)
    {
        try
        {
            await _productService.PatchStockAsync(id, request);
            return Ok(new { message = "Stock updated successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
