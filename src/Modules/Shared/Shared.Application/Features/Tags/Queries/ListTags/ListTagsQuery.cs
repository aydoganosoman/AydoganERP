using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Tags.Dtos;

namespace Shared.Application.Features.Tags.Queries.ListTags;

public record ListTagsQuery(Guid? TagGroupId = null) : IQuery<IReadOnlyList<TagDto>>, ISharedRequest;
