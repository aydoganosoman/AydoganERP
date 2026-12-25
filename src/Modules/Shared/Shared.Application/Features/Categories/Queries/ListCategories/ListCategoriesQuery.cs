using BuildingBlocks.Application.Messaging;
using Shared.Application.Abstractions;
using Shared.Application.Features.Categories.Dtos;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Application.Features.Categories.Queries.ListCategories;

/// <param name="Active">Only active (true) or only passive (false) categories; all when null.</param>
/// <param name="Usage">
/// Only categories offered there: those without a group, or whose group is unmarked or marked for it.
/// </param>
public record ListCategoriesQuery(bool? Active = null, UsageArea? Usage = null)
    : IQuery<IReadOnlyList<CategoryDto>>, ISharedRequest;
