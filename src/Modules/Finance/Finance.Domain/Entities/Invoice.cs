using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations.Schema;
using Finance.Domain.Events;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

/// <summary>The editable header of an invoice. Direction (outgoing/incoming) is fixed at creation.</summary>
public sealed record InvoiceHeader(
    DateTime InvoiceDate,
    Guid? CustomerId,
    InvoiceParty Party,
    EDocumentType DocumentType = EDocumentType.None,
    InvoiceScenario? Scenario = null,
    InvoiceKind Kind = InvoiceKind.Sale,
    string Currency = CurrencyCodes.Default,
    decimal ExchangeRate = 1,
    DateTime? DueDate = null,
    string? Notes = null,
    string? ReturnInvoiceNumber = null,
    DateTime? ReturnInvoiceDate = null,
    string? PaymentIban = null,
    decimal? InvoiceDiscountRate = null,
    decimal? InvoiceDiscountAmount = null,
    decimal RoundingAmount = 0,
    TimeOnly? IssueTime = null,
    bool ReplacesDespatch = false,
    Guid? DocumentSeriesId = null,
    string? PaymentMeansCode = null,
    DateTime? PaymentDueDate = null,
    string? PaymentNote = null,
    IReadOnlyList<DocumentReference>? DespatchReferences = null,
    string? OrderNumber = null,
    DateTime? OrderDate = null,
    string? IncotermsCode = null,
    string? TransportModeCode = null,
    Guid? WarehouseId = null);

/// <summary>Another document the invoice refers to, by its number and date (a despatch advice, an order).</summary>
public sealed record DocumentReference(string Number, DateTime Date);

public class Invoice : IBranchEntity, IClassifiedDocument, IEntity
{
    private readonly ConcurrentQueue<IDomainEvent> _domainEvents = new();

    /// <summary>What happened to the invoice since it was loaded; the context turns these into outbox messages on save.</summary>
    [NotMapped]
    public IProducerConsumerCollection<IDomainEvent> DomainEvents => _domainEvents;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public string? DocumentNumber { get; private set; }
    public InvoiceType InvoiceType { get; private set; }
    public InvoiceStatus Status { get; private set; }

    public EDocumentType DocumentType { get; private set; }
    public InvoiceScenario? Scenario { get; private set; }
    public InvoiceKind Kind { get; private set; }
    /// <summary>The GİB tracking number (ETTN), assigned when an e-document is issued.</summary>
    public Guid? Ettn { get; private set; }

    public Guid? CustomerId { get; private set; }
    public InvoiceParty Party { get; private set; } = InvoiceParty.Empty;
    /// <summary>Kept for lists and search; always equal to Party.Name.</summary>
    public string? CustomerName { get; private set; }

