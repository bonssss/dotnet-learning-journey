using AddsEats.Api.Common;
using AddsEats.Api.DTOs;
using AddsEats.Api.Models;

namespace AddsEats.Api.Services.OrderServices;

public interface IOrderServices
{
    Task<Result<OrderDTO>> CreateOrderAsync(
        CreateOrderDTO request,
        int customerId,
        CancellationToken cancellationToken = default);

    Task<OrderDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Order?> GetEntityAsync(int id, CancellationToken cancellationToken = default);

    Task<PaginatedResult<OrderDTO>> GetOrdersAsync(
        OrderQuery query,
        int? customerId,
        CancellationToken cancellationToken = default);

    Task<Result<OrderDTO>> UpdateStatusAsync(
        int id,
        OrderStatus status,
        CancellationToken cancellationToken = default);

    Task<Result<OrderDTO>> CancelAsync(int id, CancellationToken cancellationToken = default);
}
