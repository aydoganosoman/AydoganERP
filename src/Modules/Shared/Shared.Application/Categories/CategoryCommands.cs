using BuildingBlocks.Application.Messaging;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Models;
using Shared.Domain.Entities;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Shared.Application.Categories;

/// <param name="GroupId">The group whose usage area decides where the category is offered; everywhere when null.</param>
public record CreateCategoryCommand(string Name, string? Description, Guid? ParentId, Guid? GroupId = null, bool IsActive = true)
    : IRequest<CategoryDto>,
        ISharedRequest;

public record UpdateCategoryCommand(
    Guid Id,
    string Name,
    string? Description,
    Guid? ParentId,
    Guid? GroupId = null,
    bool IsActive = true
) : IRequest<CategoryDto>, ISharedRequest;

public record DeleteCategoryCommand(Guid Id) : IRequest<bool>, ISharedRequest;

public class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
    }
}

public class UpdateCategoryValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.ParentId).NotEqual(c => c.Id).WithMessage("Kategori kendi üst kategorisi olamaz.");
    }
}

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

public class CreateCategoryHandler(ISharedDbContext db) : IRequestHandler<CreateCategoryCommand, CategoryDto>
{
    public async Task<CategoryDto> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        await CategoryGroups.EnsureExistsAsync(db, request.GroupId, cancellationToken);
        var entity = new Category(
            Guid.NewGuid(),
            request.Name,
            request.Description,
            request.ParentId,
            request.GroupId,
            request.IsActive
        );
        db.Categories.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return CategoryDto.From(entity);
    }
}

public class UpdateCategoryHandler(ISharedDbContext db) : IRequestHandler<UpdateCategoryCommand, CategoryDto>
{
    public async Task<CategoryDto> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Categories.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı kategori bulunamadı.");
        await CategoryGroups.EnsureExistsAsync(db, request.GroupId, cancellationToken);
        entity.Update(request.Name, request.Description, request.ParentId, request.GroupId, request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        return CategoryDto.From(entity);
    }
}

public class DeleteCategoryHandler(ISharedDbContext db) : IRequestHandler<DeleteCategoryCommand, bool>
{
    public async Task<bool> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Categories.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı kategori bulunamadı.");
        db.Categories.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
