using System.ComponentModel.DataAnnotations;
using AddsEats.Api.Validation;

namespace AddsEats.Api.DTOs;

/// <summary>
/// One requested line in a new order.
/// </summary>
public class CreateOrderItemDTO
{
    [Range(1, int.MaxValue, ErrorMessage = "MenuItemId must be greater than 0")]
    public int MenuItemId { get; set; }

    [Range(1, 100, ErrorMessage = "Quantity must be between 1 and 100")]
    public int Quantity { get; set; }
}

/// <summary>
/// Payload for placing an order. Totals are computed by the server from current menu prices.
/// </summary>
public class CreateOrderDTO
{
    [Range(1, int.MaxValue, ErrorMessage = "RestaurantId must be greater than 0")]
    public int RestaurantId { get; set; }

    [Required(ErrorMessage = "CustomerName is required")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "CustomerName must be between 2 and 150 characters")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "CustomerPhone is required")]
    [EthiopianMobile(ErrorMessage = "CustomerPhone is not a valid phone number")]
    public string CustomerPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "DeliveryAddress is required")]
    [StringLength(300, MinimumLength = 3, ErrorMessage = "DeliveryAddress must be between 3 and 300 characters")]
    public string DeliveryAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "At least one order item is required")]
    [MinLength(1, ErrorMessage = "At least one order item is required")]
    public List<CreateOrderItemDTO> Items { get; set; } = new();
}
