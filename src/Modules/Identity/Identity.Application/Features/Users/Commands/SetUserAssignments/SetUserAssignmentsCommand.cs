using BuildingBlocks.Application.Messaging;
using Identity.Application.Common;

namespace Identity.Application.Features.Users.Commands.SetUserAssignments;

public record SetUserAssignmentsCommand(Guid UserId, IReadOnlyList<RoleAssignment> Assignments) : ICommand<bool>;
