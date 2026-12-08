namespace AddsEats.Api.DTOs;

/// <summary>
/// Public representation of a menu item, including its VAT-inclusive price.
/// </summary>
public record MenuItemDTO(
    int Id,
    int RestaurantId,
    string RestaurantName,
    string Name,
    string Description,
    decimal Price,
    decimal PriceWithVat,
    string Category,
    bool IsAvailable,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
