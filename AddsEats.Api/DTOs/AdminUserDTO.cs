using System.ComponentModel.DataAnnotations;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Admin payload for verifying or unverifying a user.
/// </summary>
public class UpdateVerificationDTO
{
    [Required]
    public bool IsVerified { get; set; }
}

/// <summary>
/// Admin payload for changing a user's role.
/// </summary>
public class UpdateRoleDTO
{
    [Required]
    [StringLength(32)]
    public string Role { get; set; } = string.Empty;
}
