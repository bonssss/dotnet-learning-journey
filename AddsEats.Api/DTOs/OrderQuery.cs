using System.ComponentModel.DataAnnotations;
using AddsEats.Api.Models;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Query parameters for listing orders. Customers always see only their own orders.
/// </summary>
public class OrderQuery
{
    public OrderStatus? Status { get; set; }

    public int? RestaurantId { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Page must be at least 1.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = 10;
}
