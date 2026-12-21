using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;

namespace Shared.Application.Features.TagGroups.Commands.DeleteTagGroup;

public record DeleteTagGroupCommand(Guid Id) : ICommand<bool>, ISharedRequest;
