using System.ComponentModel.DataAnnotations;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Query parameters for the admin user list.
/// </summary>
public class UserQuery
{
    [StringLength(150)]
    public string? Search { get; set; }

    [StringLength(32)]
    public string? Role { get; set; }

    public bool? IsVerified { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Page must be at least 1.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = 10;
}
