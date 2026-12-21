using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Groups.Dtos;

namespace Shared.Application.Features.Groups.Queries.GetGroupById;

public record GetGroupByIdQuery(Guid Id) : IQuery<GroupDto>, ISharedRequest;
