using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Finance.Application.Abstractions;
using Finance.Application.Classification;
using Finance.Application.Invoices;
using Finance.Application.Models;
using Finance.Contracts;
using Finance.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Finance.Application.Despatches;

public record DespatchTransportInput(
    string? CarrierTaxNumber = null,
    string? CarrierName = null,
    string? DriverName = null,
    string? DriverSurname = null,
    string? DriverIdNumber = null,
    string? VehiclePlate = null,
    string? TrailerPlate = null,
    string? CarrierCity = null,
    string? CarrierDistrict = null)
{
    public DespatchTransport ToDomain() =>
        new(CarrierTaxNumber, CarrierName, DriverName, DriverSurname, DriverIdNumber, VehiclePlate, TrailerPlate, CarrierCity,
            CarrierDistrict);
}

public record DespatchAddressInput(string? City = null, string? District = null, string? AddressLine = null);

public record DespatchLineItem(
    Guid? ProductId,
    string Description,
    decimal Quantity,
    string? UnitCode = null,
    string? ProductCode = null,
    decimal? UnitPrice = null)
{
    public DespatchLineData ToDomain() => new(ProductId, Description, Quantity, UnitCode, ProductCode, UnitPrice);
}

/// <summary>The fields shared by create and update.</summary>
public interface IDespatchInput
{
    DateTime DespatchDate { get; }
    DateTime ShipmentDate { get; }
    Guid? CustomerId { get; }
    InvoicePartyInput? Party { get; }
    DespatchTransportInput? Transport { get; }
    DespatchAddressInput? DeliveryAddress { get; }
    string? Notes { get; }
    IReadOnlyList<DespatchLineItem>? Lines { get; }
    string? DeliveryPostalCode { get; }
    Guid? DeliveryBranchId { get; }
}

internal static class DespatchInputMapping
{
    public static DespatchHeader ToHeader(this IDespatchInput input) =>
        new(input.DespatchDate, input.ShipmentDate, input.CustomerId, (input.Party ?? new InvoicePartyInput()).ToDomain(),
            (input.Transport ?? new DespatchTransportInput()).ToDomain(),
            input.DeliveryAddress is { } address
                ? new InvoiceParty(null, null, null, null, address.City, address.District, address.AddressLine, null, null, null)
                : null,
            input.Notes,
            input.DeliveryPostalCode,
            input.DeliveryBranchId);

    public static IEnumerable<DespatchLineData> ToLines(this IDespatchInput input) =>
        (input.Lines ?? []).Select(l => l.ToDomain());
}

