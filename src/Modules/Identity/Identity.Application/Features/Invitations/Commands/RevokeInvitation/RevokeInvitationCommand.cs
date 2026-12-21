using BuildingBlocks.Application.Messaging;

namespace Identity.Application.Features.Invitations.Commands.RevokeInvitation;

public record RevokeInvitationCommand(Guid Id) : ICommand<bool>;
