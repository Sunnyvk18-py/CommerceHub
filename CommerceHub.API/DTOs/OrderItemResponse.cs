namespace CommerceHub.API.DTOs;

public class OrderItemResponse
{
    public string ProductId { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
}
