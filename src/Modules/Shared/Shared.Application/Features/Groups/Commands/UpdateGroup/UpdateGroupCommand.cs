using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Groups.Dtos;
using Shared.Domain.Entities;

namespace Shared.Application.Features.Groups.Commands.UpdateGroup;

public record UpdateGroupCommand(
    Guid Id,
    string Name,
    string? Description,
    UsageArea UsageArea = UsageArea.None,
    bool IsActive = true) : ICommand<GroupDto>, ISharedRequest;
