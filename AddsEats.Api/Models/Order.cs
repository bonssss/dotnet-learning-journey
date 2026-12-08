namespace AddsEats.Api.Models;

/// <summary>
/// An order placed at a restaurant. Totals are always calculated on the server.
/// </summary>
public class Order
{
    public int Id { get; set; }

    public int RestaurantId { get; set; }

    public Restaurant Restaurant { get; set; } = null!;

    public int CustomerId { get; set; }

    public User Customer { get; set; } = null!;

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerPhone { get; set; } = string.Empty;

    public string DeliveryAddress { get; set; } = string.Empty;

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    /// <summary>
    /// Server-calculated total in ETB.
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// UTC time the order was placed.
    /// </summary>
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
