using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.TagGroups.Dtos;
using Shared.Domain.Entities;

namespace Shared.Application.Features.TagGroups.Commands.UpdateTagGroup;

public record UpdateTagGroupCommand(Guid Id, string Name, UsageArea UsageArea = UsageArea.None, bool IsActive = true)
    : ICommand<TagGroupDto>, ISharedRequest;
