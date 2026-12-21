using Identity.Application.Common;

namespace Identity.Application.Features.Invitations.Dtos;

public record InvitationDto(Guid Id, string Email, DateTime ExpiresAt, IReadOnlyList<RoleAssignment> Assignments);
