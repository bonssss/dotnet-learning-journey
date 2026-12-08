using System.ComponentModel.DataAnnotations.Schema;

namespace AddsEats.Api.Models;

/// <summary>
/// A dish offered by a restaurant. Prices include the 15% VAT used in Ethiopia.
/// </summary>
public class MenuItem
{
    public int Id { get; set; }

    public int RestaurantId { get; set; }

    public Restaurant Restaurant { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Base price in ETB, excluding VAT.
    /// </summary>
    public decimal Price { get; set; }

    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Whether the item can currently be ordered.
    /// </summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>
    /// Soft-delete marker so historical orders keep their references.
    /// </summary>
    public bool IsDeleted { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Price with VAT included, calculated as <c>Price * 1.15</c>.
    /// </summary>
    [NotMapped]
    public decimal PriceWithVat => Math.Round(Price * 1.15m, 2);
}
