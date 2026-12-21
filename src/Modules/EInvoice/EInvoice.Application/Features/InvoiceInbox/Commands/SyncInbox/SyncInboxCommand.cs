using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.InvoiceInbox.Dtos;

namespace EInvoice.Application.Features.InvoiceInbox.Commands.SyncInbox;

/// <summary>Reads the inbox now, for a person who does not want to wait for the worker.</summary>
public record SyncInboxCommand : ICommand<InboxSyncResult>;
