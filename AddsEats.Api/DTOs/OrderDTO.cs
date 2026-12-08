using AddsEats.Api.Models;

namespace AddsEats.Api.DTOs;

/// <summary>
/// One line item in an order response.
/// </summary>
/// <param name="MenuItemId">Id of the ordered menu item.</param>
/// <param name="MenuItemName">Name snapshotted when the order was placed.</param>
/// <param name="UnitPrice">Unit price snapshotted when the order was placed.</param>
/// <param name="Quantity">Number of portions.</param>
/// <param name="LineTotal">Unit price multiplied by quantity.</param>
public record OrderItemDTO(
    int MenuItemId,
    string MenuItemName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

/// <summary>
/// Full order representation returned by the orders API.
/// </summary>
public record OrderDTO(
    int Id,
    int RestaurantId,
    string RestaurantName,
    int CustomerId,
    string CustomerName,
    string CustomerPhone,
    string DeliveryAddress,
    OrderStatus Status,
    decimal TotalAmount,
    DateTime OrderDate,
    DateTime UpdatedAtUtc,
    IReadOnlyList<OrderItemDTO> Items);
