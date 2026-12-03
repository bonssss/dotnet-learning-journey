using System.ComponentModel.DataAnnotations;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Details needed to render and send an order-confirmation email.
/// </summary>
/// <param name="To">Recipient email address.</param>
/// <param name="CustomerName">Name shown in the greeting (2-100 characters).</param>
/// <param name="OrderId">Order number shown in the body.</param>
/// <param name="TotalAmount">Order total in Ethiopian birr.</param>
public record OrderConfirmationEmailDTO(
    [Required(ErrorMessage = "To is required")]
    [EmailAddress(ErrorMessage = "To must be a valid email address")]
    [StringLength(320, ErrorMessage = "To must be at most 320 characters")]
    string To,

    [Required(ErrorMessage = "CustomerName is required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "CustomerName must be between 2 and 100 characters")]
    string CustomerName,

    [Range(1, int.MaxValue, ErrorMessage = "OrderId must be greater than 0")]
    int OrderId,

    [Range(0.01, double.MaxValue, ErrorMessage = "TotalAmount must be greater than 0")]
    decimal TotalAmount
);
