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
        Guard.Against(!Enum.IsDefined(header.DocumentType), "Unknown document type.");
        Guard.Against(!Enum.IsDefined(header.Kind), "Unknown invoice kind.");
        Guard.Against(header.Scenario.HasValue && !Enum.IsDefined(header.Scenario.Value), "Unknown scenario.");
        Guard.Against(header.ExchangeRate <= 0, "Exchange rate must be positive.");
        Guard.Against(header.Currency == CurrencyCode.Try && header.ExchangeRate != 1,
            "A Turkish lira invoice has an exchange rate of 1.");
        var iban = Iban.Normalize(header.PaymentIban);
        Guard.Against(iban is not null && !Iban.IsValid(iban), "The payment IBAN is not valid.");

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
            ?? throw new DomainException($"Line {lineId} not found.");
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
        if (Lines.Count == 0) problems.Add("The invoice has no lines.");
        if (InvoiceType == InvoiceType.Outgoing && !IsEDocument)
            problems.Add("An outgoing invoice must be an e-invoice or an e-archive invoice.");
        if (Kind == InvoiceKind.Return && (ReturnInvoiceNumber == null || ReturnInvoiceDate == null))
            problems.Add("A return invoice must name the invoice it returns and its date.");

        if (!IsEDocument || InvoiceType != InvoiceType.Outgoing)
        {
            return problems;
        }

        if (!Party.HasValidTaxNumber) problems.Add("The buyer needs a 10-digit tax number or an 11-digit id number.");
        if (Party.Name == null) problems.Add("The buyer's name is required.");
        if (Party.City == null || Party.District == null) problems.Add("The buyer's city and district are required.");
        if (Party.TaxNumber is { Length: 10 } && Party.TaxOffice == null)
            problems.Add("A company buyer needs a tax office.");

        if (DocumentType == EDocumentType.EInvoice)
        {
            if (Scenario is null or InvoiceScenario.EArchive)
                problems.Add("An e-invoice needs an e-invoice scenario.");
            if (Kind == InvoiceKind.Return && Scenario != InvoiceScenario.Basic)
                problems.Add("A return e-invoice must use the basic scenario.");
            if (Scenario == InvoiceScenario.Export && Kind != InvoiceKind.Exception)
                problems.Add("An export invoice must be of the exception kind.");
            if (Scenario == InvoiceScenario.Export && Currency == CurrencyCode.Try)
                problems.Add("An export invoice must be in a foreign currency.");
            if (Scenario == InvoiceScenario.Public && PaymentIban == null)
                problems.Add("A public-sector (KAMU) invoice needs the IBAN the buyer pays into.");
        }

        if (Lines.Any(l => l.VatRate == 0 && l.VatExemptionCode == null))
            problems.Add("Every line without VAT needs a VAT exemption code.");
        if (Kind == InvoiceKind.Withholding && !Lines.Any(l => l.WithholdingCode != null))
            problems.Add("A withholding invoice needs at least one line with a withholding code.");
        if (Kind != InvoiceKind.Withholding && Lines.Any(l => l.WithholdingCode != null))
            problems.Add("Only a withholding invoice may have withholding lines.");

        return problems;
    }

    /// <summary>Issues the invoice with a number allocated by the caller, inside the same transaction.</summary>
    public void Issue(string documentNumber)
    {
        EnsureDraft();
        Guard.Against(string.IsNullOrWhiteSpace(documentNumber), "Document number is required.");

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
        Guard.Against(InvoiceType != InvoiceType.Incoming, "Only an incoming invoice takes its seller's ETTN.");
        Guard.Against(!IsEDocument, "Only an e-document has an ETTN.");
        Guard.Against(ettn == Guid.Empty, "The ETTN is required.");
        Ettn = ettn;
    }

    /// <summary>
    /// Cancels the invoice here. An issued outgoing e-document stands at GİB, so it is cancelled only through the
    /// e-document module (<see cref="MarkCancelledAtGib"/>): an e-archive by its cancellation, an e-invoice not at all.
    /// </summary>
    public void Cancel()
    {
        Guard.Against(Status == InvoiceStatus.Cancelled, "Invoice is already cancelled.");
        Guard.Against(InvoiceType == InvoiceType.Outgoing && IsEDocument && Status != InvoiceStatus.Draft,
            DocumentType == EDocumentType.EArchive
                ? "An issued e-archive invoice is cancelled at GİB through its e-document cancellation."
                : "An issued e-invoice stands at GİB and cannot be cancelled; issue a return invoice or have the buyer reject it.");
        Status = InvoiceStatus.Cancelled;
    }

    /// <summary>Records that GİB has cancelled the issued e-document.</summary>
    public void MarkCancelledAtGib()
    {
        Guard.Against(InvoiceType != InvoiceType.Outgoing || !IsEDocument || Status == InvoiceStatus.Draft,
            "Only an issued outgoing e-document is cancelled at GİB.");
        Status = InvoiceStatus.Cancelled;
    }

    private void EnsureDraft() =>
        Guard.Against(Status != InvoiceStatus.Draft, "Only a draft invoice can be changed.");
}
