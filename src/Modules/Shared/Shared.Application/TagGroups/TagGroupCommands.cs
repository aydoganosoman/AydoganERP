using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Application.Models;
using Shared.Domain.Entities;

namespace Shared.Application.TagGroups;

/// <param name="UsageArea">Where the group's tags are offered (flags); None for everywhere.</param>
public record CreateTagGroupCommand(string Name, UsageArea UsageArea = UsageArea.None, bool IsActive = true)
    : IRequest<TagGroupDto>,
        ISharedRequest;

public record UpdateTagGroupCommand(Guid Id, string Name, UsageArea UsageArea = UsageArea.None, bool IsActive = true)
    : IRequest<TagGroupDto>,
        ISharedRequest;

public record DeleteTagGroupCommand(Guid Id) : IRequest<bool>, ISharedRequest;

public class CreateTagGroupValidator : AbstractValidator<CreateTagGroupCommand>
{
    public CreateTagGroupValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.UsageArea).Must(UsageAreas.IsValid).WithMessage("Bilinmeyen kullanım yeri.");
    }
}

public class UpdateTagGroupValidator : AbstractValidator<UpdateTagGroupCommand>
{
    public UpdateTagGroupValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.UsageArea).Must(UsageAreas.IsValid).WithMessage("Bilinmeyen kullanım yeri.");
    }
}

public class CreateTagGroupHandler(ISharedDbContext db) : IRequestHandler<CreateTagGroupCommand, TagGroupDto>
{
    public async Task<TagGroupDto> Handle(CreateTagGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = new TagGroup(Guid.NewGuid(), request.Name, request.UsageArea, request.IsActive);
        db.TagGroups.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return TagGroupDto.From(entity);
    }
}

public class UpdateTagGroupHandler(ISharedDbContext db) : IRequestHandler<UpdateTagGroupCommand, TagGroupDto>
{
    public async Task<TagGroupDto> Handle(UpdateTagGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.TagGroups.Include(tg => tg.Tags).FirstOrDefaultAsync(tg => tg.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı etiket grubu bulunamadı.");
        entity.Update(request.Name, request.UsageArea, request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        return TagGroupDto.From(entity);
    }
}

public class DeleteTagGroupHandler(ISharedDbContext db) : IRequestHandler<DeleteTagGroupCommand, bool>
{
    public async Task<bool> Handle(DeleteTagGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.TagGroups.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı etiket grubu bulunamadı.");
        db.TagGroups.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
