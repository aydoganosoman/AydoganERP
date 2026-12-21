using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;

namespace Shared.Application.Features.Groups.Commands.DeleteGroup;

public record DeleteGroupCommand(Guid Id) : ICommand<bool>, ISharedRequest;