    public DateTime InvoiceDate { get; private set; }
    public DateTime? DueDate { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal ExchangeRate { get; private set; }
    public string? ReturnInvoiceNumber { get; private set; }
    public DateTime? ReturnInvoiceDate { get; private set; }

    /// <summary>The local (Turkish) time printed beside the date; the date's own time when not given.</summary>
    public TimeOnly? IssueTime { get; private set; }
    /// <summary>The series the number is taken from when issued; the document type's default series when null.</summary>
    public Guid? DocumentSeriesId { get; private set; }
    /// <summary>The invoice also serves as the despatch advice, so no separate one goes with the goods.</summary>
    public bool ReplacesDespatch { get; private set; }

    /// <summary>The invoice-level discount as a rate of the lines' discounted total; null when given as an amount.</summary>
    public decimal? InvoiceDiscountRate { get; private set; }
    /// <summary>
    /// The invoice-level discount. It is shared out over the lines in proportion to their discounted amounts,
    /// so each line's VAT base, and with it the VAT, is reduced by its share.
    /// </summary>
    public decimal InvoiceDiscountAmount { get; private set; }
    /// <summary>Added to what is payable to round it; at most one unit either way.</summary>
    public decimal RoundingAmount { get; private set; }

    /// <summary>Sum of line gross amounts, before discount.</summary>
    public decimal SubTotal { get; private set; }
    /// <summary>Line discounts plus the invoice-level discount.</summary>
    public decimal DiscountTotal { get; private set; }
    public decimal VatTotal { get; private set; }
    public decimal WithholdingTotal { get; private set; }
    /// <summary>Net plus VAT.</summary>
    public decimal Total { get; private set; }
    /// <summary>What the buyer pays the seller: total minus withheld VAT, plus rounding.</summary>
    public decimal PayableTotal { get; private set; }
    /// <summary>Total amount settled via payment/collection allocations.</summary>
    public decimal PaidAmount { get; private set; }
    /// <summary>Payment settlement status derived from PaidAmount vs PayableTotal.</summary>
    public InvoicePaymentStatus PaymentStatus { get; private set; } = InvoicePaymentStatus.Unpaid;
    /// <summary>Remaining unsettled amount on this invoice.</summary>
    [NotMapped]
    public decimal RemainingAmount => Math.Max(0m, Round(PayableTotal - PaidAmount));
    public string? Notes { get; private set; }
    /// <summary>The seller's account the buyer pays into; a public-sector (KAMU) e-invoice must name one.</summary>
    public string? PaymentIban { get; private set; }
    /// <summary>The GİB (UN/EDIFACT 4461) code of how the buyer pays, e.g. 10 cash, 42 bank transfer.</summary>
    public string? PaymentMeansCode { get; private set; }
    public DateTime? PaymentDueDate { get; private set; }
    public string? PaymentNote { get; private set; }

    public List<DocumentReference> DespatchReferences { get; private set; } = new();
    public string? OrderNumber { get; private set; }
    public DateTime? OrderDate { get; private set; }

    /// <summary>Optional default warehouse for this invoice's goods lines; null uses the company's default warehouse.</summary>
    public Guid? WarehouseId { get; private set; }

    /// <summary>How an export is delivered (Incoterms) and carried (UN/ECE mode); only an export invoice has them.</summary>
    public string? IncotermsCode { get; private set; }
    public string? TransportModeCode { get; private set; }

    /// <summary>
    /// An export e-invoice: <see cref="Party"/> is the buyer abroad, while the e-document itself is addressed to
    /// the customs administration.
    /// </summary>
    public bool IsExport => InvoiceType == InvoiceType.Outgoing && DocumentType == EDocumentType.EInvoice
        && Scenario == InvoiceScenario.Export;

    public List<InvoiceLine> Lines { get; private set; } = new();

    /// <summary>The shared module's category the company files it under; not printed, not sent.</summary>
    public Guid? CategoryId { get; private set; }

    /// <summary>The shared module's folder it is kept in; not printed, not sent.</summary>
    public Guid? FolderId { get; private set; }

    /// <summary>The shared module's tags on it; not printed, not sent.</summary>
    public List<Guid> TagIds { get; private set; } = new();

    /// <summary>Allowed in any status: the classification is the company's own and never reaches GİB.</summary>
    public void Classify(DocumentClassification classification)
    {
        var normalized = classification.Normalized();
        CategoryId = normalized.CategoryId;
        FolderId = normalized.FolderId;
        TagIds = normalized.TagIds!.ToList();
    }

    public bool IsEDocument => DocumentType != EDocumentType.None;

    private Invoice() { }

    public static Invoice Create(InvoiceType type, InvoiceHeader header)
    {
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceType = type,
            Status = InvoiceStatus.Draft
        };
        invoice.ApplyHeader(header);
        return invoice;
    }

    public void UpdateHeader(InvoiceHeader header)
    {
        EnsureDraft();
        ApplyHeader(header);
        RecalculateTotals();
    }

