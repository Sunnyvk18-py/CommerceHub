using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CommerceHub.API.DTOs;

public class UpdateOrderRequest
{
    [Required]
    [RegularExpression("^(Confirmed|Shipped)$", ErrorMessage = "Status must be Confirmed or Shipped")]
    public string Status { get; set; } = null!;

    [Required]
    [MinLength(1, ErrorMessage = "Order must contain at least one item")]
    public List<CheckoutItemDto> Items { get; set; } = new();
}
