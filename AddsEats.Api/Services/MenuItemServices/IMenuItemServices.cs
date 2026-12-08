using AddsEats.Api.Common;
using AddsEats.Api.DTOs;

namespace AddsEats.Api.Services.MenuItemServices;

public interface IMenuItemServices
{
    Task<PaginatedResult<MenuItemDTO>> GetAllAsync(
        MenuItemQuery query,
        CancellationToken cancellationToken = default);

    Task<MenuItemDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Result<MenuItemDTO>> CreateAsync(
        CreateMenuItemDTO request,
        CancellationToken cancellationToken = default);

    Task<Result<MenuItemDTO>> UpdateAsync(
        int id,
        UpdateMenuItemDTO request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
