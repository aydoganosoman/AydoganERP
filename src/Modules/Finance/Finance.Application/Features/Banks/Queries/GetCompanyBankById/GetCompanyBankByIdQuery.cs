using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Banks.Dtos;

namespace Finance.Application.Features.Banks.Queries.GetCompanyBankById;

public sealed record GetCompanyBankByIdQuery(Guid Id) : IQuery<CompanyBankDto>, IFinanceRequest;
