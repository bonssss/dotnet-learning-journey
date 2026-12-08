using System.ComponentModel.DataAnnotations;
using AddsEats.Api.Validation;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Payload for updating the authenticated user's profile.
/// </summary>
public class UpdateProfileDTO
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
}
