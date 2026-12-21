using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Categories.Dtos;

namespace Shared.Application.Features.Categories.Commands.UpdateCategory;

public record UpdateCategoryCommand(
    Guid Id,
    string Name,
    string? Description,
    Guid? ParentId,
    Guid? GroupId = null,
    bool IsActive = true) : ICommand<CategoryDto>, ISharedRequest;
