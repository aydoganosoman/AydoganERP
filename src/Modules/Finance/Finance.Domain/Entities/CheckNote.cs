using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.ValueObjects;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

/// <summary>
/// Aggregate root for received and issued checks and promissory notes with strict state-machine transitions.
/// </summary>
public class CheckNote : IBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public CheckNoteKind Kind { get; private set; }
    public CheckNoteDirection Direction { get; private set; }
    public CheckNoteStatus Status { get; private set; }

    public string DocumentNumber { get; private set; } = null!;
    public string? PortfolioNumber { get; private set; }
    public Guid CustomerId { get; private set; }
    public DateTime IssueDate { get; private set; }
    public DateTime DueDate { get; private set; }

    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal ExchangeRate { get; private set; }
    public decimal TryAmount { get; private set; }

    public string? BankCode { get; private set; }
    public string? BankName { get; private set; }
    public string? BranchName { get; private set; }
    public string? DrawerName { get; private set; }

    public Guid? BankAccountId { get; private set; }
    public Guid? EndorsedToCustomerId { get; private set; }
    public Guid? SettlementTransactionId { get; private set; }
    public string? Notes { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private CheckNote() { }

    public static (CheckNote Note, CheckNoteHistory History) CreateReceived(
        CheckNoteKind kind,
        string documentNumber,
        Guid customerId,
        DateTime issueDate,
        DateTime dueDate,
        MoneyAmount money,
        string? portfolioNumber = null,
        string? bankCode = null,
        string? bankName = null,
        string? branchName = null,
        string? drawerName = null,
        string? notes = null) =>
        CreateCore(
            kind, CheckNoteDirection.Received, documentNumber, customerId, issueDate, dueDate, money,
            portfolioNumber, bankCode, bankName, branchName, drawerName, notes);

    public static (CheckNote Note, CheckNoteHistory History) CreateIssued(
        CheckNoteKind kind,
        string documentNumber,
        Guid customerId,
        DateTime issueDate,
        DateTime dueDate,
        MoneyAmount money,
        string? portfolioNumber = null,
        string? bankCode = null,
        string? bankName = null,
        string? branchName = null,
        string? drawerName = null,
        string? notes = null) =>
        CreateCore(
            kind, CheckNoteDirection.Issued, documentNumber, customerId, issueDate, dueDate, money,
            portfolioNumber, bankCode, bankName, branchName, drawerName, notes);

    public CheckNoteHistory DepositToBank(Guid bankAccountId, DateTime eventDate, string? notes = null)
    {
        EnsureDirection(CheckNoteDirection.Received, "Yalnızca alınan çek/senet bankaya tahsile verilebilir.");
        EnsureStatus(CheckNoteStatus.InPortfolio, "Yalnızca portföydeki çek/senet bankaya tahsile verilebilir.");
        Guard.Against(bankAccountId == Guid.Empty, "Banka hesabı kimliği boş olamaz.");

        var from = Status;
        Status = CheckNoteStatus.DepositedToBank;
        BankAccountId = bankAccountId;
        UpdatedAtUtc = DateTime.UtcNow;

        return CheckNoteHistory.Create(
            Id, from, Status, eventDate, accountId: bankAccountId, notes: notes ?? "Bankaya tahsile verildi.");
    }

    public CheckNoteHistory MarkCollected(Guid bankAccountId, Guid transactionId, DateTime eventDate, string? notes = null)
    {
        EnsureDirection(CheckNoteDirection.Received, "Yalnızca alınan çek/senet tahsil edilebilir.");
        Guard.Against(
            Status is not (CheckNoteStatus.InPortfolio or CheckNoteStatus.DepositedToBank),
            "Yalnızca portföydeki veya bankada tahsildeki çek/senet tahsil edilebilir.");
        Guard.Against(bankAccountId == Guid.Empty, "Hesap kimliği boş olamaz.");
        Guard.Against(transactionId == Guid.Empty, "Finans hareket kimliği boş olamaz.");

        var from = Status;
        Status = CheckNoteStatus.Collected;
        BankAccountId = bankAccountId;
        SettlementTransactionId = transactionId;
        UpdatedAtUtc = DateTime.UtcNow;

        return CheckNoteHistory.Create(
            Id, from, Status, eventDate, accountId: bankAccountId, transactionId: transactionId,
            notes: notes ?? "Tahsil edildi.");
    }

    public CheckNoteHistory Endorse(Guid targetCustomerId, DateTime eventDate, string? notes = null)
    {
        EnsureDirection(CheckNoteDirection.Received, "Yalnızca alınan çek/senet ciro edilebilir.");
        EnsureStatus(CheckNoteStatus.InPortfolio, "Yalnızca portföydeki çek/senet ciro edilebilir.");
        Guard.Against(targetCustomerId == Guid.Empty, "Ciro edilecek cari kimliği boş olamaz.");
        Guard.Against(targetCustomerId == CustomerId, "Çek/senet aynı cariye ciro edilemez.");

        var from = Status;
        Status = CheckNoteStatus.Endorsed;
        EndorsedToCustomerId = targetCustomerId;
        UpdatedAtUtc = DateTime.UtcNow;

        return CheckNoteHistory.Create(
            Id, from, Status, eventDate, counterpartyCustomerId: targetCustomerId,
            notes: notes ?? "Ciro edildi.");
    }

    public CheckNoteHistory MarkBounced(DateTime eventDate, string? notes = null)
    {
        EnsureDirection(CheckNoteDirection.Received, "Yalnızca alınan çek/senet karşılıksız işaretlenebilir.");
        Guard.Against(
            Status is not (CheckNoteStatus.InPortfolio or CheckNoteStatus.DepositedToBank),
            "Yalnızca portföydeki veya bankada tahsildeki çek/senet karşılıksız işaretlenebilir.");

        var from = Status;
        Status = CheckNoteStatus.Bounced;
        UpdatedAtUtc = DateTime.UtcNow;

        return CheckNoteHistory.Create(Id, from, Status, eventDate, notes: notes ?? "Karşılıksız.");
    }

    public CheckNoteHistory MarkReturned(DateTime eventDate, string? notes = null)
    {
        EnsureDirection(CheckNoteDirection.Received, "Yalnızca alınan çek/senet iade edilebilir.");
        Guard.Against(
            Status is not (CheckNoteStatus.InPortfolio or CheckNoteStatus.Bounced),
            "Yalnızca portföydeki veya karşılıksız çek/senet müşteriye iade edilebilir.");

        var from = Status;
        Status = CheckNoteStatus.Returned;
        UpdatedAtUtc = DateTime.UtcNow;

        return CheckNoteHistory.Create(
            Id, from, Status, eventDate, counterpartyCustomerId: CustomerId,
            notes: notes ?? "Müşteriye iade edildi.");
    }

    public CheckNoteHistory MarkPaid(Guid bankAccountId, Guid transactionId, DateTime eventDate, string? notes = null)
    {
        EnsureDirection(CheckNoteDirection.Issued, "Yalnızca verilen çek/senet ödenebilir.");
        EnsureStatus(CheckNoteStatus.InPortfolio, "Yalnızca portföydeki (açık) çek/senet ödenebilir.");
        Guard.Against(bankAccountId == Guid.Empty, "Hesap kimliği boş olamaz.");
        Guard.Against(transactionId == Guid.Empty, "Finans hareket kimliği boş olamaz.");

        var from = Status;
        Status = CheckNoteStatus.Paid;
        BankAccountId = bankAccountId;
        SettlementTransactionId = transactionId;
        UpdatedAtUtc = DateTime.UtcNow;

        return CheckNoteHistory.Create(
            Id, from, Status, eventDate, accountId: bankAccountId, transactionId: transactionId,
            notes: notes ?? "Ödendi.");
    }

    public CheckNoteHistory Cancel(DateTime eventDate, string? notes = null)
    {
        EnsureStatus(CheckNoteStatus.InPortfolio, "Yalnızca portföydeki çek/senet iptal edilebilir.");

        var from = Status;
        Status = CheckNoteStatus.Cancelled;
        UpdatedAtUtc = DateTime.UtcNow;

        return CheckNoteHistory.Create(Id, from, Status, eventDate, notes: notes ?? "İptal edildi.");
    }

    private static (CheckNote Note, CheckNoteHistory History) CreateCore(
        CheckNoteKind kind,
        CheckNoteDirection direction,
        string documentNumber,
        Guid customerId,
        DateTime issueDate,
        DateTime dueDate,
        MoneyAmount money,
        string? portfolioNumber,
        string? bankCode,
        string? bankName,
        string? branchName,
        string? drawerName,
        string? notes)
    {
        Guard.Against(!Enum.IsDefined(kind), "Bilinmeyen belge türü (çek/senet).");
        Guard.Against(string.IsNullOrWhiteSpace(documentNumber), "Çek/senet numarası boş olamaz.");
        Guard.Against(customerId == Guid.Empty, "Cari kimliği boş olamaz.");

        var issueUtc = DateTime.SpecifyKind(issueDate.Date, DateTimeKind.Utc);
        var dueUtc = DateTime.SpecifyKind(dueDate.Date, DateTimeKind.Utc);
        Guard.Against(dueUtc < issueUtc, "Vade tarihi düzenleme tarihinden önce olamaz.");

        var nowUtc = DateTime.UtcNow;
        var note = new CheckNote
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            Direction = direction,
            Status = CheckNoteStatus.InPortfolio,
            DocumentNumber = documentNumber.Trim().ToUpperInvariant(),
            PortfolioNumber = CleanUpper(portfolioNumber),
            CustomerId = customerId,
            IssueDate = issueUtc,
            DueDate = dueUtc,
            Amount = money.Amount,
            Currency = money.Currency,
            ExchangeRate = money.ExchangeRate,
            TryAmount = money.TryAmount,
            BankCode = CleanUpper(bankCode),
            BankName = Clean(bankName),
            BranchName = Clean(branchName),
            DrawerName = Clean(drawerName),
            Notes = Clean(notes),
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

        var history = CheckNoteHistory.Create(
            note.Id,
            fromStatus: null,
            toStatus: CheckNoteStatus.InPortfolio,
            eventDate: issueUtc,
            counterpartyCustomerId: customerId,
            notes: direction == CheckNoteDirection.Received ? "Portföye alındı." : "Verilen evrak kaydedildi.");

        return (note, history);
    }

    private void EnsureDirection(CheckNoteDirection expected, string message) =>
        Guard.Against(Direction != expected, message);

    private void EnsureStatus(CheckNoteStatus expected, string message) =>
        Guard.Against(Status != expected, message);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? CleanUpper(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
