using AddsEats.Api.DTOs;
using AddsEats.Api.Models;

namespace AddsEats.Api.Mappers;

public static class UserMapper
{
    public static UserProfileDTO ToUserProfileDTO(this User user)
    {
        return new UserProfileDTO(
            user.Id,
            user.FullName,
            user.Email,
            user.PhoneNumber,
            user.Role,
            user.IsVerified,
            user.CreatedAtUtc);
    }
}
