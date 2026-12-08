using AddsEats.Api.Common;
using AddsEats.Api.DTOs;

namespace AddsEats.Api.Services.RestaurantServices;

public interface IRestaurantServices
{
    Task<PaginatedResult<RestaurantDTO>> GetAllAsync(
        RestaurantQuery query,
        CancellationToken cancellationToken = default);

    Task<RestaurantDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<List<MenuItemDTO>?> GetMenuAsync(int restaurantId, CancellationToken cancellationToken = default);

    Task<List<RestaurantDTO>> GetActiveAsync(CancellationToken cancellationToken = default);

    Task<Result<RestaurantDTO>> CreateAsync(
        CreateRestaurantDTO request,
        CancellationToken cancellationToken = default);

    Task<Result<RestaurantDTO>> UpdateAsync(
        int id,
        UpdateRestaurantDTO request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
