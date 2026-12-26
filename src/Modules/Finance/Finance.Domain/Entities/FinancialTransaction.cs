using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations.Schema;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.Events;
using Finance.Domain.ValueObjects;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

/// <summary>Optional POS / YN ÖKC (GMP-3) traceability metadata attached to card or meal-card transactions.</summary>
public sealed record PosMetadata(
    string? AcquirerId = null,
    int? InstallmentCount = null,
    string? ApprovalCode = null,
    string? ExternalReference = null);

/// <summary>
/// Aggregate root for cash, bank, POS, and meal-card financial transactions.
/// Posted transactions are immutable; cancellations create a compensating reversal transaction.
/// </summary>
public class FinancialTransaction : ICrossBranchEntity, IClassifiedDocument, IEntity
{
    private readonly ConcurrentQueue<IDomainEvent> _domainEvents = new();

    [NotMapped]
    public IProducerConsumerCollection<IDomainEvent> DomainEvents => _domainEvents;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? TargetBranchId { get; set; }
    public FinancialTransactionType TransactionType { get; private set; }
    public PaymentChannel PaymentChannel { get; private set; }
    public DateTime TransactionDate { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid? CounterAccountId { get; private set; }
    public Guid? CustomerId { get; private set; }

    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal ExchangeRate { get; private set; }
    public decimal TryAmount { get; private set; }

    // Target side of a transfer (cross-currency transfers carry a distinct amount/currency/rate).
    public decimal? CounterAmount { get; private set; }
    public string? CounterCurrency { get; private set; }
    public decimal? CounterExchangeRate { get; private set; }

    public string? DocumentNumber { get; private set; }
    public string? Description { get; private set; }

    // Optional POS / ÖKC traceability fields.
    public string? AcquirerId { get; private set; }
    public int? InstallmentCount { get; private set; }
    public string? ApprovalCode { get; private set; }
    public string? ExternalReference { get; private set; }

    // Reversal linkage (append-only ledger).
    public bool IsReversed { get; private set; }
    public DateTime? ReversedAtUtc { get; private set; }
    public Guid? ReversalTransactionId { get; private set; }
    public Guid? ReversalOfTransactionId { get; private set; }

    // Classification (shared module ids without cross-module FKs).
    public Guid? CategoryId { get; private set; }
    public Guid? FolderId { get; private set; }
    public List<Guid> TagIds { get; private set; } = [];
    public DateTime CreatedAtUtc { get; private set; }

    private FinancialTransaction() { }

    public void Classify(DocumentClassification classification)
    {
        var normalized = classification.Normalized();
        CategoryId = normalized.CategoryId;
        FolderId = normalized.FolderId;
        TagIds = normalized.TagIds!.ToList();
    }

    public static FinancialTransaction CreateCollection(
        Guid accountId,
        Guid customerId,
        DateTime transactionDate,
        PaymentChannel channel,
        MoneyAmount money,
        string? documentNumber = null,
        string? description = null,
        PosMetadata? pos = null,
        DocumentClassification? classification = null)
    {
        Guard.Against(accountId == Guid.Empty, "Hesap kimliği boş olamaz.");
        Guard.Against(customerId == Guid.Empty, "Cari kimliği boş olamaz.");
        Guard.Against(!Enum.IsDefined(channel), "Bilinmeyen ödeme kanalı.");

        var tx = BuildBase(
            FinancialTransactionType.Collection,
            channel,
            transactionDate,
            accountId,
            counterAccountId: null,
            customerId,
            money,
            documentNumber,
            description,
            pos,
            classification);

        tx._domainEvents.Enqueue(new FinancialTransactionPosted(tx));
        return tx;
    }

    public static FinancialTransaction CreatePayment(
        Guid accountId,
        Guid customerId,
        DateTime transactionDate,
        PaymentChannel channel,
        MoneyAmount money,
        string? documentNumber = null,
        string? description = null,
        PosMetadata? pos = null,
        DocumentClassification? classification = null)
    {
        Guard.Against(accountId == Guid.Empty, "Hesap kimliği boş olamaz.");
        Guard.Against(customerId == Guid.Empty, "Cari kimliği boş olamaz.");
        Guard.Against(!Enum.IsDefined(channel), "Bilinmeyen ödeme kanalı.");

        var tx = BuildBase(
            FinancialTransactionType.Payment,
            channel,
            transactionDate,
            accountId,
            counterAccountId: null,
            customerId,
            money,
            documentNumber,
            description,
            pos,
            classification);

        tx._domainEvents.Enqueue(new FinancialTransactionPosted(tx));
        return tx;
    }

    public static FinancialTransaction CreateTransfer(
        Guid sourceAccountId,
        Guid targetAccountId,
        DateTime transactionDate,
        MoneyAmount sourceMoney,
        MoneyAmount targetMoney,
        string? documentNumber = null,
        string? description = null,
        DocumentClassification? classification = null)
    {
        Guard.Against(sourceAccountId == Guid.Empty, "Kaynak hesap kimliği boş olamaz.");
        Guard.Against(targetAccountId == Guid.Empty, "Hedef hesap kimliği boş olamaz.");
        Guard.Against(sourceAccountId == targetAccountId, "Kaynak ve hedef hesap aynı olamaz.");
        Guard.Against(
            sourceMoney.Currency == targetMoney.Currency && sourceMoney.Amount != targetMoney.Amount,
            "Aynı para biriminde virman tutarları eşit olmalıdır.");

        var tx = BuildBase(
            FinancialTransactionType.Transfer,
            PaymentChannel.BankTransfer,
            transactionDate,
            sourceAccountId,
            targetAccountId,
            customerId: null,
            sourceMoney,
            documentNumber,
            description,
            pos: null,
            classification);

        tx.CounterAmount = targetMoney.Amount;
        tx.CounterCurrency = targetMoney.Currency;
        tx.CounterExchangeRate = targetMoney.ExchangeRate;

        tx._domainEvents.Enqueue(new FinancialTransactionPosted(tx));
        return tx;
    }

    public static FinancialTransaction CreateIncomeExpense(
        bool isIncome,
        Guid accountId,
        DateTime transactionDate,
        PaymentChannel channel,
        MoneyAmount money,
        string? documentNumber = null,
        string? description = null,
        PosMetadata? pos = null,
        DocumentClassification? classification = null)
    {
        Guard.Against(accountId == Guid.Empty, "Hesap kimliği boş olamaz.");
        Guard.Against(!Enum.IsDefined(channel), "Bilinmeyen ödeme kanalı.");

        var tx = BuildBase(
            isIncome ? FinancialTransactionType.Income : FinancialTransactionType.Expense,
            channel,
            transactionDate,
            accountId,
            counterAccountId: null,
            customerId: null,
            money,
            documentNumber,
            description,
            pos,
            classification);

        tx._domainEvents.Enqueue(new FinancialTransactionPosted(tx));
        return tx;
    }

    public static FinancialTransaction CreateCheckSettlement(
        bool isCollection,
        Guid accountId,
        Guid customerId,
        DateTime transactionDate,
        PaymentChannel channel,
        MoneyAmount money,
        string? documentNumber = null,
        string? description = null)
    {
        Guard.Against(accountId == Guid.Empty, "Hesap kimliği boş olamaz.");
        Guard.Against(customerId == Guid.Empty, "Cari kimliği boş olamaz.");
        Guard.Against(!Enum.IsDefined(channel), "Bilinmeyen ödeme kanalı.");

        var tx = BuildBase(
            isCollection ? FinancialTransactionType.CheckCollection : FinancialTransactionType.CheckPayment,
            channel,
            transactionDate,
            accountId,
            counterAccountId: null,
            customerId,
            money,
            documentNumber,
            description,
            pos: null,
            classification: null);

        tx._domainEvents.Enqueue(new FinancialTransactionPosted(tx));
        return tx;
    }

    public FinancialTransaction CreateReversal(DateTime reversalDate, string? reason = null)
    {
        Guard.Against(TransactionType == FinancialTransactionType.Reversal, "Ters kayıt tekrar iptal edilemez.");
        Guard.Against(IsReversed, "Bu finans hareketi zaten ters kayıt ile iptal edilmiş.");

        var nowUtc = DateTime.UtcNow;
        var description = string.IsNullOrWhiteSpace(reason)
            ? $"Ters kayıt: {Description ?? TransactionType.ToString()}"
            : $"Ters kayıt: {reason.Trim()}";

        var reversal = new FinancialTransaction
        {
            Id = Guid.NewGuid(),
            TransactionType = FinancialTransactionType.Reversal,
            PaymentChannel = PaymentChannel,
            TransactionDate = DateTime.SpecifyKind(reversalDate, DateTimeKind.Utc),
            AccountId = AccountId,
            CounterAccountId = CounterAccountId,
            CustomerId = CustomerId,
            Amount = Amount,
            Currency = Currency,
            ExchangeRate = ExchangeRate,
            TryAmount = TryAmount,
            CounterAmount = CounterAmount,
            CounterCurrency = CounterCurrency,
            CounterExchangeRate = CounterExchangeRate,
            DocumentNumber = DocumentNumber,
            Description = Truncate(description, 500),
            ReversalOfTransactionId = Id,
            CreatedAtUtc = nowUtc
        };

        IsReversed = true;
        ReversedAtUtc = nowUtc;
        ReversalTransactionId = reversal.Id;

        _domainEvents.Enqueue(new FinancialTransactionReversed(this, reversal));
        return reversal;
    }

    private static FinancialTransaction BuildBase(
        FinancialTransactionType type,
        PaymentChannel channel,
        DateTime transactionDate,
        Guid accountId,
        Guid? counterAccountId,
        Guid? customerId,
        MoneyAmount money,
        string? documentNumber,
        string? description,
        PosMetadata? pos,
        DocumentClassification? classification)
    {
        if (pos?.InstallmentCount is { } installments)
        {
            Guard.Against(installments is < 1 or > 36, "Taksit sayısı 1 ile 36 arasında olmalıdır.");
        }

        var tx = new FinancialTransaction
        {
            Id = Guid.NewGuid(),
            TransactionType = type,
            PaymentChannel = channel,
            TransactionDate = DateTime.SpecifyKind(transactionDate, DateTimeKind.Utc),
            AccountId = accountId,
            CounterAccountId = counterAccountId,
            CustomerId = customerId,
            Amount = money.Amount,
            Currency = money.Currency,
            ExchangeRate = money.ExchangeRate,
            TryAmount = money.TryAmount,
            DocumentNumber = Clean(documentNumber),
            Description = Clean(description),
            AcquirerId = CleanUpper(pos?.AcquirerId),
            InstallmentCount = pos?.InstallmentCount,
            ApprovalCode = CleanUpper(pos?.ApprovalCode),
            ExternalReference = Clean(pos?.ExternalReference),
            CreatedAtUtc = DateTime.UtcNow
        };

        if (classification is not null)
        {
            tx.Classify(classification);
        }

        return tx;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? CleanUpper(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private static string? Truncate(string? value, int maxLength) =>
        value is { Length: > 0 } && value.Length > maxLength ? value[..maxLength] : value;
}
