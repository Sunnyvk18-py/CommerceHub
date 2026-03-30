using System;

namespace CommerceHub.API.Events;

public class OrderCreatedItem
{
    public string ProductId { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
}
