namespace AddsEats.Api.Models;

/// <summary>
/// A restaurant that offers menu items and receives orders.
/// </summary>
public class Restaurant
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Optional URL of the restaurant image (for example a file returned by <c>POST /api/files</c>).
    /// </summary>
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Whether the restaurant currently accepts new orders.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Soft-delete marker. Orders keep working after a restaurant is removed from the catalog.
    /// </summary>
    public bool IsDeleted { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();

    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
