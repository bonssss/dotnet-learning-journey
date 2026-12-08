using System.ComponentModel.DataAnnotations;
using AddsEats.Api.Models;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Payload for moving an order to a new lifecycle status.
/// </summary>
public class UpdateOrderStatusDTO
{
    [Required]
    public OrderStatus? Status { get; set; }
}
