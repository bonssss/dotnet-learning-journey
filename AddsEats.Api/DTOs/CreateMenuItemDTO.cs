using System.ComponentModel.DataAnnotations;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Payload for creating a menu item.
/// </summary>
public class CreateMenuItemDTO
{
    [Range(1, int.MaxValue)]
    public int RestaurantId { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 1_000_000, ErrorMessage = "Price must be greater than 0.")]
    public decimal Price { get; set; }

    [Required]
    [StringLength(64, MinimumLength = 2)]
    public string Category { get; set; } = string.Empty;

    public bool IsAvailable { get; set; } = true;
}
