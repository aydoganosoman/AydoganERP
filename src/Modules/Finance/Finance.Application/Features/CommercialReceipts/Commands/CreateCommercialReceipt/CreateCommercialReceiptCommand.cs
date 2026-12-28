using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Common;
using Finance.Application.Features.CommercialReceipts.Dtos;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CommercialReceipts.Commands.CreateCommercialReceipt;

public sealed record CreateCommercialReceiptCommand(
    CommercialReceiptType ReceiptType,
    DateTime ReceiptDate,
    CommercialReceiptChannel Channel = CommercialReceiptChannel.Trade,
    PriceMode? PriceMode = null,
    Guid? CustomerId = null,
    string? CustomerName = null,
    string Currency = CurrencyCodes.Default,
    decimal ExchangeRate = 1m,
    DateTime? DueDate = null,
    string? ExternalDocumentNumber = null,
    string? Notes = null,
    decimal? ReceiptDiscountRate = null,
    decimal? ReceiptDiscountAmount = null,
    decimal RoundingAmount = 0m,
    TimeOnly? IssueTime = null,
    Guid? WarehouseId = null,
    Guid? ReferenceReceiptId = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null,
    IReadOnlyList<CommercialReceiptLineItem>? Lines = null,
    bool PostImmediately = false,
    IReadOnlyList<CommercialReceiptPaymentInput>? Payments = null,
    Guid? BranchId = null,
    string? ReceiptNumber = null)
    : ICommand<CommercialReceiptDto>, IFinanceRequest;
