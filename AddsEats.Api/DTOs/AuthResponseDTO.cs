namespace AddsEats.Api.DTOs;

/// <summary>
/// Access and refresh tokens returned by register, login, and refresh.
/// </summary>
public class AuthResponseDTO
{
    public string AccessToken { get; set; } = string.Empty;

    public string RefreshToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    public DateTime AccessTokenExpiresAtUtc { get; set; }

    public DateTime RefreshTokenExpiresAtUtc { get; set; }

    public UserProfileDTO User { get; set; } = null!;
}