    private void ApplyHeader(InvoiceHeader header)
    {
        Guard.Against(!Enum.IsDefined(header.DocumentType), "Bilinmeyen belge türü.");
        Guard.Against(!Enum.IsDefined(header.Kind), "Bilinmeyen fatura tipi.");
        Guard.Against(header.Scenario.HasValue && !Enum.IsDefined(header.Scenario.Value), "Bilinmeyen senaryo.");
        var currency = CurrencyCodes.Normalize(header.Currency);
        Guard.Against(header.ExchangeRate <= 0, "Döviz kuru pozitif olmalı.");
        Guard.Against(CurrencyCodes.IsLocal(currency) && header.ExchangeRate != 1,
            "Türk lirası faturanın kuru 1'dir.");
        var iban = Iban.Normalize(header.PaymentIban);
        Guard.Against(iban is not null && !Iban.IsValid(iban), "Ödeme IBAN'ı geçerli değil.");

        Guard.Against(header.InvoiceDiscountRate is < 0 or > 100, "Fatura altı iskonto oranı 0 ile 100 arasında olmalı.");
        Guard.Against(header.InvoiceDiscountAmount < 0, "Fatura altı iskonto tutarı negatif olamaz.");
        Guard.Against(Math.Abs(header.RoundingAmount) > 1, "Yuvarlama tutarı en fazla 1 olabilir.");
        Guard.Against(Math.Round(header.RoundingAmount, 2) != header.RoundingAmount,
            "Yuvarlama tutarı en fazla iki ondalık olabilir.");
        var paymentMeans = Clean(header.PaymentMeansCode)?.ToUpperInvariant();
        Guard.Against(paymentMeans is not null && !IsPaymentMeansCode(paymentMeans), "Bilinmeyen ödeme şekli kodu.");
        var despatches = (header.DespatchReferences ?? [])
            .Select(r => r with { Number = (r.Number ?? "").Trim() })
            .ToList();
        Guard.Against(despatches.Any(r => r.Number.Length == 0 || r.Date == default),
            "Her irsaliye referansında numara ve tarih gerekli.");
        var orderNumber = Clean(header.OrderNumber);
        Guard.Against((orderNumber is null) != (header.OrderDate is null),
            "Sipariş referansında numara ve tarih birlikte gerekli.");

        var incoterms = Clean(header.IncotermsCode)?.ToUpperInvariant();
        Guard.Against(incoterms is not null && !ExportTerms.Incoterms.Contains(incoterms), "Bilinmeyen teslim şartı (Incoterms).");
        var transportMode = Clean(header.TransportModeCode);
        Guard.Against(transportMode is not null && !ExportTerms.TransportModes.Contains(transportMode), "Bilinmeyen taşıma şekli.");

        var party = header.Party.Normalized();
        InvoiceDate = ToUtc(header.InvoiceDate);
        DueDate = header.DueDate.HasValue ? ToUtc(header.DueDate.Value.Date) : null;
        CustomerId = header.CustomerId;
        Party = party;
        CustomerName = party.Name;
        DocumentType = header.DocumentType;
        Kind = header.Kind;
        // An e-archive invoice has exactly one scenario; anything else must be chosen.
        Scenario = header.DocumentType == EDocumentType.EArchive ? InvoiceScenario.EArchive : header.Scenario;
        Currency = currency;
        ExchangeRate = header.ExchangeRate;
        Notes = string.IsNullOrWhiteSpace(header.Notes) ? null : header.Notes.Trim();
        PaymentIban = iban;
        ReturnInvoiceNumber = string.IsNullOrWhiteSpace(header.ReturnInvoiceNumber) ? null : header.ReturnInvoiceNumber.Trim();
        ReturnInvoiceDate = header.ReturnInvoiceDate.HasValue ? ToUtc(header.ReturnInvoiceDate.Value.Date) : null;

        // A rate is applied to the lines as they stand at every recalculation; an amount is kept as given.
        InvoiceDiscountRate = header.InvoiceDiscountRate is > 0 ? header.InvoiceDiscountRate : null;
        InvoiceDiscountAmount = InvoiceDiscountRate is null ? Round(header.InvoiceDiscountAmount ?? 0) : InvoiceDiscountAmount;
        RoundingAmount = header.RoundingAmount;
        IssueTime = header.IssueTime is { } time ? new TimeOnly(time.Hour, time.Minute, time.Second) : null;
        ReplacesDespatch = header.ReplacesDespatch;
        DocumentSeriesId = header.DocumentSeriesId;
        PaymentMeansCode = paymentMeans;
        PaymentDueDate = header.PaymentDueDate.HasValue ? ToUtc(header.PaymentDueDate.Value.Date) : null;
        PaymentNote = Clean(header.PaymentNote);
        DespatchReferences = despatches.Select(r => new DocumentReference(r.Number, ToUtc(r.Date.Date))).ToList();
        OrderNumber = orderNumber;
        OrderDate = header.OrderDate.HasValue ? ToUtc(header.OrderDate.Value.Date) : null;
        IncotermsCode = incoterms;
        TransportModeCode = transportMode;
        WarehouseId = header.WarehouseId;
    }

