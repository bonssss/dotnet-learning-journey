namespace AddsEats.Api.DTOs;

/// <summary>
/// Returned after an email is handed to the sender. <see cref="FileName"/> identifies
/// the draft in the outbox for the development sender.
/// </summary>
public record EmailDraftResponseDTO(string FileName);
