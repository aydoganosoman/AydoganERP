using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Groups.Dtos;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Application.Features.Groups.Commands.CreateGroup;

/// <param name="UsageArea">Where the group's categories are offered (flags); None for everywhere.</param>
public record CreateGroupCommand(string Name, string? Description, UsageArea UsageArea = UsageArea.None, bool IsActive = true)
    : ICommand<GroupDto>, ISharedRequest;
