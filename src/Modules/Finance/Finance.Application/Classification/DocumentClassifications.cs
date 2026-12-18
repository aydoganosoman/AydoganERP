using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Finance.Application.Classification;

/// <summary>A tag on a document as lists show it.</summary>
public record DocumentTagDto(Guid Id, string Name, string? Color, string GroupName);

/// <summary>The names of a document's category, folder and tags; ids the shared module no longer has are left out.</summary>
/// <param name="Category">The category's path, e.g. "Satış / Yurt içi".</param>
public record ClassificationLabelsDto(string? Category, string? Folder, IReadOnlyList<DocumentTagDto> Tags);

/// <summary>A document's classification after a change.</summary>
public record DocumentClassificationDto(Guid Id, Guid? CategoryId, Guid? FolderId, IReadOnlyList<Guid> TagIds);

/// <summary>Which kind of document a bulk classification is for.</summary>
public enum ClassifiedDocumentKind
{
    Invoice = 0,
    Despatch = 1,
}

/// <summary>Checks the chosen ids against the shared module and resolves names for lists.</summary>
public static class Classifications
{
    /// <summary>Most documents one bulk classification changes.</summary>
    public const int MaxBulk = 200;

    /// <summary>
    /// Fails with a validation error naming what the shared module does not have. Without the shared module (as in
    /// some tests) nothing is checked.
    /// </summary>
    public static async Task EnsureKnownAsync(
        IClassificationDirectory? directory,
        Guid? categoryId,
        Guid? folderId,
        IEnumerable<Guid>? tagIds,
        CancellationToken cancellationToken
    )
    {
        var tags = (tagIds ?? []).Where(t => t != Guid.Empty).Distinct().ToList();
        if (directory is null || (categoryId is null && folderId is null && tags.Count == 0))
        {
            return;
        }

        var options = await directory.GetAsync(null, cancellationToken);
        var failures = new List<ValidationFailure>();
        if (categoryId is { } category && category != Guid.Empty && options.Categories.All(c => c.Id != category))
        {
            failures.Add(new ValidationFailure("CategoryId", "Seçilen kategori bulunamadı."));
        }

        if (folderId is { } folder && folder != Guid.Empty && options.Folders.All(f => f.Id != folder))
        {
            failures.Add(new ValidationFailure("FolderId", "Seçilen klasör bulunamadı."));
        }

        var known = options.Tags.Select(t => t.Id).ToHashSet();
        if (tags.Any(t => !known.Contains(t)))
        {
            failures.Add(new ValidationFailure("TagIds", "Seçilen etiketlerden biri bulunamadı."));
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }
    }

    public static Task EnsureKnownAsync(
        IClassificationDirectory? directory,
        DocumentClassification classification,
        CancellationToken cancellationToken
    ) =>
        EnsureKnownAsync(directory, classification.CategoryId, classification.FolderId, classification.TagIds, cancellationToken);

    /// <summary>
    /// Reads the names once for a page of documents; null when none of them is classified or there is no shared module.
    /// </summary>
    public static async Task<ClassificationLabeler?> LabelerAsync(
        IClassificationDirectory? directory,
        bool anyClassified,
        CancellationToken cancellationToken
    ) =>
        directory is null || !anyClassified ? null : new ClassificationLabeler(await directory.GetAsync(null, cancellationToken));

    /// <summary>
    /// Parses a comma-separated id list from a query string ("a,b"); empty for null or blank. A malformed id is a
    /// validation error.
    /// </summary>
    public static IReadOnlyList<Guid> ParseIds(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var ids = new List<Guid>();
        foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Guid.TryParse(part, out var id))
            {
                throw new ValidationException(new[] { new ValidationFailure(name, $"'{part}' geçerli bir kimlik değil.") });
            }

            ids.Add(id);
        }

        return ids.Distinct().ToList();
    }
}

