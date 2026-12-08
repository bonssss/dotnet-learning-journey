using AddsEats.Api.Common;
using AddsEats.Api.Data;
using AddsEats.Api.DTOs;
using AddsEats.Api.Mappers;
using AddsEats.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AddsEats.Api.Services.MenuItemServices;

/// <summary>
/// Menu catalog queries and admin CRUD.
/// </summary>
public class MenuItemServices(AppDbContext context) : IMenuItemServices
{
    public async Task<PaginatedResult<MenuItemDTO>> GetAllAsync(
        MenuItemQuery query,
        CancellationToken cancellationToken = default)
    {
        var menuItems = context.MenuItems
            .AsNoTracking()
            .Include(m => m.Restaurant)
            .Where(m => !m.IsDeleted);

        if (query.RestaurantId.HasValue)
        {
            menuItems = menuItems.Where(m => m.RestaurantId == query.RestaurantId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var category = query.Category.Trim().ToLower();
            menuItems = menuItems.Where(m => m.Category.ToLower() == category);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            menuItems = menuItems.Where(m =>
                EF.Functions.Like(m.Name, $"%{term}%") ||
                EF.Functions.Like(m.Description, $"%{term}%"));
        }

        if (query.IsAvailable.HasValue)
        {
            menuItems = menuItems.Where(m => m.IsAvailable == query.IsAvailable.Value);
        }

        var descending = string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        menuItems = query.SortBy switch
        {
            // SQLite stores decimal as text; cast to REAL so price ordering is numeric
            // (for example 9.99 < 20.5 < 100) instead of lexicographic.
            "price" => descending
                ? menuItems.OrderByDescending(m => (double)m.Price).ThenBy(m => m.Name)
                : menuItems.OrderBy(m => (double)m.Price).ThenBy(m => m.Name),
            "category" => descending
                ? menuItems.OrderByDescending(m => m.Category).ThenBy(m => m.Name)
                : menuItems.OrderBy(m => m.Category).ThenBy(m => m.Name),
            "createdAt" => descending
                ? menuItems.OrderByDescending(m => m.CreatedAtUtc)
                : menuItems.OrderBy(m => m.CreatedAtUtc),
            _ => descending
                ? menuItems.OrderByDescending(m => m.Name)
                : menuItems.OrderBy(m => m.Name)
        };

        var totalCount = await menuItems.CountAsync(cancellationToken);
        var items = await menuItems
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(m => new MenuItemDTO(
                m.Id,
                m.RestaurantId,
                m.Restaurant.Name,
                m.Name,
                m.Description,
                m.Price,
                m.Price * 1.15m,
                m.Category,
                m.IsAvailable,
                m.CreatedAtUtc,
                m.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        // Round after materialization because SQLite cannot translate Math.Round reliably.
        items = items
            .Select(i => i with { PriceWithVat = Math.Round(i.PriceWithVat, 2) })
            .ToList();

        return new PaginatedResult<MenuItemDTO>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<MenuItemDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await context.MenuItems
            .AsNoTracking()
            .Include(m => m.Restaurant)
            .Where(m => m.Id == id && !m.IsDeleted)
            .Select(m => m.ToMenuItemDTO())
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<MenuItemDTO>> CreateAsync(
        CreateMenuItemDTO request,
        CancellationToken cancellationToken = default)
    {
        var restaurantExists = await context.Restaurants
            .AnyAsync(r => r.Id == request.RestaurantId && !r.IsDeleted, cancellationToken);

        if (!restaurantExists)
        {
            return Result<MenuItemDTO>.Failure(
                "RestaurantNotFound",
                $"Restaurant with ID {request.RestaurantId} was not found.",
                404);
        }

        var name = request.Name.Trim();
        var duplicate = await context.MenuItems.AnyAsync(
            m => m.RestaurantId == request.RestaurantId && !m.IsDeleted && m.Name.ToLower() == name.ToLower(),
            cancellationToken);

        if (duplicate)
        {
            return Result<MenuItemDTO>.Failure(
                "MenuItemExists",
                $"Restaurant {request.RestaurantId} already has a menu item named '{name}'.",
                409);
        }

        var menuItem = new MenuItem
        {
            RestaurantId = request.RestaurantId,
            Name = name,
            Description = request.Description.Trim(),
            Price = request.Price,
            Category = request.Category.Trim(),
            IsAvailable = request.IsAvailable,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        context.MenuItems.Add(menuItem);
        await context.SaveChangesAsync(cancellationToken);

        var created = await GetByIdAsync(menuItem.Id, cancellationToken);
        return Result<MenuItemDTO>.Success(created!);
    }

    public async Task<Result<MenuItemDTO>> UpdateAsync(
        int id,
        UpdateMenuItemDTO request,
        CancellationToken cancellationToken = default)
    {
        var menuItem = await context.MenuItems
            .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted, cancellationToken);

        if (menuItem is null)
        {
            return Result<MenuItemDTO>.Failure("MenuItemNotFound", $"Menu item with ID {id} was not found.", 404);
        }

        var name = request.Name.Trim();
        var duplicate = await context.MenuItems.AnyAsync(
            m => m.Id != id &&
                 m.RestaurantId == menuItem.RestaurantId &&
                 !m.IsDeleted &&
                 m.Name.ToLower() == name.ToLower(),
            cancellationToken);

        if (duplicate)
        {
            return Result<MenuItemDTO>.Failure(
                "MenuItemExists",
                $"Restaurant {menuItem.RestaurantId} already has a menu item named '{name}'.",
                409);
        }

        menuItem.Name = name;
        menuItem.Description = request.Description.Trim();
        menuItem.Price = request.Price;
        menuItem.Category = request.Category.Trim();
        menuItem.IsAvailable = request.IsAvailable;
        menuItem.UpdatedAtUtc = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        var updated = await GetByIdAsync(id, cancellationToken);
        return Result<MenuItemDTO>.Success(updated!);
    }

    public async Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var menuItem = await context.MenuItems
            .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted, cancellationToken);

        if (menuItem is null)
        {
            return Result<bool>.Failure("MenuItemNotFound", $"Menu item with ID {id} was not found.", 404);
        }

        menuItem.IsDeleted = true;
        menuItem.IsAvailable = false;
        menuItem.UpdatedAtUtc = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
