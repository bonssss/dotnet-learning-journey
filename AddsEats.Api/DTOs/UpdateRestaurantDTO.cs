using System.ComponentModel.DataAnnotations;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Payload for replacing a restaurant. Omitted optional fields are cleared.
/// </summary>
public class UpdateRestaurantDTO
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [StringLength(32, MinimumLength = 4)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;
}
