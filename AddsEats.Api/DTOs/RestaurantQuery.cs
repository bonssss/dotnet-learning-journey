using System.ComponentModel.DataAnnotations;

namespace AddsEats.Api.DTOs;

/// <summary>
/// Query parameters for listing restaurants.
/// </summary>
public class RestaurantQuery
{
    /// <summary>
    /// Free-text search over name, description, and address.
    /// </summary>
    [StringLength(150, ErrorMessage = "Search must be at most 150 characters.")]
    public string? Search { get; set; }

    /// <summary>
    /// Optional address filter. Matching is case-insensitive.
    /// </summary>
    [StringLength(200, ErrorMessage = "Address must be at most 200 characters.")]
    public string? Address { get; set; }

    /// <summary>
    /// Restrict to active or inactive restaurants.
    /// </summary>
    public bool? IsActive { get; set; }

    /// <summary>
    /// Sort field: <c>name</c> (default), <c>address</c>, or <c>createdAt</c>.
    /// </summary>
    [RegularExpression("^(name|address|createdAt)$", ErrorMessage = "SortBy must be name, address, or createdAt.")]
    public string SortBy { get; set; } = "name";

    /// <summary>
    /// Sort direction: <c>asc</c> (default) or <c>desc</c>.
    /// </summary>
    [RegularExpression("^(asc|desc)$", ErrorMessage = "SortDirection must be asc or desc.")]
    public string SortDirection { get; set; } = "asc";

    /// <summary>
    /// 1-based page number. Defaults to 1.
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "Page must be at least 1.")]
    public int Page { get; set; } = 1;

    /// <summary>
    /// Number of restaurants per page. Defaults to 10 and is capped at 100.
    /// </summary>
    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = 10;
}