/// <summary>Turns a document's ids into the names lists show.</summary>
public sealed class ClassificationLabeler
{
    private readonly Dictionary<Guid, string> _categories;
    private readonly Dictionary<Guid, string> _folders;
    private readonly Dictionary<Guid, DocumentTagDto> _tags;

    public ClassificationLabeler(ClassificationOptions options)
    {
        _categories = options.Categories.ToDictionary(c => c.Id, c => c.Path);
        _folders = options.Folders.ToDictionary(f => f.Id, f => f.Path);
        _tags = options.Tags.ToDictionary(t => t.Id, t => new DocumentTagDto(t.Id, t.Name, t.Color, t.TagGroupName));
    }

    public ClassificationLabelsDto? Label(Guid? categoryId, Guid? folderId, IReadOnlyList<Guid> tagIds)
    {
        if (categoryId is null && folderId is null && tagIds.Count == 0)
        {
            return null;
        }

        return new ClassificationLabelsDto(
            categoryId is { } c ? _categories.GetValueOrDefault(c) : null,
            folderId is { } f ? _folders.GetValueOrDefault(f) : null,
            tagIds.Where(_tags.ContainsKey).Select(t => _tags[t]).ToList()
        );
    }
}

/// <summary>The categories, folders and tags offered on invoices and despatches.</summary>
public record GetDocumentClassificationOptionsQuery : IRequest<ClassificationOptions>, IFinanceRequest;

public class GetDocumentClassificationOptionsHandler
    : IRequestHandler<GetDocumentClassificationOptionsQuery, ClassificationOptions>
{
    private readonly IClassificationDirectory? _directory;

    public GetDocumentClassificationOptionsHandler(IEnumerable<IClassificationDirectory> directory) =>
        _directory = directory.FirstOrDefault();

    public async Task<ClassificationOptions> Handle(
        GetDocumentClassificationOptionsQuery request,
        CancellationToken cancellationToken
    ) =>
        _directory is null
            ? new ClassificationOptions([], [], [])
            : await _directory.GetAsync(ClassificationUsage.Document, cancellationToken);
}

/// <summary>Replaces an invoice's classification, whatever its status.</summary>
public record SetInvoiceClassificationCommand(Guid Id, Guid? CategoryId, Guid? FolderId, IReadOnlyList<Guid>? TagIds)
    : IRequest<DocumentClassificationDto>,
        IFinanceRequest;

/// <summary>Replaces a despatch's classification, whatever its status.</summary>
public record SetDespatchClassificationCommand(Guid Id, Guid? CategoryId, Guid? FolderId, IReadOnlyList<Guid>? TagIds)
    : IRequest<DocumentClassificationDto>,
        IFinanceRequest;

public class SetInvoiceClassificationValidator : AbstractValidator<SetInvoiceClassificationCommand>
{
    public SetInvoiceClassificationValidator() =>
        RuleFor(c => c.TagIds)
            .Must(t => t == null || t.Distinct().Count() <= DocumentClassification.MaxTags)
            .WithMessage($"Bir belgeye en fazla {DocumentClassification.MaxTags} etiket eklenebilir.");
}

public class SetDespatchClassificationValidator : AbstractValidator<SetDespatchClassificationCommand>
{
    public SetDespatchClassificationValidator() =>
        RuleFor(c => c.TagIds)
            .Must(t => t == null || t.Distinct().Count() <= DocumentClassification.MaxTags)
            .WithMessage($"Bir belgeye en fazla {DocumentClassification.MaxTags} etiket eklenebilir.");
}

public class SetInvoiceClassificationHandler : IRequestHandler<SetInvoiceClassificationCommand, DocumentClassificationDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;

    public SetInvoiceClassificationHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
    }

    public async Task<DocumentClassificationDto> Handle(
        SetInvoiceClassificationCommand request,
        CancellationToken cancellationToken
    )
    {
        var invoice =
            await _db.Invoices.FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        invoice.Classify(classification);
        await _db.SaveChangesAsync(cancellationToken);
        return new DocumentClassificationDto(invoice.Id, invoice.CategoryId, invoice.FolderId, invoice.TagIds);
    }
}

