using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Invitations.Dtos;

namespace Identity.Application.Features.Invitations.Queries.ListInvitations;

public record ListInvitationsQuery : IQuery<IReadOnlyList<InvitationDto>>;
