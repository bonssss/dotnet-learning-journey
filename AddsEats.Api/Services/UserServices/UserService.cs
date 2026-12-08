using AddsEats.Api.Common;
using AddsEats.Api.Constants;
using AddsEats.Api.Data;
using AddsEats.Api.DTOs;
using AddsEats.Api.Mappers;
using AddsEats.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AddsEats.Api.Services.UserServices;

/// <summary>
/// Persisted user store and profile/admin operations.
/// </summary>
public class UserService(AppDbContext context, IPasswordHasher<User> passwordHasher)
{
    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default) =>
        context.Users.FirstOrDefaultAsync(u => u.PhoneNumber == phoneNumber.Trim(), cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        context.Users.FirstOrDefaultAsync(u => u.Email == email.Trim().ToLowerInvariant(), cancellationToken);

    public Task<bool> EmailExistsAsync(
        string email,
        int? excludingUserId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return context.Users.AnyAsync(
            u => u.Email == normalized && (excludingUserId == null || u.Id != excludingUserId),
            cancellationToken);
    }

    public Task<bool> PhoneExistsAsync(
        string phoneNumber,
        int? excludingUserId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = phoneNumber.Trim();
        return context.Users.AnyAsync(
            u => u.PhoneNumber == normalized && (excludingUserId == null || u.Id != excludingUserId),
            cancellationToken);
    }

    public async Task<User> CreateAsync(
        string fullName,
        string email,
        string phoneNumber,
        string password,
        string role = Roles.Customer,
        bool isVerified = false,
        CancellationToken cancellationToken = default)
    {
        var user = new User
        {
            FullName = fullName.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            PhoneNumber = phoneNumber.Trim(),
            Role = role,
            IsVerified = isVerified,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, password);

        context.Users.Add(user);
        await context.SaveChangesAsync(cancellationToken);
        return user;
    }

    public async Task<Result<UserProfileDTO>> UpdateProfileAsync(
        int userId,
        UpdateProfileDTO request,
        CancellationToken cancellationToken = default)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return Result<UserProfileDTO>.Failure("UserNotFound", "The user was not found.", 404);
        }

        if (await EmailExistsAsync(request.Email, userId, cancellationToken))
        {
            return Result<UserProfileDTO>.Failure("EmailInUse", "That email address is already in use.", 409);
        }

        if (await PhoneExistsAsync(request.PhoneNumber, userId, cancellationToken))
        {
            return Result<UserProfileDTO>.Failure("PhoneInUse", "That phone number is already in use.", 409);
        }

        user.FullName = request.FullName.Trim();
        user.Email = request.Email.Trim().ToLowerInvariant();
        user.PhoneNumber = request.PhoneNumber.Trim();
        user.UpdatedAtUtc = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return Result<UserProfileDTO>.Success(user.ToUserProfileDTO());
    }

    public async Task<Result<UserProfileDTO>> SetVerificationAsync(
        int userId,
        bool isVerified,
        CancellationToken cancellationToken = default)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return Result<UserProfileDTO>.Failure("UserNotFound", "The user was not found.", 404);
        }

        user.IsVerified = isVerified;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        return Result<UserProfileDTO>.Success(user.ToUserProfileDTO());
    }

    public async Task<Result<UserProfileDTO>> SetRoleAsync(
        int userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var normalizedRole = Roles.All.FirstOrDefault(
            r => string.Equals(r, role.Trim(), StringComparison.OrdinalIgnoreCase));

        if (normalizedRole is null)
        {
            return Result<UserProfileDTO>.Failure(
                "InvalidRole",
                $"Role must be one of: {string.Join(", ", Roles.All)}.",
                400);
        }

        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return Result<UserProfileDTO>.Failure("UserNotFound", "The user was not found.", 404);
        }

        user.Role = normalizedRole;
        user.UpdatedAtUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        return Result<UserProfileDTO>.Success(user.ToUserProfileDTO());
    }

    public async Task<PaginatedResult<UserProfileDTO>> GetUsersAsync(
        UserQuery query,
        CancellationToken cancellationToken = default)
    {
        var users = context.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            users = users.Where(u =>
                EF.Functions.Like(u.FullName, $"%{term}%") ||
                EF.Functions.Like(u.Email, $"%{term}%") ||
                EF.Functions.Like(u.PhoneNumber, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var role = query.Role.Trim();
            users = users.Where(u => u.Role == role);
        }

        if (query.IsVerified.HasValue)
        {
            users = users.Where(u => u.IsVerified == query.IsVerified.Value);
        }

        var totalCount = await users.CountAsync(cancellationToken);
        var items = await users
            .OrderBy(u => u.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => u.ToUserProfileDTO())
            .ToListAsync(cancellationToken);

        return new PaginatedResult<UserProfileDTO>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }
}
