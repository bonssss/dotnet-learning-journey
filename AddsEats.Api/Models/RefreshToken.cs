using System.ComponentModel.DataAnnotations.Schema;

namespace AddsEats.Api.Models;

/// <summary>
/// A rotating refresh token. Only a hash of the token is stored.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    /// <summary>
    /// SHA-256 hash of the raw refresh token. The raw value never touches the database.
    /// </summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? RevokedAtUtc { get; set; }

    public string? ReplacedByTokenHash { get; set; }

    [NotMapped]
    public bool IsRevoked => RevokedAtUtc is not null;

    [NotMapped]
    public bool IsActive => RevokedAtUtc is null && DateTime.UtcNow < ExpiresAtUtc;
}
