using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Groups.Dtos;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Application.Features.Groups.Queries.ListGroups;

/// <param name="Active">Only active (true) or only passive (false) groups; all when null.</param>
/// <param name="Usage">Only groups offered there: unmarked ones and those marked for it.</param>
public record ListGroupsQuery(bool? Active = null, UsageArea? Usage = null) : IQuery<IReadOnlyList<GroupDto>>, ISharedRequest;
