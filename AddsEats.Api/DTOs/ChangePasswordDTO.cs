using System.ComponentModel.DataAnnotations;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Payload for changing the authenticated user's password.
/// </summary>
public class ChangePasswordDTO
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "NewPassword must be between 6 and 100 characters")]
    public string NewPassword { get; set; } = string.Empty;
}
