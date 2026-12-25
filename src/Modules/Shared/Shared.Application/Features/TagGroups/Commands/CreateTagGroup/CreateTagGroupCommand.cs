using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.TagGroups.Dtos;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Application.Features.TagGroups.Commands.CreateTagGroup;

public record CreateTagGroupCommand(string Name, UsageArea UsageArea = UsageArea.None, bool IsActive = true)
    : ICommand<TagGroupDto>, ISharedRequest;
