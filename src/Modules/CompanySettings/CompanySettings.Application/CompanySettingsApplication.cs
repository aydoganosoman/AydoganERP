using System.Data.Common;
using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Validation;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Contracts;
using CompanySettings.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace CompanySettings.Application;

public interface ICompanySettingsDbContext
{
    DbSet<CompanyBankAccount> BankAccounts { get; }
    DbSet<DocumentSeries> DocumentSeries { get; }
    DbSet<DocumentSeriesCounter> DocumentSeriesCounters { get; }
    DbSet<CompanyDefaults> CompanyDefaults { get; }
    DatabaseFacade Database { get; }
    DbTransaction? CurrentDbTransaction { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Marks a request that runs inside a tenant- and company-scoped transaction.</summary>
public interface ICompanySettingsRequest;

public class CompanySettingsTransactionBehaviour<TRequest, TResponse> : TenantTransactionBehaviour<TRequest, TResponse>
    where TRequest : notnull, ICompanySettingsRequest
{
    public CompanySettingsTransactionBehaviour(ICompanySettingsDbContext db, ITenantContext tenantContext)
        : base(db.Database, tenantContext)
    {
    }
}

internal static class Rejection
{
    public static ValidationException Of(string field, string message) => new(new[] { new ValidationFailure(field, message) });
}

// ---------------- Bank accounts ----------------

public record BankAccountDto(Guid Id, string BankName, string? BranchName, string? AccountNo, string? AccountName,
    string Iban, string? SwiftCode, CurrencyCode Currency, bool IsActive)
{
    public static BankAccountDto From(CompanyBankAccount a) =>
        new(a.Id, a.BankName, a.BranchName, a.AccountNo, a.AccountName, a.Iban, a.SwiftCode, a.Currency, a.IsActive);
}

public interface IBankAccountDetails
{
    string BankName { get; }
    string Iban { get; }
    CurrencyCode Currency { get; }
    string? BranchName { get; }
    string? AccountNo { get; }
    string? AccountName { get; }
    string? SwiftCode { get; }
    bool IsActive { get; }
}

public abstract class BankAccountValidator<T> : AbstractValidator<T>
    where T : IBankAccountDetails
{
    protected BankAccountValidator()
    {
        RuleFor(c => c.BankName).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Iban).Must(Iban.IsValid).WithMessage("IBAN geçerli değil.");
        RuleFor(c => c.Currency).IsInEnum();
        RuleFor(c => c.BranchName).MaximumLength(150);
        RuleFor(c => c.AccountNo).MaximumLength(50);
        RuleFor(c => c.AccountName).MaximumLength(150);
        RuleFor(c => c.SwiftCode).Matches("^[A-Za-z0-9]{8}([A-Za-z0-9]{3})?$").When(c => !string.IsNullOrEmpty(c.SwiftCode))
            .WithMessage("SWIFT kodu 8 ya da 11 harf ve rakamdan oluşmalı.");
    }
}

internal static class BankAccountMapping
{
    public static void Apply(this CompanyBankAccount account, IBankAccountDetails d) =>
        account.Update(d.BankName, Iban.Normalize(d.Iban), d.Currency, d.BranchName, d.AccountNo, d.AccountName, d.SwiftCode, d.IsActive);
}

public record ListBankAccountsQuery : IRequest<IReadOnlyList<BankAccountDto>>, ICompanySettingsRequest;

public class ListBankAccountsHandler : IRequestHandler<ListBankAccountsQuery, IReadOnlyList<BankAccountDto>>
{
    private readonly ICompanySettingsDbContext _db;

    public ListBankAccountsHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BankAccountDto>> Handle(ListBankAccountsQuery request, CancellationToken cancellationToken) =>
        (await _db.BankAccounts.AsNoTracking().OrderBy(a => a.BankName).ThenBy(a => a.Iban).ToListAsync(cancellationToken))
        .Select(BankAccountDto.From).ToList();
}

public record CreateBankAccountCommand(string BankName, string Iban, CurrencyCode Currency = CurrencyCode.Try,
    string? BranchName = null, string? AccountNo = null, string? AccountName = null, string? SwiftCode = null,
    bool IsActive = true) : IRequest<BankAccountDto>, ICompanySettingsRequest, IBankAccountDetails;

public class CreateBankAccountValidator : BankAccountValidator<CreateBankAccountCommand>;

public class CreateBankAccountHandler : IRequestHandler<CreateBankAccountCommand, BankAccountDto>
{
    private readonly ICompanySettingsDbContext _db;

