using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Shared.Application.Abstractions;
using Shared.Application.Models;
using Shared.Domain.Entities;

namespace Shared.Application.Groups;

/// <param name="UsageArea">Where the group's categories are offered (flags); None for everywhere.</param>
public record CreateGroupCommand(string Name, string? Description, UsageArea UsageArea = UsageArea.None, bool IsActive = true)
    : IRequest<GroupDto>,
        ISharedRequest;

public record UpdateGroupCommand(
    Guid Id,
    string Name,
    string? Description,
    UsageArea UsageArea = UsageArea.None,
    bool IsActive = true
) : IRequest<GroupDto>, ISharedRequest;

public record DeleteGroupCommand(Guid Id) : IRequest<bool>, ISharedRequest;

public class CreateGroupValidator : AbstractValidator<CreateGroupCommand>
{
    public CreateGroupValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.UsageArea).Must(UsageAreas.IsValid).WithMessage("Bilinmeyen kullanım yeri.");
    }
}

public class UpdateGroupValidator : AbstractValidator<UpdateGroupCommand>
{
    public UpdateGroupValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.UsageArea).Must(UsageAreas.IsValid).WithMessage("Bilinmeyen kullanım yeri.");
    }
}

public class CreateGroupHandler(ISharedDbContext db) : IRequestHandler<CreateGroupCommand, GroupDto>
{
    public async Task<GroupDto> Handle(CreateGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = new Group(Guid.NewGuid(), request.Name, request.Description, request.UsageArea, request.IsActive);
        db.Groups.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return GroupDto.From(entity);
    }
}

public class UpdateGroupHandler(ISharedDbContext db) : IRequestHandler<UpdateGroupCommand, GroupDto>
{
    public async Task<GroupDto> Handle(UpdateGroupCommand request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Groups.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı grup bulunamadı.");
        entity.Update(request.Name, request.Description, request.UsageArea, request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        return GroupDto.From(entity);
    }
}

/// <summary>The group's categories are left without a group (the database sets it to null).</summary>
public class DeleteGroupHandler(ISharedDbContext db) : IRequestHandler<DeleteGroupCommand, bool>
{
    public async Task<bool> Handle(DeleteGroupCommand request, CancellationToken cancellationToken)
    {
        var entity =
            await db.Groups.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı grup bulunamadı.");
        db.Groups.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
