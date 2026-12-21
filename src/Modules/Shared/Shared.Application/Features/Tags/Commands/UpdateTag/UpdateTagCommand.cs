using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Tags.Dtos;

namespace Shared.Application.Features.Tags.Commands.UpdateTag;

public record UpdateTagCommand(Guid Id, string Name, string? Color) : ICommand<TagDto>, ISharedRequest;
