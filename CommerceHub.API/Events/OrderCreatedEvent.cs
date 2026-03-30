using System;
using System.Collections.Generic;

namespace CommerceHub.API.Events;

public class OrderCreatedEvent
{
    public string OrderId { get; set; } = string.Empty;

    public List<OrderCreatedItem> Items { get; set; } = new List<OrderCreatedItem>();

    public decimal TotalPrice { get; set; }

    public DateTime Timestamp { get; set; }
}
