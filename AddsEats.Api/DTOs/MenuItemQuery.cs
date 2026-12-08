using System.ComponentModel.DataAnnotations;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Query parameters for listing menu items.
/// </summary>
public class MenuItemQuery
{
    public int? RestaurantId { get; set; }

    [StringLength(64)]
    public string? Category { get; set; }

    [StringLength(150)]
    public string? Search { get; set; }

    public bool? IsAvailable { get; set; }

    [RegularExpression("^(name|price|category|createdAt)$", ErrorMessage = "SortBy must be name, price, category, or createdAt.")]
    public string SortBy { get; set; } = "name";

    [RegularExpression("^(asc|desc)$", ErrorMessage = "SortDirection must be asc or desc.")]
    public string SortDirection { get; set; } = "asc";

    [Range(1, int.MaxValue, ErrorMessage = "Page must be at least 1.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = 10;
}
