using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CommerceHub.API.DTOs;

public class CheckoutRequest
{
    [Required]
    [MinLength(1, ErrorMessage = "Order must contain at least one item")]
    public List<CheckoutItemDto> Items { get; set; } = new();
}
