using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Tags.Dtos;

namespace Shared.Application.Features.Tags.Commands.CreateTag;

public record CreateTagCommand(string Name, Guid TagGroupId, string? Color = null) : ICommand<TagDto>, ISharedRequest;
