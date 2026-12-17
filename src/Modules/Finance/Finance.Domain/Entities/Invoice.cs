using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Finance.Domain.Entities;

/// <summary>The editable header of an invoice. Direction (outgoing/incoming) is fixed at creation.</summary>
public sealed record InvoiceHeader(
    DateTime InvoiceDate,
    Guid? CustomerId,
    InvoiceParty Party,
    EDocumentType DocumentType = EDocumentType.None,
    InvoiceScenario? Scenario = null,
    InvoiceKind Kind = InvoiceKind.Sale,
    CurrencyCode Currency = CurrencyCode.Try,
    decimal ExchangeRate = 1,
    DateTime? DueDate = null,
    string? Notes = null,
    string? ReturnInvoiceNumber = null,
    DateTime? ReturnInvoiceDate = null,
    string? PaymentIban = null);

public class Invoice : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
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
    public CurrencyCode Currency { get; private set; }
    public decimal ExchangeRate { get; private set; }
    public string? ReturnInvoiceNumber { get; private set; }
    public DateTime? ReturnInvoiceDate { get; private set; }

    /// <summary>Sum of line gross amounts, before discount.</summary>
    public decimal SubTotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal VatTotal { get; private set; }
    public decimal WithholdingTotal { get; private set; }
    /// <summary>Net plus VAT.</summary>
    public decimal Total { get; private set; }
    /// <summary>What the buyer pays the seller: total minus withheld VAT.</summary>
    public decimal PayableTotal { get; private set; }
    public string? Notes { get; private set; }
    /// <summary>The seller's account the buyer pays into; a public-sector (KAMU) e-invoice must name one.</summary>
    public string? PaymentIban { get; private set; }
    public List<InvoiceLine> Lines { get; private set; } = new();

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
    }

    private void ApplyHeader(InvoiceHeader header)
    {
        Guard.Against(!Enum.IsDefined(header.DocumentType), "Bilinmeyen belge türü.");
        Guard.Against(!Enum.IsDefined(header.Kind), "Bilinmeyen fatura tipi.");
        Guard.Against(header.Scenario.HasValue && !Enum.IsDefined(header.Scenario.Value), "Bilinmeyen senaryo.");
        Guard.Against(header.ExchangeRate <= 0, "Döviz kuru pozitif olmalı.");
        Guard.Against(header.Currency == CurrencyCode.Try && header.ExchangeRate != 1,
            "Türk lirası faturanın kuru 1'dir.");
        var iban = Iban.Normalize(header.PaymentIban);
        Guard.Against(iban is not null && !Iban.IsValid(iban), "Ödeme IBAN'ı geçerli değil.");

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
        Currency = header.Currency;
        ExchangeRate = header.ExchangeRate;
        Notes = string.IsNullOrWhiteSpace(header.Notes) ? null : header.Notes.Trim();
        PaymentIban = iban;
        ReturnInvoiceNumber = string.IsNullOrWhiteSpace(header.ReturnInvoiceNumber) ? null : header.ReturnInvoiceNumber.Trim();
        ReturnInvoiceDate = header.ReturnInvoiceDate.HasValue ? ToUtc(header.ReturnInvoiceDate.Value.Date) : null;
    }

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
        SubTotal = Lines.Sum(l => l.GrossAmount);
        DiscountTotal = Lines.Sum(l => l.DiscountAmount);
        VatTotal = Lines.Sum(l => l.VatAmount);
        WithholdingTotal = Lines.Sum(l => l.WithholdingAmount);
        Total = Lines.Sum(l => l.LineTotal);
        PayableTotal = Total - WithholdingTotal;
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

        if (!Party.HasValidTaxNumber) problems.Add("Alıcı için 10 haneli vergi numarası ya da 11 haneli kimlik numarası gerekli.");
        if (Party.Name == null) problems.Add("Alıcının adı gerekli.");
        if (Party.City == null || Party.District == null) problems.Add("Alıcının ili ve ilçesi gerekli.");
        if (Party.TaxNumber is { Length: 10 } && Party.TaxOffice == null)
            problems.Add("Şirket alıcı için vergi dairesi gerekli.");

        if (DocumentType == EDocumentType.EInvoice)
        {
            if (Scenario is null or InvoiceScenario.EArchive)
                problems.Add("E-faturada bir e-fatura senaryosu gerekli.");
            if (Kind == InvoiceKind.Return && Scenario != InvoiceScenario.Basic)
                problems.Add("İade e-faturası temel senaryoyla düzenlenmeli.");
            if (Scenario == InvoiceScenario.Export && Kind != InvoiceKind.Exception)
                problems.Add("İhracat faturası istisna tipinde olmalı.");
            if (Scenario == InvoiceScenario.Export && Currency == CurrencyCode.Try)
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

    /// <summary>Issues the invoice with a number allocated by the caller, inside the same transaction.</summary>
    public void Issue(string documentNumber)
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
        Status = InvoiceStatus.Cancelled;
    }

    /// <summary>Records that GİB has cancelled the issued e-document.</summary>
    public void MarkCancelledAtGib()
    {
        Guard.Against(InvoiceType != InvoiceType.Outgoing || !IsEDocument || Status == InvoiceStatus.Draft,
            "GİB'de yalnızca düzenlenmiş giden bir e-belge iptal edilir.");
        Status = InvoiceStatus.Cancelled;
    }

    private void EnsureDraft() =>
        Guard.Against(Status != InvoiceStatus.Draft, "Yalnızca taslak fatura değiştirilebilir.");
}
