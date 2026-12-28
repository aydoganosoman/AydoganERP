using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Common;
using Customers.Application.Features.Customers.Dtos;
using Customers.Domain.Entities;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Customers.Commands.CreateCustomer;

public record CreateCustomerCommand(
    string? Code,
    string CustomerName,
    string? Name,
    string? SurName,
    CustomerType Type,
    PartyType PartyType,
    string? TaxNumber,
    string? TaxOffice,
    string? Email,
    string? Phone,
    string? Fax,
    string? Website,
    Guid? CityId,
    Guid? DistrictId,
    string? AddressLine,
    string? TaxOfficeCode = null,
    string? Neighborhood = null,
    string? Street = null,
    string? BuildingNumber = null,
    string? DoorNumber = null,
    string? PostalCode = null,
    int? SalesDueDays = null,
    int? PurchaseDueDays = null,
    Guid? CategoryId1 = null,
    Guid? CategoryId2 = null,
    Guid? CategoryId3 = null,
    IReadOnlyList<EInvoiceAliasItem>? EInvoiceAliases = null,
    IReadOnlyList<BankAccountItem>? BankAccounts = null,
    IReadOnlyList<BranchItem>? Branches = null,
    IReadOnlyList<ContactItem>? Contacts = null,
    IReadOnlyList<NumberItem>? Numbers = null,
    IReadOnlyList<NoteItem>? Notes = null,
    Guid? PriceListId = null) : ICommand<CustomerDto>, ICustomerRequest, ICustomerDetails;
