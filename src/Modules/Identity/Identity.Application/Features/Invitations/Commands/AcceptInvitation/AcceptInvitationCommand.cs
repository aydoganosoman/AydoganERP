using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Invitations.Dtos;

namespace Identity.Application.Features.Invitations.Commands.AcceptInvitation;

public record AcceptInvitationCommand(string Token, string Password) : ICommand<AcceptedInvitationDto>;
