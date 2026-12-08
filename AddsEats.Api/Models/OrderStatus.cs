namespace AddsEats.Api.Models;

/// <summary>
/// Lifecycle of an order. Serialized as a string in API responses.
/// </summary>
public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Preparing = 2,
    OutForDelivery = 3,
    Delivered = 4,
    Cancelled = 5
}