/// <summary>Checks shape and lengths; GİB rules are checked by the despatch when it is issued.</summary>
public abstract class DespatchInputValidator<T> : AbstractValidator<T> where T : IDespatchInput
{
    protected DespatchInputValidator()
    {
        RuleFor(c => c.DespatchDate).NotEmpty();
        RuleFor(c => c.ShipmentDate).NotEmpty();
        RuleFor(c => c.Notes).MaximumLength(2000);
        RuleFor(c => c.DeliveryPostalCode).MaximumLength(10);

        RuleFor(c => c.Party!).ChildRules(party =>
        {
            party.RuleFor(p => p.TaxNumber).Matches("^[0-9]{10,11}$").When(p => !string.IsNullOrWhiteSpace(p.TaxNumber))
                .WithMessage("Vergi numarası 10 ya da 11 haneli olmalı.");
            party.RuleFor(p => p.Name).MaximumLength(250);
            party.RuleFor(p => p.TaxOffice).MaximumLength(100);
            party.RuleFor(p => p.Country).MaximumLength(100);
            party.RuleFor(p => p.City).MaximumLength(100);
            party.RuleFor(p => p.District).MaximumLength(100);
            party.RuleFor(p => p.AddressLine).MaximumLength(500);
            party.RuleFor(p => p.Email).MaximumLength(150).EmailAddress().When(p => !string.IsNullOrWhiteSpace(p.Email));
            party.RuleFor(p => p.Phone).MaximumLength(50);
            party.RuleFor(p => p.PkAlias).MaximumLength(150);
        }).When(c => c.Party != null);

        RuleFor(c => c.Transport!).ChildRules(transport =>
        {
            transport.RuleFor(t => t.CarrierTaxNumber).Matches("^[0-9]{10,11}$")
                .When(t => !string.IsNullOrWhiteSpace(t.CarrierTaxNumber))
                .WithMessage("Taşıyıcının vergi numarası 10 ya da 11 haneli olmalı.");
            transport.RuleFor(t => t.CarrierName).MaximumLength(250);
            transport.RuleFor(t => t.DriverName).MaximumLength(100);
            transport.RuleFor(t => t.DriverSurname).MaximumLength(100);
            transport.RuleFor(t => t.DriverIdNumber).Matches("^[0-9]{11}$")
                .When(t => !string.IsNullOrWhiteSpace(t.DriverIdNumber))
                .WithMessage("Şoförün TCKN'si 11 haneli olmalı.");
            transport.RuleFor(t => t.VehiclePlate).MaximumLength(20);
            transport.RuleFor(t => t.TrailerPlate).MaximumLength(20);
            transport.RuleFor(t => t.CarrierCity).MaximumLength(100);
            transport.RuleFor(t => t.CarrierDistrict).MaximumLength(100);
        }).When(c => c.Transport != null);

        RuleFor(c => c.DeliveryAddress!).ChildRules(address =>
        {
            address.RuleFor(a => a.City).MaximumLength(100);
            address.RuleFor(a => a.District).MaximumLength(100);
            address.RuleFor(a => a.AddressLine).MaximumLength(500);
        }).When(c => c.DeliveryAddress != null);

        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(500);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.ProductCode).MaximumLength(100);
            line.RuleFor(l => l.UnitCode).MaximumLength(10);
        });
    }
}

public record CreateDespatchCommand(
    DateTime DespatchDate,
    DateTime ShipmentDate,
    Guid? CustomerId = null,
    InvoicePartyInput? Party = null,
    DespatchTransportInput? Transport = null,
    DespatchAddressInput? DeliveryAddress = null,
    string? Notes = null,
    IReadOnlyList<DespatchLineItem>? Lines = null,
    string? DeliveryPostalCode = null,
    Guid? DeliveryBranchId = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null)
    : IRequest<DespatchDto>, IFinanceRequest, IDespatchInput;

public class CreateDespatchValidator : DespatchInputValidator<CreateDespatchCommand>;

public class CreateDespatchHandler : IRequestHandler<CreateDespatchCommand, DespatchDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;

    public CreateDespatchHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
    }

    public async Task<DespatchDto> Handle(CreateDespatchCommand request, CancellationToken cancellationToken)
    {
        var despatch = Despatch.Create(request.ToHeader());
        despatch.ReplaceLines(request.ToLines());
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        despatch.Classify(classification);
        _db.Despatches.Add(despatch);
        await _db.SaveChangesAsync(cancellationToken);
        return DespatchDto.From(despatch);
    }
}

/// <summary>Replaces the header and all lines of a draft.</summary>
public record UpdateDespatchCommand(
    Guid Id,
    DateTime DespatchDate,
    DateTime ShipmentDate,
    Guid? CustomerId = null,
    InvoicePartyInput? Party = null,
    DespatchTransportInput? Transport = null,
    DespatchAddressInput? DeliveryAddress = null,
    string? Notes = null,
    IReadOnlyList<DespatchLineItem>? Lines = null,
    string? DeliveryPostalCode = null,
    Guid? DeliveryBranchId = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null)
    : IRequest<DespatchDto>, IFinanceRequest, IDespatchInput;

public class UpdateDespatchValidator : DespatchInputValidator<UpdateDespatchCommand>;

public class UpdateDespatchHandler : IRequestHandler<UpdateDespatchCommand, DespatchDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;

    public UpdateDespatchHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
    }

    public async Task<DespatchDto> Handle(UpdateDespatchCommand request, CancellationToken cancellationToken)
    {
        var despatch = await DespatchQueries.LoadAsync(_db, request.Id, cancellationToken);
        despatch.UpdateHeader(request.ToHeader());
        despatch.ReplaceLines(request.ToLines());
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        despatch.Classify(classification);
        await _db.SaveChangesAsync(cancellationToken);
        return DespatchDto.From(despatch);
    }
}

