using BuildingBlocks.Application.Messaging;
using Identity.Application.Common;
using Identity.Application.Features.Invitations.Dtos;

namespace Identity.Application.Features.Invitations.Commands.InviteUser;

public record InviteUserCommand(string Email, IReadOnlyList<RoleAssignment> Assignments) : ICommand<CreatedInvitationDto>;