    /// <summary>UN/EDIFACT 4461 as GİB lists it: 1 to 97, or ZZZ for any other means.</summary>
    public static bool IsPaymentMeansCode(string code) =>
        code == "ZZZ" || (int.TryParse(code, System.Globalization.NumberStyles.None, null, out var value)
                          && value is >= 1 and <= 97 && value.ToString() == code);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>The database stores UTC; a time without a zone is taken as UTC.</summary>
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public void AddLine(Guid id, InvoiceLineData data)
    {
        EnsureDraft();
        Lines.Add(new InvoiceLine(id, Id, NextLineNumber(), data));
        RecalculateTotals();
    }

    public void RemoveLine(Guid lineId)
    {
        EnsureDraft();
        var line = Lines.FirstOrDefault(l => l.Id == lineId)
            ?? throw new DomainException($"{lineId} numaralı kalem bulunamadı.");
        Lines.Remove(line);
        RecalculateTotals();
    }

    private int NextLineNumber() => Lines.Count == 0 ? 1 : Lines.Max(l => l.LineNumber) + 1;

    public void ReplaceLines(IEnumerable<InvoiceLineData> lines)
    {
        EnsureDraft();
        Lines.Clear();
        foreach (var data in lines)
        {
            Lines.Add(new InvoiceLine(Guid.NewGuid(), Id, NextLineNumber(), data));
        }

        RecalculateTotals();
    }

    public void RecalculateTotals()
    {
        ShareOutInvoiceDiscount();
        SubTotal = Lines.Sum(l => l.GrossAmount);
        DiscountTotal = Lines.Sum(l => l.DiscountAmount + l.InvoiceDiscountShare);
        VatTotal = Lines.Sum(l => l.VatAmount);
        WithholdingTotal = Lines.Sum(l => l.WithholdingAmount);
        Total = Lines.Sum(l => l.LineTotal);
        PayableTotal = Total - WithholdingTotal + RoundingAmount;
    }

    /// <summary>
    /// Shares the invoice-level discount out over the lines in proportion to what each line comes to after its own
    /// discount. Each share is rounded; the cent left over goes to the largest line, so the shares add up exactly.
    /// </summary>
    private void ShareOutInvoiceDiscount()
    {
        var lineBase = Lines.Sum(l => l.DiscountedAmount);
        if (InvoiceDiscountRate is { } rate)
        {
            InvoiceDiscountAmount = Round(lineBase * rate / 100);
        }

        Guard.Against(Lines.Count > 0 && InvoiceDiscountAmount > lineBase,
            "Fatura altı iskonto, kalemlerin iskontolu toplamını aşamaz.");

        if (InvoiceDiscountAmount == 0 || lineBase == 0)
        {
            Lines.ForEach(l => l.ApplyInvoiceDiscount(0));
            return;
        }

        var largest = Lines.MaxBy(l => l.DiscountedAmount)!;
        var shared = 0m;
        foreach (var line in Lines.Where(l => l != largest))
        {
            var share = Round(InvoiceDiscountAmount * line.DiscountedAmount / lineBase);
            line.ApplyInvoiceDiscount(share);
            shared += share;
        }

        largest.ApplyInvoiceDiscount(InvoiceDiscountAmount - shared);
    }

