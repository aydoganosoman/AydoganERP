using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;

namespace Shared.Application.Features.Tags.Commands.DeleteTag;

public record DeleteTagCommand(Guid Id) : ICommand<bool>, ISharedRequest;
