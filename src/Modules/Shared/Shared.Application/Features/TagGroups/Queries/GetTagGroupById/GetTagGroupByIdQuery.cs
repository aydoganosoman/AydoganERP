using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.TagGroups.Dtos;

namespace Shared.Application.Features.TagGroups.Queries.GetTagGroupById;

public record GetTagGroupByIdQuery(Guid Id) : IQuery<TagGroupDto>, ISharedRequest;