    /// <summary>
    /// Lists what keeps this invoice from being issued. For e-documents these are the GİB rules
    /// the integrators would otherwise reject after the number is spent.
    /// </summary>
    public IReadOnlyList<string> GetIssueProblems()
    {
        var problems = new List<string>();
        if (Lines.Count == 0) problems.Add("Faturada kalem yok.");
        if (InvoiceType == InvoiceType.Outgoing && !IsEDocument)
            problems.Add("Giden fatura e-fatura ya da e-arşiv fatura olmalı.");
        if (Kind == InvoiceKind.Return && (ReturnInvoiceNumber == null || ReturnInvoiceDate == null))
            problems.Add("İade faturasında iade edilen faturanın numarası ve tarihi gerekli.");

        if (!IsEDocument || InvoiceType != InvoiceType.Outgoing)
        {
            return problems;
        }

        if (Party.Name == null) problems.Add("Alıcının adı gerekli.");
        if (IsExport)
        {
            AddExportProblems(problems);
        }
        else
        {
            if (!Party.HasValidTaxNumber) problems.Add("Alıcı için 10 haneli vergi numarası ya da 11 haneli kimlik numarası gerekli.");
            if (Party.City == null || Party.District == null) problems.Add("Alıcının ili ve ilçesi gerekli.");
            if (Party.TaxNumber is { Length: 10 } && Party.TaxOffice == null)
                problems.Add("Şirket alıcı için vergi dairesi gerekli.");
        }

        if (DocumentType == EDocumentType.EInvoice)
        {
            if (Scenario is null or InvoiceScenario.EArchive)
                problems.Add("E-faturada bir e-fatura senaryosu gerekli.");
            if (Kind == InvoiceKind.Return && Scenario != InvoiceScenario.Basic)
                problems.Add("İade e-faturası temel senaryoyla düzenlenmeli.");
            if (Scenario == InvoiceScenario.Export && Kind != InvoiceKind.Exception)
                problems.Add("İhracat faturası istisna tipinde olmalı.");
            if (Scenario == InvoiceScenario.Export && CurrencyCodes.IsLocal(Currency))
                problems.Add("İhracat faturası yabancı para biriminde olmalı.");
            if (Scenario == InvoiceScenario.Public && PaymentIban == null)
                problems.Add("Kamu faturasında alıcının ödeme yapacağı IBAN gerekli.");
        }

        if (Lines.Any(l => l.VatRate == 0 && l.VatExemptionCode == null))
            problems.Add("KDV'siz her kalem için KDV muafiyet kodu gerekli.");
        if (Kind == InvoiceKind.Withholding && !Lines.Any(l => l.WithholdingCode != null))
            problems.Add("Tevkifatlı faturada en az bir kalemde tevkifat kodu olmalı.");
        if (Kind != InvoiceKind.Withholding && Lines.Any(l => l.WithholdingCode != null))
            problems.Add("Yalnızca tevkifatlı faturada tevkifatlı kalem olabilir.");

        return problems;
    }

    /// <summary>What GİB asks of an export invoice beyond the usual; the buyer is abroad and has no Turkish tax number.</summary>
    private void AddExportProblems(List<string> problems)
    {
        if (string.Equals(Party.Country, "Türkiye", StringComparison.OrdinalIgnoreCase))
            problems.Add("İhracat faturasında alıcı olarak yurt dışındaki müşteri, ülkesiyle birlikte yazılmalı.");
        if (Party.City == null || Party.AddressLine == null) problems.Add("Yurt dışındaki alıcının şehri ve adresi gerekli.");
        if (IncotermsCode == null) problems.Add("İhracat faturasında teslim şartı (Incoterms) gerekli.");
        if (TransportModeCode == null) problems.Add("İhracat faturasında taşıma şekli gerekli.");
        if (Lines.Any(l => l.CustomsCode == null)) problems.Add("İhracat faturasında her kalem için GTİP numarası gerekli.");
        if (Lines.Any(l => l.VatRate != 0)) problems.Add("İhracat faturasında kalemlerin KDV oranı 0 olmalı.");
    }

    /// <summary>Issues the invoice with a number allocated by the caller, inside the same transaction.</summary>
    public void Issue(string documentNumber, bool coveredByDespatches = false)
    {
        EnsureDraft();
        Guard.Against(string.IsNullOrWhiteSpace(documentNumber), "Belge numarası gerekli.");

        var problems = GetIssueProblems();
        if (problems.Count > 0)
        {
            throw new DomainException(string.Join(" ", problems));
        }

        DocumentNumber = documentNumber.Trim();
        if (IsEDocument && InvoiceType == InvoiceType.Outgoing)
        {
            Ettn = Guid.NewGuid();
        }

        Status = InvoiceStatus.Issued;
        _domainEvents.Enqueue(new InvoiceIssued(this, coveredByDespatches));
    }

