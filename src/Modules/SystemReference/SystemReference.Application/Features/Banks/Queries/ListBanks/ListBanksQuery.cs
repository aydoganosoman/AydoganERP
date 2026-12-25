using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.Banks.Dtos;
using SystemReference.Domain.Entities;
using SystemReference.Domain.Enums;

namespace SystemReference.Application.Features.Banks.Queries.ListBanks;

public record ListBanksQuery(BankKind? Kind = null) : IQuery<IReadOnlyList<BankDto>>;