    public CreateBankAccountHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<BankAccountDto> Handle(CreateBankAccountCommand request, CancellationToken cancellationToken)
    {
        var account = new CompanyBankAccount(Guid.NewGuid());
        account.Apply(request);

        _db.BankAccounts.Add(account);
        await _db.SaveChangesAsync(cancellationToken);
        return BankAccountDto.From(account);
    }
}

public record UpdateBankAccountCommand(Guid Id, string BankName, string Iban, CurrencyCode Currency = CurrencyCode.Try,
    string? BranchName = null, string? AccountNo = null, string? AccountName = null, string? SwiftCode = null,
    bool IsActive = true) : IRequest<BankAccountDto>, ICompanySettingsRequest, IBankAccountDetails;

public class UpdateBankAccountValidator : BankAccountValidator<UpdateBankAccountCommand>;

public class UpdateBankAccountHandler : IRequestHandler<UpdateBankAccountCommand, BankAccountDto>
{
    private readonly ICompanySettingsDbContext _db;

    public UpdateBankAccountHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<BankAccountDto> Handle(UpdateBankAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await _db.BankAccounts.FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CompanyBankAccount), request.Id);

        account.Apply(request);
        await _db.SaveChangesAsync(cancellationToken);
        return BankAccountDto.From(account);
    }
}

public record DeleteBankAccountCommand(Guid Id) : IRequest<bool>, ICompanySettingsRequest;

public class DeleteBankAccountHandler : IRequestHandler<DeleteBankAccountCommand, bool>
{
    private readonly ICompanySettingsDbContext _db;

    public DeleteBankAccountHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(DeleteBankAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await _db.BankAccounts.FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CompanyBankAccount), request.Id);

        _db.BankAccounts.Remove(account);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

// ---------------- Document series ----------------

public record DocumentSeriesDto(Guid Id, DocumentType DocumentType, string Prefix, bool IsDefault, bool IsActive, bool IsUsed,
    IReadOnlyList<SeriesYearDto> Years);

/// <summary>The number a series gives next in a year it has a counter for; other years start at 1.</summary>
public record SeriesYearDto(int Year, long NextNumber);

public record ListDocumentSeriesQuery : IRequest<IReadOnlyList<DocumentSeriesDto>>, ICompanySettingsRequest;

public class ListDocumentSeriesHandler : IRequestHandler<ListDocumentSeriesQuery, IReadOnlyList<DocumentSeriesDto>>
{
    private readonly ICompanySettingsDbContext _db;

    public ListDocumentSeriesHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<DocumentSeriesDto>> Handle(ListDocumentSeriesQuery request, CancellationToken cancellationToken) =>
        await _db.DocumentSeries.AsNoTracking()
            .OrderBy(s => s.DocumentType).ThenBy(s => s.Prefix)
            .Select(s => new DocumentSeriesDto(s.Id, s.DocumentType, s.Prefix, s.IsDefault, s.IsActive,
                _db.DocumentSeriesCounters.Any(c => c.SeriesId == s.Id && c.LastNumber >= c.StartNumber),
                _db.DocumentSeriesCounters.Where(c => c.SeriesId == s.Id).OrderBy(c => c.Year)
                    .Select(c => new SeriesYearDto(c.Year, c.LastNumber + 1)).ToList()))
            .ToListAsync(cancellationToken);
}

public abstract class DocumentSeriesValidator<T> : AbstractValidator<T>
{
    protected void ValidatePrefix(Func<T, string> prefix) =>
        RuleFor(c => prefix(c))
            .Matches("^[A-Za-z0-9]{3}$").WithMessage("Seri öneki tam olarak üç harf ya da rakam olmalı.")
            .OverridePropertyName("Prefix");
}

