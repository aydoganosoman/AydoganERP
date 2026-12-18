using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Shared.Application.Abstractions;
using Shared.Application.Models;
using Shared.Domain.Entities;

namespace Shared.Application.Folders;

public record CreateFolderCommand(string Name, Guid? ParentId, bool IsActive = true) : IRequest<FolderDto>, ISharedRequest;

public record UpdateFolderCommand(Guid Id, string Name, Guid? ParentId, bool IsActive = true) : IRequest<FolderDto>, ISharedRequest;

public record DeleteFolderCommand(Guid Id) : IRequest<bool>, ISharedRequest;

public class CreateFolderValidator : AbstractValidator<CreateFolderCommand>
{
    public CreateFolderValidator() { RuleFor(c => c.Name).NotEmpty().MaximumLength(200); }
}

public class UpdateFolderValidator : AbstractValidator<UpdateFolderCommand>
{
    public UpdateFolderValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
        RuleFor(c => c.ParentId).NotEqual(c => c.Id).WithMessage("Klasör kendi üst klasörü olamaz.");
    }
}

public class CreateFolderHandler(ISharedDbContext db) : IRequestHandler<CreateFolderCommand, FolderDto>
{
    public async Task<FolderDto> Handle(CreateFolderCommand request, CancellationToken cancellationToken)
    {
        var entity = new Folder(Guid.NewGuid(), request.Name, request.ParentId, request.IsActive);
        db.Folders.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return FolderDto.From(entity);
    }
}

public class UpdateFolderHandler(ISharedDbContext db) : IRequestHandler<UpdateFolderCommand, FolderDto>
{
    public async Task<FolderDto> Handle(UpdateFolderCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.Folders.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı klasör bulunamadı.");
        entity.Update(request.Name, request.ParentId, request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        return FolderDto.From(entity);
    }
}

public class DeleteFolderHandler(ISharedDbContext db) : IRequestHandler<DeleteFolderCommand, bool>
{
    public async Task<bool> Handle(DeleteFolderCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.Folders.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı klasör bulunamadı.");
        db.Folders.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
