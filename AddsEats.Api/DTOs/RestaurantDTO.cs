namespace AddsEats.Api.DTOs;

/// <summary>
/// Public representation of a restaurant.
/// </summary>
public record RestaurantDTO(
    int Id,
    string Name,
    string Description,
    string Address,
    string Phone,
    string? ImageUrl,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
