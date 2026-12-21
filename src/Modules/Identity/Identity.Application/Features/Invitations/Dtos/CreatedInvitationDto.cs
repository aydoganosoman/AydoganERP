namespace Identity.Application.Features.Invitations.Dtos;

/// <summary>The token is shown once here; only its hash is stored.</summary>
public record CreatedInvitationDto(Guid Id, string Email, DateTime ExpiresAt, string Token);