    /// <summary>An incoming e-document keeps the ETTN its seller gave it, so it is recorded only once.</summary>
    public void RecordReceivedEttn(Guid ettn)
    {
        EnsureDraft();
        Guard.Against(InvoiceType != InvoiceType.Incoming, "Yalnızca gelen fatura satıcısının ETTN'sini alır.");
        Guard.Against(!IsEDocument, "Yalnızca e-belgenin ETTN'si olur.");
        Guard.Against(ettn == Guid.Empty, "ETTN gerekli.");
        Ettn = ettn;
    }

    /// <summary>
    /// Cancels the invoice here. An issued outgoing e-document stands at GİB, so it is cancelled only through the
    /// e-document module (<see cref="MarkCancelledAtGib"/>): an e-archive by its cancellation, an e-invoice not at all.
    /// </summary>
    public void Cancel()
    {
        Guard.Against(Status == InvoiceStatus.Cancelled, "Fatura zaten iptal edilmiş.");
        Guard.Against(InvoiceType == InvoiceType.Outgoing && IsEDocument && Status != InvoiceStatus.Draft,
            DocumentType == EDocumentType.EArchive
                ? "Düzenlenmiş bir e-arşiv fatura, e-belge iptaliyle GİB'de iptal edilir."
                : "Düzenlenmiş bir e-fatura GİB'de kayıtlıdır ve iptal edilemez; iade faturası kesin ya da alıcının reddetmesini isteyin.");
        var wasIssued = Status == InvoiceStatus.Issued;
        Status = InvoiceStatus.Cancelled;
        if (wasIssued)
        {
            _domainEvents.Enqueue(new InvoiceCancelled(this));
        }
    }

    /// <summary>Records that GİB has cancelled the issued e-document.</summary>
    public void MarkCancelledAtGib()
    {
        Guard.Against(InvoiceType != InvoiceType.Outgoing || !IsEDocument || Status == InvoiceStatus.Draft,
            "GİB'de yalnızca düzenlenmiş giden bir e-belge iptal edilir.");
        var wasIssued = Status == InvoiceStatus.Issued;
        Status = InvoiceStatus.Cancelled;
        if (wasIssued)
        {
            _domainEvents.Enqueue(new InvoiceCancelled(this));
        }
    }

    public void ApplyPaymentAllocation(decimal amount)
    {
        Guard.Against(Status != InvoiceStatus.Issued, "Yalnızca düzenlenmiş (kesilmiş) faturaya ödeme kapatılabilir.");
        var rounded = Round(amount);
        Guard.Against(rounded <= 0, "Kapatılacak tutar pozitif olmalıdır.");
        Guard.Against(rounded > RemainingAmount,
            $"Kapatılacak tutar ({rounded}) faturanın kalan tutarını ({RemainingAmount}) aşamaz.");

        PaidAmount = Round(PaidAmount + rounded);
        RecalculatePaymentStatus();
    }

    public void ReleasePaymentAllocation(decimal amount)
    {
        var rounded = Round(amount);
        Guard.Against(rounded <= 0, "Çözülecek kapama tutarı pozitif olmalıdır.");
        Guard.Against(rounded > PaidAmount,
            $"Çözülecek tutar ({rounded}) faturanın ödenen tutarını ({PaidAmount}) aşamaz.");

        PaidAmount = Round(PaidAmount - rounded);
        RecalculatePaymentStatus();
    }

    private void RecalculatePaymentStatus() =>
        PaymentStatus = PaidAmount <= 0m
            ? InvoicePaymentStatus.Unpaid
            : PaidAmount >= PayableTotal
                ? InvoicePaymentStatus.Paid
                : InvoicePaymentStatus.PartiallyPaid;

    private void EnsureDraft() =>
        Guard.Against(Status != InvoiceStatus.Draft, "Yalnızca taslak fatura değiştirilebilir.");
}
