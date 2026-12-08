using AddsEats.Api.Common;
using AddsEats.Api.Data;
using AddsEats.Api.DTOs;
using AddsEats.Api.Mappers;
using AddsEats.Api.Models;
using AddsEats.Api.Services.NotificationServices;
using Microsoft.EntityFrameworkCore;

namespace AddsEats.Api.Services.OrderServices;

/// <summary>
/// Order creation, querying, and lifecycle transitions.
/// </summary>
public class OrderServices(
    AppDbContext context,
    OrderConfirmationEmailService emailService,
    ILogger<OrderServices> logger) : IOrderServices
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Confirmed, OrderStatus.Preparing, OrderStatus.Cancelled],
        [OrderStatus.Confirmed] = [OrderStatus.Preparing, OrderStatus.OutForDelivery, OrderStatus.Cancelled],
        [OrderStatus.Preparing] = [OrderStatus.OutForDelivery, OrderStatus.Cancelled],
        [OrderStatus.OutForDelivery] = [OrderStatus.Delivered, OrderStatus.Cancelled],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = []
    };

    public async Task<Result<OrderDTO>> CreateOrderAsync(
        CreateOrderDTO request,
        int customerId,
        CancellationToken cancellationToken = default)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return Result<OrderDTO>.Failure(
                "ValidationFailed",
                "At least one order item is required.",
                400);
        }

        var restaurant = await context.Restaurants
            .FirstOrDefaultAsync(r => r.Id == request.RestaurantId && !r.IsDeleted, cancellationToken);

        if (restaurant is null)
        {
            return Result<OrderDTO>.Failure(
                "RestaurantNotFound",
                $"Restaurant with ID {request.RestaurantId} was not found.",
                404);
        }

        if (!restaurant.IsActive)
        {
            return Result<OrderDTO>.Failure(
                "InactiveRestaurant",
                $"Restaurant '{restaurant.Name}' is currently inactive and cannot accept orders.",
                400);
        }

        var requestedLines = request.Items
            .GroupBy(i => i.MenuItemId)
            .Select(g => new { MenuItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        if (requestedLines.Any(l => l.Quantity is < 1 or > 100))
        {
            return Result<OrderDTO>.Failure(
                "InvalidQuantity",
                "The combined quantity for each menu item must be between 1 and 100.",
                400);
        }

        var menuItemIds = requestedLines.Select(l => l.MenuItemId).ToList();
        var menuItems = await context.MenuItems
            .Where(m => menuItemIds.Contains(m.Id) && m.RestaurantId == restaurant.Id && !m.IsDeleted)
            .ToDictionaryAsync(m => m.Id, cancellationToken);

        var missingIds = menuItemIds.Where(id => !menuItems.ContainsKey(id)).ToList();
        if (missingIds.Count > 0)
        {
            return Result<OrderDTO>.Failure(
                "MenuItemNotFound",
                $"These menu item ids do not belong to restaurant {restaurant.Id}: {string.Join(", ", missingIds)}.",
                404);
        }

        var unavailable = menuItems.Values.Where(m => !m.IsAvailable).Select(m => m.Name).ToList();
        if (unavailable.Count > 0)
        {
            return Result<OrderDTO>.Failure(
                "MenuItemUnavailable",
                $"These menu items are currently unavailable: {string.Join(", ", unavailable)}.",
                400);
        }

        var order = new Order
        {
            RestaurantId = restaurant.Id,
            CustomerId = customerId,
            CustomerName = request.CustomerName.Trim(),
            CustomerPhone = request.CustomerPhone.Trim(),
            DeliveryAddress = request.DeliveryAddress.Trim(),
            Status = OrderStatus.Pending,
            OrderDate = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        foreach (var line in requestedLines)
        {
            var menuItem = menuItems[line.MenuItemId];
            order.Items.Add(new OrderItem
            {
                MenuItemId = menuItem.Id,
                MenuItemName = menuItem.Name,
                UnitPrice = menuItem.Price,
                Quantity = line.Quantity
            });
        }

        order.TotalAmount = order.Items.Sum(i => i.UnitPrice * i.Quantity);

        context.Orders.Add(order);
        await context.SaveChangesAsync(cancellationToken);

        var customer = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == customerId, cancellationToken);

        await TrySendOrderConfirmationAsync(order, customer, cancellationToken);

        var created = await GetByIdAsync(order.Id, cancellationToken);
        return Result<OrderDTO>.Success(created!);
    }

    public async Task<OrderDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await context.Orders
            .AsNoTracking()
            .Include(o => o.Restaurant)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        return order?.ToOrderDTO();
    }

    public async Task<Order?> GetEntityAsync(int id, CancellationToken cancellationToken = default)
    {
        return await context.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public async Task<PaginatedResult<OrderDTO>> GetOrdersAsync(
        OrderQuery query,
        int? customerId,
        CancellationToken cancellationToken = default)
    {
        var orders = context.Orders
            .AsNoTracking()
            .Include(o => o.Restaurant)
            .Include(o => o.Items)
            .AsQueryable();

        if (customerId.HasValue)
        {
            orders = orders.Where(o => o.CustomerId == customerId.Value);
        }

        if (query.Status.HasValue)
        {
            orders = orders.Where(o => o.Status == query.Status.Value);
        }

        if (query.RestaurantId.HasValue)
        {
            orders = orders.Where(o => o.RestaurantId == query.RestaurantId.Value);
        }

        if (query.From.HasValue)
        {
            orders = orders.Where(o => o.OrderDate >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            orders = orders.Where(o => o.OrderDate <= query.To.Value);
        }

        var totalCount = await orders.CountAsync(cancellationToken);
        var page = await orders
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedResult<OrderDTO>
        {
            Items = page.Select(o => o.ToOrderDTO()).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Result<OrderDTO>> UpdateStatusAsync(
        int id,
        OrderStatus status,
        CancellationToken cancellationToken = default)
    {
        var order = await context.Orders
            .Include(o => o.Restaurant)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null)
        {
            return Result<OrderDTO>.Failure("OrderNotFound", $"Order with ID {id} was not found.", 404);
        }

        if (order.Status == status)
        {
            return Result<OrderDTO>.Success(order.ToOrderDTO());
        }

        if (!AllowedTransitions[order.Status].Contains(status))
        {
            return Result<OrderDTO>.Failure(
                "InvalidStatusTransition",
                $"Order {id} cannot move from {order.Status} to {status}.",
                400);
        }

        order.Status = status;
        order.UpdatedAtUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        return Result<OrderDTO>.Success(order.ToOrderDTO());
    }

    public Task<Result<OrderDTO>> CancelAsync(int id, CancellationToken cancellationToken = default)
    {
        return UpdateStatusAsync(id, OrderStatus.Cancelled, cancellationToken);
    }

    private async Task TrySendOrderConfirmationAsync(
        Order order,
        User? customer,
        CancellationToken cancellationToken)
    {
        if (customer is null || string.IsNullOrWhiteSpace(customer.Email))
        {
            return;
        }

        try
        {
            await emailService.SendOrderConfirmationAsync(order, customer.Email, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation(
                "Order {OrderId} was created but its confirmation email was cancelled.",
                order.Id);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Order {OrderId} was created but its confirmation email could not be sent.",
                order.Id);
        }
    }
}
