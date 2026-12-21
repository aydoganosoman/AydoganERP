using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.TagGroups.Dtos;
using Shared.Domain.Entities;

namespace Shared.Application.Features.TagGroups.Queries.ListTagGroups;

public record ListTagGroupsQuery(bool? Active = null, UsageArea? Usage = null) : IQuery<IReadOnlyList<TagGroupDto>>, ISharedRequest;