/// <summary>Takes the next number of the company's e-despatch series and gives the despatch its ETTN.</summary>
public record IssueDespatchCommand(Guid Id) : IRequest<DespatchDto>, IFinanceRequest;

public class IssueDespatchHandler : IRequestHandler<IssueDespatchCommand, DespatchDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IDocumentNumberAllocator _numbers;
    private readonly DocumentStock _stock;

    public IssueDespatchHandler(IFinanceDbContext db, IDocumentNumberAllocator numbers, DocumentStock stock)
    {
        _db = db;
        _numbers = numbers;
        _stock = stock;
    }

    public async Task<DespatchDto> Handle(IssueDespatchCommand request, CancellationToken cancellationToken)
    {
        var despatch = await DespatchQueries.LoadAsync(_db, request.Id, cancellationToken);
        if (despatch.Status == DespatchStatus.Issued)
        {
            return DespatchDto.From(despatch);
        }

        // Check before taking a number, so a rejected despatch does not hold one.
        var problems = despatch.GetIssueProblems();
        if (problems.Count > 0)
        {
            throw new ValidationException(problems.Select(p => new ValidationFailure(nameof(Despatch), p)));
        }

        var transaction = _db.CurrentDbTransaction
            ?? throw new InvalidOperationException("Issuing must run inside the request transaction.");
        var number = await _numbers.AllocateAsync(DocumentType.EWaybill, TurkeyTime.FromUtc(despatch.DespatchDate).Year,
            transaction, cancellationToken: cancellationToken);

        despatch.Issue(number);
        await _db.SaveChangesAsync(cancellationToken);
        var warnings = await _stock.PostDespatchAsync(despatch, transaction, cancellationToken);
        return DespatchDto.From(despatch) with { StockWarnings = warnings };
    }
}

public record DeleteDespatchCommand(Guid Id) : IRequest<bool>, IFinanceRequest;

public class DeleteDespatchHandler : IRequestHandler<DeleteDespatchCommand, bool>
{
    private readonly IFinanceDbContext _db;

    public DeleteDespatchHandler(IFinanceDbContext db) => _db = db;

    public async Task<bool> Handle(DeleteDespatchCommand request, CancellationToken cancellationToken)
    {
        var despatch = await DespatchQueries.LoadAsync(_db, request.Id, cancellationToken);
        despatch.EnsureCanDelete();
        _db.Despatches.Remove(despatch);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

/// <param name="From">First despatch day in Turkey's calendar; <paramref name="To"/> is the last, included.</param>
/// <param name="Invoiced">True for despatches billed on an invoice, false for those not yet billed.</param>
/// <param name="TagIds">Despatches carrying any of these tags.</param>
public record ListDespatchesQuery(int Page = 1, int PageSize = 20, DespatchStatus? Status = null, string? Search = null,
    DateOnly? From = null, DateOnly? To = null, bool? Invoiced = null, Guid? CategoryId = null, Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null)
    : IRequest<PagedResult<DespatchSummaryDto>>, IFinanceRequest;

public class ListDespatchesValidator : AbstractValidator<ListDespatchesQuery>
{
    public ListDespatchesValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Search).MaximumLength(100);
        RuleFor(q => q.TagIds).Must(t => t == null || t.Count <= 50).WithMessage("En fazla 50 etiketle filtrelenebilir.");
        RuleFor(q => q.To).GreaterThanOrEqualTo(q => q.From).When(q => q.From.HasValue && q.To.HasValue)
            .WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
    }
}

public class ListDespatchesHandler : IRequestHandler<ListDespatchesQuery, PagedResult<DespatchSummaryDto>>
{
    private readonly IFinanceDbContext _db;
    private readonly IEDocumentStates? _eDocuments;
    private readonly IClassificationDirectory? _classifications;