public class SetDespatchClassificationHandler : IRequestHandler<SetDespatchClassificationCommand, DocumentClassificationDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;

    public SetDespatchClassificationHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
    }

    public async Task<DocumentClassificationDto> Handle(
        SetDespatchClassificationCommand request,
        CancellationToken cancellationToken
    )
    {
        var despatch =
            await _db.Despatches.FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Despatch), request.Id);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        despatch.Classify(classification);
        await _db.SaveChangesAsync(cancellationToken);
        return new DocumentClassificationDto(despatch.Id, despatch.CategoryId, despatch.FolderId, despatch.TagIds);
    }
}

/// <summary>
/// Classifies many documents of one kind at once: sets the category and the folder when asked (null clears them),
/// adds and removes tags. Ids not found are counted, not failed.
/// </summary>
public record ClassifyDocumentsCommand(
    ClassifiedDocumentKind Kind,
    IReadOnlyList<Guid> Ids,
    bool SetCategory = false,
    Guid? CategoryId = null,
    bool SetFolder = false,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? AddTagIds = null,
    IReadOnlyList<Guid>? RemoveTagIds = null
) : IRequest<ClassifyDocumentsResult>, IFinanceRequest;

/// <param name="Updated">Documents classified.</param>
/// <param name="NotFound">Ids that matched no document of the company.</param>
public record ClassifyDocumentsResult(int Updated, int NotFound);

public class ClassifyDocumentsValidator : AbstractValidator<ClassifyDocumentsCommand>
{
    public ClassifyDocumentsValidator()
    {
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Ids).NotEmpty().WithMessage("Sınıflandırılacak belge seçin.");
        RuleFor(c => c.Ids)
            .Must(ids => ids == null || ids.Distinct().Count() <= Classifications.MaxBulk)
            .WithMessage($"Bir seferde en fazla {Classifications.MaxBulk} belge sınıflandırılabilir.");
        RuleFor(c => c)
            .Must(c => c.SetCategory || c.SetFolder || c.AddTagIds is { Count: > 0 } || c.RemoveTagIds is { Count: > 0 })
            .WithName("Ids")
            .WithMessage("Değiştirilecek bir sınıflandırma seçin.");
        RuleFor(c => c.AddTagIds)
            .Must(t => t == null || t.Distinct().Count() <= DocumentClassification.MaxTags)
            .WithMessage($"Bir belgeye en fazla {DocumentClassification.MaxTags} etiket eklenebilir.");
    }
}

public class ClassifyDocumentsHandler : IRequestHandler<ClassifyDocumentsCommand, ClassifyDocumentsResult>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;

    public ClassifyDocumentsHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
    }

    public async Task<ClassifyDocumentsResult> Handle(ClassifyDocumentsCommand request, CancellationToken cancellationToken)
    {
        // Removing is always allowed, so a tag deleted from the shared module can still be taken off.
        await Classifications.EnsureKnownAsync(
            _directory,
            request.SetCategory ? request.CategoryId : null,
            request.SetFolder ? request.FolderId : null,
            request.AddTagIds,
            cancellationToken
        );

        var ids = request.Ids.Distinct().ToList();
        List<IClassifiedDocument> documents = request.Kind switch
        {
            ClassifiedDocumentKind.Invoice
                => [.. await _db.Invoices.Where(i => ids.Contains(i.Id)).ToListAsync(cancellationToken)],
            ClassifiedDocumentKind.Despatch
                => [.. await _db.Despatches.Where(d => ids.Contains(d.Id)).ToListAsync(cancellationToken)],
            _ => throw new ArgumentOutOfRangeException(nameof(request)),
        };

        foreach (var document in documents)
        {
            document.Reclassify(
                request.SetCategory,
                request.CategoryId,
                request.SetFolder,
                request.FolderId,
                request.AddTagIds,
                request.RemoveTagIds
            );
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ClassifyDocumentsResult(documents.Count, ids.Count - documents.Count);
    }
}
