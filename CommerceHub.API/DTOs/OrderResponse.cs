using System.Collections.Generic;

namespace CommerceHub.API.DTOs;

public class OrderResponse
{
    public string Id { get; set; } = string.Empty;

    public List<OrderItemResponse> Items { get; set; } = new();

    public string Status { get; set; } = string.Empty;

    public decimal TotalPrice { get; set; }

    public DateTime CreatedAt { get; set; }
}
