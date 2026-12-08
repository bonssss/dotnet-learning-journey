using AddsEats.Api.DTOs;
using AddsEats.Api.Models;

namespace AddsEats.Api.Mappers;

public static class MenuItemMapper
{
    public static MenuItemDTO ToMenuItemDTO(this MenuItem menuItem)
    {
        return new MenuItemDTO(
            menuItem.Id,
            menuItem.RestaurantId,
            menuItem.Restaurant?.Name ?? string.Empty,
            menuItem.Name,
            menuItem.Description,
            menuItem.Price,
            menuItem.PriceWithVat,
            menuItem.Category,
            menuItem.IsAvailable,
            menuItem.CreatedAtUtc,
            menuItem.UpdatedAtUtc);
    }
}