    public ListDespatchesHandler(IFinanceDbContext db, IEnumerable<IEDocumentStates> eDocuments,
        IEnumerable<IClassificationDirectory> classifications)
    {
        _db = db;
        _eDocuments = eDocuments.FirstOrDefault();
        _classifications = classifications.FirstOrDefault();
    }

    public async Task<PagedResult<DespatchSummaryDto>> Handle(ListDespatchesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Despatches.AsNoTracking().AsQueryable();
        if (request.Status.HasValue)
        {
            query = query.Where(d => d.Status == request.Status.Value);
        }

        if (request.Invoiced.HasValue)
        {
            query = request.Invoiced.Value ? query.Where(d => d.InvoiceId != null) : query.Where(d => d.InvoiceId == null);
        }

        if (request.CategoryId.HasValue)
        {
            query = query.Where(d => d.CategoryId == request.CategoryId.Value);
        }

        if (request.FolderId.HasValue)
        {
            query = query.Where(d => d.FolderId == request.FolderId.Value);
        }

        if (request.TagIds is { Count: > 0 })
        {
            var tagIds = request.TagIds.ToList();
            query = query.Where(d => d.TagIds.Any(t => tagIds.Contains(t)));
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = "%" + request.Search.Trim().ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(d => EF.Functions.Like((d.CustomerName ?? "").ToLower(), pattern, "\\")
                                     || EF.Functions.Like((d.DocumentNumber ?? "").ToLower(), pattern, "\\")
                                     || EF.Functions.Like(d.Party.TaxNumber ?? "", pattern, "\\"));
        }

        var from = TurkeyDateRange.StartUtc(request.From);
        if (from.HasValue)
        {
            query = query.Where(d => d.DespatchDate >= from.Value);
        }

        var to = TurkeyDateRange.EndUtcExclusive(request.To);
        if (to.HasValue)
        {
            query = query.Where(d => d.DespatchDate < to.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(d => d.DespatchDate)
            .ThenByDescending(d => d.DocumentNumber)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(d => new DespatchSummaryDto(d.Id, d.DocumentNumber, d.Status, d.Ettn, d.DespatchDate, d.ShipmentDate,
                d.CustomerId, d.CustomerName, d.Party.TaxNumber, d.Lines.Count, d.InvoiceId,
                _db.Invoices.Where(i => i.Id == d.InvoiceId).Select(i => i.DocumentNumber).FirstOrDefault(), null,
                d.CategoryId, d.FolderId, d.TagIds, null))
            .ToListAsync(cancellationToken);

        var labeler = await Classifications.LabelerAsync(_classifications,
            items.Any(d => d.CategoryId.HasValue || d.FolderId.HasValue || d.TagIds.Count > 0), cancellationToken);
        if (labeler is not null)
        {
            items = items.Select(d => d with { Classification = labeler.Label(d.CategoryId, d.FolderId, d.TagIds) }).ToList();
        }

        // Only issued despatches can have been sent.
        var issued = items.Where(d => d.Status == DespatchStatus.Issued).Select(d => d.Id).ToList();
        if (_eDocuments is not null && issued.Count > 0)
        {
            var states = (await _eDocuments.GetAsync(issued, cancellationToken)).ToDictionary(s => s.DocumentId);
            items = items.Select(d => states.TryGetValue(d.Id, out var state)
                    ? d with
                    {
                        EDocument = new InvoiceEDocumentDto(state.Status, state.ProviderStatus, state.Detail, state.QueuedAt,
                            state.SentAt)
                    }
                    : d)
                .ToList();
        }

        return new PagedResult<DespatchSummaryDto>(items, request.Page, request.PageSize, total);
    }
}

public record GetDespatchByIdQuery(Guid Id) : IRequest<DespatchDto>, IFinanceRequest;

public class GetDespatchByIdHandler : IRequestHandler<GetDespatchByIdQuery, DespatchDto>
{
    private readonly IFinanceDbContext _db;

    public GetDespatchByIdHandler(IFinanceDbContext db) => _db = db;

    public async Task<DespatchDto> Handle(GetDespatchByIdQuery request, CancellationToken cancellationToken)
    {
        var despatch = await DespatchQueries.LoadAsync(_db, request.Id, cancellationToken);
        var invoiceNumber = despatch.InvoiceId is { } invoiceId
            ? await _db.Invoices.Where(i => i.Id == invoiceId).Select(i => i.DocumentNumber).FirstOrDefaultAsync(cancellationToken)
            : null;
        return DespatchDto.From(despatch, invoiceNumber);
    }
}

internal static class DespatchQueries
{
    public static async Task<Despatch> LoadAsync(IFinanceDbContext db, Guid id, CancellationToken cancellationToken) =>
        await db.Despatches.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
        ?? throw new NotFoundException(nameof(Despatch), id);
}

public record DespatchTransportDto(
    string? CarrierTaxNumber,
    string? CarrierName,
    string? DriverName,
    string? DriverSurname,
    string? DriverIdNumber,
    string? VehiclePlate,
    string? TrailerPlate,
    string? CarrierCity,
    string? CarrierDistrict);

public record DespatchLineDto(
    Guid Id,
    int LineNumber,
    Guid? ProductId,
    string? ProductCode,
    string Description,
    string UnitCode,
    decimal Quantity,
    decimal? UnitPrice,
    decimal? Amount);

public record DespatchDto(
    Guid Id,
    string? DocumentNumber,
    DespatchStatus Status,
    Guid? Ettn,
    DateTime DespatchDate,
    DateTime ShipmentDate,
    Guid? CustomerId,
    InvoicePartyDto Party,
    DespatchTransportDto Transport,
    DespatchAddressInput? DeliveryAddress,
    string? Notes,
    IReadOnlyList<DespatchLineDto> Lines,
    IReadOnlyList<string> IssueProblems,
    string? DeliveryPostalCode,
    Guid? DeliveryBranchId,
    Guid? InvoiceId,
    string? InvoiceNumber,
    Guid? CategoryId,
    Guid? FolderId,
    IReadOnlyList<Guid> TagIds)
{
    /// <summary>What issuing did to stock that needs a look: shortages, units the product card lacks. Only set on that response.</summary>
    public IReadOnlyList<string> StockWarnings { get; init; } = [];

    public static DespatchDto From(Despatch d, string? invoiceNumber = null)
    {
        var t = d.Transport;
        return new DespatchDto(d.Id, d.DocumentNumber, d.Status, d.Ettn, d.DespatchDate, d.ShipmentDate, d.CustomerId,
            InvoicePartyDto.From(d.Party),
            new DespatchTransportDto(t.CarrierTaxNumber, t.CarrierName, t.DriverName, t.DriverSurname, t.DriverIdNumber,
                t.VehiclePlate, t.TrailerPlate, t.CarrierCity, t.CarrierDistrict),
            d.DeliveryCity is null && d.DeliveryAddressLine is null
                ? null
                : new DespatchAddressInput(d.DeliveryCity, d.DeliveryDistrict, d.DeliveryAddressLine),
            d.Notes,
            d.Lines.OrderBy(l => l.LineNumber)
                .Select(l => new DespatchLineDto(l.Id, l.LineNumber, l.ProductId, l.ProductCode, l.Description, l.UnitCode,
                    l.Quantity, l.UnitPrice, l.Amount))
                .ToList(),
            d.Status == DespatchStatus.Draft ? d.GetIssueProblems() : [],
            d.DeliveryPostalCode,
            d.DeliveryBranchId,
            d.InvoiceId,
            invoiceNumber,
            d.CategoryId,
            d.FolderId,
            d.TagIds.ToList());
    }
}

public record DespatchSummaryDto(
    Guid Id,
    string? DocumentNumber,
    DespatchStatus Status,
    Guid? Ettn,
    DateTime DespatchDate,
    DateTime ShipmentDate,
    Guid? CustomerId,
    string? CustomerName,
    string? TaxNumber,
    int LineCount,
    Guid? InvoiceId,
    string? InvoiceNumber,
    InvoiceEDocumentDto? EDocument,
    Guid? CategoryId,
    Guid? FolderId,
    IReadOnlyList<Guid> TagIds,
    ClassificationLabelsDto? Classification);
