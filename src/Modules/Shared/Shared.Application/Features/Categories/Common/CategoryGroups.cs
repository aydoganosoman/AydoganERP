using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Shared.Application.Features.Categories.Common;

internal static class CategoryGroups
{
    public static async Task EnsureExistsAsync(ISharedDbContext db, Guid? groupId, CancellationToken cancellationToken)
    {
        if (groupId is { } id && !await db.Groups.AnyAsync(g => g.Id == id, cancellationToken))
        {
            throw new ValidationException(new[] { new ValidationFailure("GroupId", "Seçilen grup bulunamadı.") });
        }
    }
}