internal static class DefaultSeries
{
    /// <summary>A series is used once it has given a number; a starting number alone does not count.</summary>
    public static Task<bool> IsUsedAsync(this ICompanySettingsDbContext db, Guid seriesId, CancellationToken cancellationToken) =>
        db.DocumentSeriesCounters.AnyAsync(c => c.SeriesId == seriesId && c.LastNumber >= c.StartNumber, cancellationToken);

    public static async Task<IReadOnlyList<SeriesYearDto>> YearsAsync(this ICompanySettingsDbContext db, Guid seriesId,
        CancellationToken cancellationToken) =>
        await db.DocumentSeriesCounters.AsNoTracking().Where(c => c.SeriesId == seriesId).OrderBy(c => c.Year)
            .Select(c => new SeriesYearDto(c.Year, c.LastNumber + 1)).ToListAsync(cancellationToken);

    /// <summary>A document type has one default series; choosing a new one clears the old.</summary>
    public static async Task ClearOthersAsync(this ICompanySettingsDbContext db, DocumentSeries series, CancellationToken cancellationToken)
    {
        var others = await db.DocumentSeries
            .Where(s => s.DocumentType == series.DocumentType && s.IsDefault && s.Id != series.Id)
            .ToListAsync(cancellationToken);
        others.ForEach(s => s.UnsetDefault());
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>True when no other active series of this type is the default, so the given one should become it.</summary>
    public static async Task<bool> LacksDefaultAsync(this ICompanySettingsDbContext db, DocumentSeries series, CancellationToken cancellationToken) =>
        !await db.DocumentSeries.AnyAsync(
            s => s.DocumentType == series.DocumentType && s.IsDefault && s.IsActive && s.Id != series.Id, cancellationToken);
}

public record CreateDocumentSeriesCommand(DocumentType DocumentType, string Prefix, bool IsDefault = false)
    : IRequest<DocumentSeriesDto>, ICompanySettingsRequest;

public class CreateDocumentSeriesValidator : DocumentSeriesValidator<CreateDocumentSeriesCommand>
{
    public CreateDocumentSeriesValidator()
    {
        RuleFor(c => c.DocumentType).IsInEnum();
        ValidatePrefix(c => c.Prefix);
    }
}

public class CreateDocumentSeriesHandler : IRequestHandler<CreateDocumentSeriesCommand, DocumentSeriesDto>
{
    private readonly ICompanySettingsDbContext _db;

    public CreateDocumentSeriesHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<DocumentSeriesDto> Handle(CreateDocumentSeriesCommand request, CancellationToken cancellationToken)
    {
        var series = new DocumentSeries(Guid.NewGuid(), request.DocumentType, request.Prefix);
        // Numbering falls back to the type's default series, so the first one of a type must be it.
        series.SetFlags(request.IsDefault || await _db.LacksDefaultAsync(series, cancellationToken), isActive: true);

        if (series.IsDefault)
        {
            await _db.ClearOthersAsync(series, cancellationToken);
        }

        _db.DocumentSeries.Add(series);
        await _db.SaveChangesAsync(cancellationToken);
        return new DocumentSeriesDto(series.Id, series.DocumentType, series.Prefix, series.IsDefault, series.IsActive, false, []);
    }
}

public record UpdateDocumentSeriesCommand(Guid Id, string Prefix, bool IsDefault, bool IsActive)
    : IRequest<DocumentSeriesDto>, ICompanySettingsRequest;

public class UpdateDocumentSeriesValidator : DocumentSeriesValidator<UpdateDocumentSeriesCommand>
{
    public UpdateDocumentSeriesValidator()
    {
        ValidatePrefix(c => c.Prefix);
        RuleFor(c => c).Must(c => c.IsActive || !c.IsDefault).WithMessage("Pasif bir seri varsayılan olamaz.");
    }
}

public class UpdateDocumentSeriesHandler : IRequestHandler<UpdateDocumentSeriesCommand, DocumentSeriesDto>
{
    private readonly ICompanySettingsDbContext _db;

    public UpdateDocumentSeriesHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<DocumentSeriesDto> Handle(UpdateDocumentSeriesCommand request, CancellationToken cancellationToken)
    {
        var series = await _db.DocumentSeries.FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(DocumentSeries), request.Id);
        var isUsed = await _db.IsUsedAsync(series.Id, cancellationToken);

        // Issued numbers carry the prefix, so changing it would break the series' history.
        if (isUsed && DocumentSeries.NormalizePrefix(request.Prefix) != series.Prefix)
        {
            throw Rejection.Of(nameof(request.Prefix), "Numara vermiş bir serinin öneki değiştirilemez.");
        }

        // Reactivating a series when the type has no default makes it the default.
        var reactivated = request.IsActive && !series.IsActive;
        series.ChangePrefix(request.Prefix);
        series.SetFlags(request.IsDefault || (reactivated && await _db.LacksDefaultAsync(series, cancellationToken)), request.IsActive);
        if (series.IsDefault)
        {
            await _db.ClearOthersAsync(series, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new DocumentSeriesDto(series.Id, series.DocumentType, series.Prefix, series.IsDefault, series.IsActive, isUsed,
            await _db.YearsAsync(series.Id, cancellationToken));
    }
}

public record SetNextDocumentNumberCommand(Guid Id, int Year, long NextNumber)
    : IRequest<DocumentSeriesDto>, ICompanySettingsRequest;

public class SetNextDocumentNumberValidator : AbstractValidator<SetNextDocumentNumberCommand>
{
    public SetNextDocumentNumberValidator()
    {
        RuleFor(c => c.Year).InclusiveBetween(2000, 9999).WithMessage("Yıl dört haneli olmalı.");
        RuleFor(c => c.NextNumber).InclusiveBetween(1, 999_999_999).WithMessage("Numara 1 ile 999999999 arasında olmalı.");
    }
}

public class SetNextDocumentNumberHandler(ICompanySettingsDbContext db, IDocumentNumberAllocator numbers)
    : IRequestHandler<SetNextDocumentNumberCommand, DocumentSeriesDto>
{
    public async Task<DocumentSeriesDto> Handle(SetNextDocumentNumberCommand request, CancellationToken cancellationToken)
    {
        var series = await db.DocumentSeries.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(DocumentSeries), request.Id);

        if (!await numbers.SetNextNumberAsync(series.Id, request.Year, request.NextNumber, db.CurrentDbTransaction!, cancellationToken))
        {
            var years = await db.YearsAsync(series.Id, cancellationToken);
            var last = years.First(y => y.Year == request.Year).NextNumber - 1;
            throw Rejection.Of(nameof(request.NextNumber),
                $"{request.Year} yılında son verilen numara {last}; sıradaki numara bundan büyük olmalı.");
        }

        return new DocumentSeriesDto(series.Id, series.DocumentType, series.Prefix, series.IsDefault, series.IsActive,
            await db.IsUsedAsync(series.Id, cancellationToken), await db.YearsAsync(series.Id, cancellationToken));
    }
}

public record DeleteDocumentSeriesCommand(Guid Id) : IRequest<bool>, ICompanySettingsRequest;

public class DeleteDocumentSeriesHandler : IRequestHandler<DeleteDocumentSeriesCommand, bool>
{
    private readonly ICompanySettingsDbContext _db;

    public DeleteDocumentSeriesHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(DeleteDocumentSeriesCommand request, CancellationToken cancellationToken)
    {
        var series = await _db.DocumentSeries.FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(DocumentSeries), request.Id);

        if (await _db.IsUsedAsync(series.Id, cancellationToken))
        {
            throw Rejection.Of(nameof(request.Id), "Numara vermiş bir seri silinemez; bunun yerine pasif yapın.");
        }

        // A starting number entered for a series that never issued goes with it.
        await _db.DocumentSeriesCounters.Where(c => c.SeriesId == series.Id).ExecuteDeleteAsync(cancellationToken);
        _db.DocumentSeries.Remove(series);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
