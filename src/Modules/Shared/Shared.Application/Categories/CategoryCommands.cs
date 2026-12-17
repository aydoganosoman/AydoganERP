using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Shared.Application.Abstractions;
using Shared.Application.Models;
using Shared.Domain.Entities;

namespace Shared.Application.Categories;

public record CreateCategoryCommand(string Name, string? Description, Guid? ParentId)
    : IRequest<CategoryDto>, ISharedRequest;

public record UpdateCategoryCommand(Guid Id, string Name, string? Description, Guid? ParentId)
    : IRequest<CategoryDto>, ISharedRequest;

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
    }
}

public class CreateCategoryHandler(ISharedDbContext db) : IRequestHandler<CreateCategoryCommand, CategoryDto>
{
    public async Task<CategoryDto> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        var entity = new Category(Guid.NewGuid(), request.Name, request.Description, request.ParentId);
        db.Categories.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return CategoryDto.From(entity);
    }
}

public class UpdateCategoryHandler(ISharedDbContext db) : IRequestHandler<UpdateCategoryCommand, CategoryDto>
{
    public async Task<CategoryDto> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.Categories.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı kategori bulunamadı.");
        entity.Update(request.Name, request.Description, request.ParentId);
        await db.SaveChangesAsync(cancellationToken);
        return CategoryDto.From(entity);
    }
}

public class DeleteCategoryHandler(ISharedDbContext db) : IRequestHandler<DeleteCategoryCommand, bool>
{
    public async Task<bool> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.Categories.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı kategori bulunamadı.");
        db.Categories.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
