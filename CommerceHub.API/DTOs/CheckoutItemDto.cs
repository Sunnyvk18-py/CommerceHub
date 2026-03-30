using System.ComponentModel.DataAnnotations;

namespace CommerceHub.API.DTOs;

public class CheckoutItemDto
{
    [Required]
    [StringLength(24, MinimumLength = 24,
        ErrorMessage = "ProductId must be a valid 24-character ObjectId")]
    public string ProductId { get; set; } = string.Empty;

    [Range(1, int.MaxValue,
        ErrorMessage = "Quantity must be at least 1")]
    public int Quantity { get; set; }
}
