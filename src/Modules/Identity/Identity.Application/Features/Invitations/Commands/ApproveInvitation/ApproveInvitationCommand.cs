using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Invitations.Dtos;

namespace Identity.Application.Features.Invitations.Commands.ApproveInvitation;

public sealed record ApproveInvitationCommand(Guid Id, string? Password = null) : ICommand<AcceptedInvitationDto>;
