using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AddsEats.Api.Common;
using AddsEats.Api.Configurarions;
using AddsEats.Api.Data;
using AddsEats.Api.DTOs;
using AddsEats.Api.Mappers;
using AddsEats.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AddsEats.Api.Services;

/// <summary>
/// Issues JWT access tokens and rotating refresh tokens, and owns the
/// register/login/refresh/logout/change-password flows.
/// </summary>
public class AuthService(
    AppDbContext context,
    IPasswordHasher<User> passwordHasher,
    IOptions<JwtOptions> jwtOptions)
{
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    public async Task<Result<AuthResponseDTO>> RegisterAsync(
        RegisterDTO request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var phone = request.PhoneNumber.Trim();

        if (await context.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return Result<AuthResponseDTO>.Failure("EmailInUse", "That email address is already registered.", 409);
        }

        if (await context.Users.AnyAsync(u => u.PhoneNumber == phone, cancellationToken))
        {
            return Result<AuthResponseDTO>.Failure("PhoneInUse", "That phone number is already registered.", 409);
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = phone,
            Role = Constants.Roles.Customer,
            IsVerified = false,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        context.Users.Add(user);
        await context.SaveChangesAsync(cancellationToken);

        var response = IssueTokens(user);
        await context.SaveChangesAsync(cancellationToken);
        return Result<AuthResponseDTO>.Success(response);
    }

    public async Task<Result<AuthResponseDTO>> LoginAsync(
        LoginDTO request,
        CancellationToken cancellationToken = default)
    {
        var phone = request.PhoneNumber.Trim();
        var user = await context.Users.FirstOrDefaultAsync(u => u.PhoneNumber == phone, cancellationToken);
        if (user is null)
        {
            return Result<AuthResponseDTO>.Failure(
                "InvalidCredentials",
                "Invalid phone number or password.",
                401);
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return Result<AuthResponseDTO>.Failure(
                "InvalidCredentials",
                "Invalid phone number or password.",
                401);
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            user.UpdatedAtUtc = DateTime.UtcNow;
        }

        var response = IssueTokens(user);
        await context.SaveChangesAsync(cancellationToken);
        return Result<AuthResponseDTO>.Success(response);
    }

    public async Task<Result<AuthResponseDTO>> RefreshAsync(
        string rawRefreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return Result<AuthResponseDTO>.Failure("InvalidRefreshToken", "A refresh token is required.", 401);
        }

        var hash = HashRefreshToken(rawRefreshToken);
        var stored = await context.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null)
        {
            return Result<AuthResponseDTO>.Failure("InvalidRefreshToken", "The refresh token is invalid.", 401);
        }

        if (stored.RevokedAtUtc is not null)
        {
            // Token reuse likely means the token was stolen. Revoke the whole family.
            var activeTokens = await context.RefreshTokens
                .Where(t => t.UserId == stored.UserId && t.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAtUtc = DateTime.UtcNow;
            }

            await context.SaveChangesAsync(cancellationToken);
            return Result<AuthResponseDTO>.Failure(
                "RefreshTokenReused",
                "The refresh token was already used. Sign in again.",
                401);
        }

        if (stored.ExpiresAtUtc <= DateTime.UtcNow)
        {
            stored.RevokedAtUtc = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);
            return Result<AuthResponseDTO>.Failure("RefreshTokenExpired", "The refresh token has expired.", 401);
        }

        var response = IssueTokens(stored.User, stored);
        await context.SaveChangesAsync(cancellationToken);
        return Result<AuthResponseDTO>.Success(response);
    }

    public async Task LogoutAsync(string rawRefreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return;
        }

        var hash = HashRefreshToken(rawRefreshToken);
        var stored = await context.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (stored is null || stored.RevokedAtUtc is not null)
        {
            return;
        }

        stored.RevokedAtUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result<bool>> ChangePasswordAsync(
        int userId,
        ChangePasswordDTO request,
        CancellationToken cancellationToken = default)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return Result<bool>.Failure("UserNotFound", "The user was not found.", 404);
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            return Result<bool>.Failure("InvalidPassword", "The current password is incorrect.", 400);
        }

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.UpdatedAtUtc = DateTime.UtcNow;

        // Changing a password logs the user out everywhere.
        var activeTokens = await context.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = DateTime.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }

    private AuthResponseDTO IssueTokens(User user, RefreshToken? replaces = null)
    {
        var accessExpiresAt = DateTime.UtcNow.AddMinutes(_jwtOptions.ExpiryMinutes);
        var accessToken = CreateAccessToken(user, accessExpiresAt);

        var (rawRefreshToken, refreshHash, refreshExpiresAt) = CreateRefreshToken();
        context.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAtUtc = refreshExpiresAt,
            CreatedAtUtc = DateTime.UtcNow
        });

        if (replaces is not null)
        {
            replaces.RevokedAtUtc = DateTime.UtcNow;
            replaces.ReplacedByTokenHash = refreshHash;
        }

        return new AuthResponseDTO
        {
            AccessToken = accessToken,
            RefreshToken = rawRefreshToken,
            AccessTokenExpiresAtUtc = accessExpiresAt,
            RefreshTokenExpiresAtUtc = refreshExpiresAt,
            User = user.ToUserProfileDTO()
        };
    }

    private string CreateAccessToken(User user, DateTime expiresAt)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("IsVerified", user.IsVerified ? "true" : "false")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private (string RawToken, string Hash, DateTime ExpiresAtUtc) CreateRefreshToken()
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var hash = HashRefreshToken(raw);
        var expiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenExpiryDays);
        return (raw, hash, expiresAt);
    }

    private static string HashRefreshToken(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
