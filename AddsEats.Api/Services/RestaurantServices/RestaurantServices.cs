using AddsEats.Api.Common;
using AddsEats.Api.Data;
using AddsEats.Api.DTOs;
using AddsEats.Api.Mappers;
using AddsEats.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AddsEats.Api.Services.RestaurantServices;

/// <summary>
/// Restaurant catalog, menu browsing, and admin CRUD.
/// </summary>
public class RestaurantServices(AppDbContext context) : IRestaurantServices
{
    public async Task<PaginatedResult<RestaurantDTO>> GetAllAsync(
        RestaurantQuery query,
        CancellationToken cancellationToken = default)
    {
        var restaurants = context.Restaurants
            .AsNoTracking()
            .Where(r => !r.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            restaurants = restaurants.Where(r =>
                EF.Functions.Like(r.Name, $"%{term}%") ||
                EF.Functions.Like(r.Description, $"%{term}%") ||
                EF.Functions.Like(r.Address, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(query.Address))
        {
            var address = query.Address.Trim().ToLower();
            restaurants = restaurants.Where(r => r.Address.ToLower() == address);
        }

        if (query.IsActive.HasValue)
        {
            restaurants = restaurants.Where(r => r.IsActive == query.IsActive.Value);
        }

        var descending = string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        restaurants = query.SortBy switch
        {
            "address" => descending
                ? restaurants.OrderByDescending(r => r.Address).ThenBy(r => r.Name)
                : restaurants.OrderBy(r => r.Address).ThenBy(r => r.Name),
            "createdAt" => descending
                ? restaurants.OrderByDescending(r => r.CreatedAtUtc)
                : restaurants.OrderBy(r => r.CreatedAtUtc),
            _ => descending
                ? restaurants.OrderByDescending(r => r.Name)
                : restaurants.OrderBy(r => r.Name)
        };

        var totalCount = await restaurants.CountAsync(cancellationToken);
        var items = await restaurants
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(r => r.ToRestaurantDTO())
            .ToListAsync(cancellationToken);

        return new PaginatedResult<RestaurantDTO>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<RestaurantDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await context.Restaurants
            .AsNoTracking()
            .Where(r => r.Id == id && !r.IsDeleted)
            .Select(r => r.ToRestaurantDTO())
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<MenuItemDTO>?> GetMenuAsync(
        int restaurantId,
        CancellationToken cancellationToken = default)
    {
        var exists = await context.Restaurants
            .AnyAsync(r => r.Id == restaurantId && !r.IsDeleted, cancellationToken);

        if (!exists)
        {
            return null;
        }

        return await context.MenuItems
            .AsNoTracking()
            .Include(m => m.Restaurant)
            .Where(m => m.RestaurantId == restaurantId && !m.IsDeleted)
            .OrderBy(m => m.Category)
            .ThenBy(m => m.Name)
            .Select(m => m.ToMenuItemDTO())
            .ToListAsync(cancellationToken);
    }

    public async Task<List<RestaurantDTO>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await context.Restaurants
            .AsNoTracking()
            .Where(r => !r.IsDeleted && r.IsActive)
            .OrderBy(r => r.Name)
            .Select(r => r.ToRestaurantDTO())
            .ToListAsync(cancellationToken);
    }

    public async Task<Result<RestaurantDTO>> CreateAsync(
        CreateRestaurantDTO request,
        CancellationToken cancellationToken = default)
    {
        var restaurant = new Restaurant
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Address = request.Address.Trim(),
            Phone = request.Phone.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim(),
            IsActive = request.IsActive,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        context.Restaurants.Add(restaurant);
        await context.SaveChangesAsync(cancellationToken);
        return Result<RestaurantDTO>.Success(restaurant.ToRestaurantDTO());
    }

    public async Task<Result<RestaurantDTO>> UpdateAsync(
        int id,
        UpdateRestaurantDTO request,
        CancellationToken cancellationToken = default)
    {
        var restaurant = await context.Restaurants
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);

        if (restaurant is null)
        {
            return Result<RestaurantDTO>.Failure("RestaurantNotFound", $"Restaurant with ID {id} was not found.", 404);
        }

        restaurant.Name = request.Name.Trim();
        restaurant.Description = request.Description.Trim();
        restaurant.Address = request.Address.Trim();
        restaurant.Phone = request.Phone.Trim();
        restaurant.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
        restaurant.IsActive = request.IsActive;
        restaurant.UpdatedAtUtc = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return Result<RestaurantDTO>.Success(restaurant.ToRestaurantDTO());
    }

    public async Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var restaurant = await context.Restaurants
            .Include(r => r.MenuItems)
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);

        if (restaurant is null)
        {
            return Result<bool>.Failure("RestaurantNotFound", $"Restaurant with ID {id} was not found.", 404);
        }

        var now = DateTime.UtcNow;
        restaurant.IsDeleted = true;
        restaurant.IsActive = false;
        restaurant.UpdatedAtUtc = now;

        foreach (var menuItem in restaurant.MenuItems.Where(m => !m.IsDeleted))
        {
            menuItem.IsDeleted = true;
            menuItem.IsAvailable = false;
            menuItem.UpdatedAtUtc = now;
        }

        await context.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
