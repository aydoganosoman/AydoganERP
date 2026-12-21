namespace EInvoice.Application.Features.InvoiceInbox.Services;

public class InboxSyncOptions
{
    public const string Section = "EInvoice:Inbox";

    public bool Enabled { get; set; } = true;

    /// <summary>How often each company's inbox is read.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>How often the worker looks for companies that are due.</summary>
    public TimeSpan IdleDelay { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>How long a sync holds a company's inbox; one that crashed is picked up again after it.</summary>
    public TimeSpan Lease { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Tells the integrator which invoices the ERP has taken, so they no longer show as new there.</summary>
    public bool MarkTaken { get; set; } = true;
}
