using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Shared.Application.Abstractions;
using Shared.Application.Models;
using Shared.Domain.Entities;

namespace Shared.Application.TagGroups;

public record CreateTagGroupCommand(string Name) : IRequest<TagGroupDto>, ISharedRequest;

public record UpdateTagGroupCommand(Guid Id, string Name) : IRequest<TagGroupDto>, ISharedRequest;

public record DeleteTagGroupCommand(Guid Id) : IRequest<bool>, ISharedRequest;

public class CreateTagGroupValidator : AbstractValidator<CreateTagGroupCommand>
{
    public CreateTagGroupValidator() { RuleFor(c => c.Name).NotEmpty().MaximumLength(100); }
}

public class UpdateTagGroupValidator : AbstractValidator<UpdateTagGroupCommand>
{
    public UpdateTagGroupValidator() { RuleFor(c => c.Name).NotEmpty().MaximumLength(100); }
}

public class CreateTagGroupHandler(ISharedDbContext db) : IRequestHandler<CreateTagGroupCommand, TagGroupDto>
{
    public async Task<TagGroupDto> Handle(CreateTagGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = new TagGroup(Guid.NewGuid(), request.Name);
        db.TagGroups.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return TagGroupDto.From(entity);
    }
}

public class UpdateTagGroupHandler(ISharedDbContext db) : IRequestHandler<UpdateTagGroupCommand, TagGroupDto>
{
    public async Task<TagGroupDto> Handle(UpdateTagGroupCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.TagGroups.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı etiket grubu bulunamadı.");
        entity.Update(request.Name);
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
