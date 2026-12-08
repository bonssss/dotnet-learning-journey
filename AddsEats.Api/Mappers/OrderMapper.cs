using AddsEats.Api.DTOs;
using AddsEats.Api.Models;

namespace AddsEats.Api.Mappers;

public static class OrderMapper
{
    public static OrderDTO ToOrderDTO(this Order order)
    {
        var items = order.Items
            .OrderBy(i => i.Id)
            .Select(i => new OrderItemDTO(
                i.MenuItemId,
                i.MenuItemName,
                i.UnitPrice,
                i.Quantity,
                i.UnitPrice * i.Quantity))
            .ToList();

        return new OrderDTO(
            order.Id,
            order.RestaurantId,
            order.Restaurant?.Name ?? string.Empty,
            order.CustomerId,
            order.CustomerName,
            order.CustomerPhone,
            order.DeliveryAddress,
            order.Status,
            order.TotalAmount,
            order.OrderDate,
            order.UpdatedAtUtc,
            items);
    }
}
