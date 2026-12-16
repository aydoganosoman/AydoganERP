using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Shared.Application.Abstractions;
using Shared.Application.Models;
using Shared.Domain.Entities;

namespace Shared.Application.Tags;

public record CreateTagCommand(string Name, Guid TagGroupId, string? Color = null)
    : IRequest<TagDto>, ISharedRequest;

public record UpdateTagCommand(Guid Id, string Name, string? Color)
    : IRequest<TagDto>, ISharedRequest;

public record DeleteTagCommand(Guid Id) : IRequest<bool>, ISharedRequest;

public class CreateTagValidator : AbstractValidator<CreateTagCommand>
{
    public CreateTagValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.TagGroupId).NotEmpty();
        RuleFor(c => c.Color).Matches("^#[0-9A-Fa-f]{6}$").When(c => c.Color != null)
            .WithMessage("Color must be a valid hex color (#RRGGBB).");
    }
}

public class UpdateTagValidator : AbstractValidator<UpdateTagCommand>
{
    public UpdateTagValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.Color).Matches("^#[0-9A-Fa-f]{6}$").When(c => c.Color != null)
            .WithMessage("Color must be a valid hex color (#RRGGBB).");
    }
}

public class CreateTagHandler(ISharedDbContext db) : IRequestHandler<CreateTagCommand, TagDto>
{
    public async Task<TagDto> Handle(CreateTagCommand request, CancellationToken cancellationToken)
    {
        var tagGroupExists = await db.TagGroups.FindAsync([request.TagGroupId], cancellationToken)
            ?? throw new KeyNotFoundException($"TagGroup {request.TagGroupId} not found.");

        var entity = new Tag(Guid.NewGuid(), request.Name, request.TagGroupId, request.Color);
        db.Tags.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return TagDto.From(entity);
    }
}

public class UpdateTagHandler(ISharedDbContext db) : IRequestHandler<UpdateTagCommand, TagDto>
{
    public async Task<TagDto> Handle(UpdateTagCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.Tags.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"Tag {request.Id} not found.");
        entity.Update(request.Name, request.Color);
        await db.SaveChangesAsync(cancellationToken);
        return TagDto.From(entity);
    }
}

public class DeleteTagHandler(ISharedDbContext db) : IRequestHandler<DeleteTagCommand, bool>
{
    public async Task<bool> Handle(DeleteTagCommand request, CancellationToken cancellationToken)
    {
        var entity = await db.Tags.FindAsync([request.Id], cancellationToken)
            ?? throw new KeyNotFoundException($"Tag {request.Id} not found.");
        db.Tags.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
