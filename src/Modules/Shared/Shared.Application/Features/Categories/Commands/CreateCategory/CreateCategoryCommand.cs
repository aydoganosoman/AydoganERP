using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Categories.Dtos;

namespace Shared.Application.Features.Categories.Commands.CreateCategory;

/// <param name="GroupId">The group whose usage area decides where the category is offered; everywhere when null.</param>
public record CreateCategoryCommand(string Name, string? Description, Guid? ParentId, Guid? GroupId = null, bool IsActive = true)
    : ICommand<CategoryDto>, ISharedRequest;
