namespace AddsEats.Api.DTOs;

/// <summary>
/// Public user representation. Password hashes are never exposed.
/// </summary>
public record UserProfileDTO(
    int Id,
    string FullName,
    string Email,
    string PhoneNumber,
    string Role,
    bool IsVerified,
    DateTime CreatedAtUtc);
