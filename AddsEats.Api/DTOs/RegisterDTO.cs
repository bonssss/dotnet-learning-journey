using System.ComponentModel.DataAnnotations;
using AddsEats.Api.Validation;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Payload for creating a new customer account.
/// </summary>
public class RegisterDTO
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [EthiopianMobile(ErrorMessage = "PhoneNumber is not a valid Ethiopian mobile number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 100 characters")]
    public string Password { get; set; } = string.Empty;
}
