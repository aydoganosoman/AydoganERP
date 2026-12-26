using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Common;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Domain.Entities;
using FluentValidation.Results;
using CompanySettings.Contracts.Enums;
using Finance.Domain.Enums;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Finance.Application.Features.Despatches.Commands.IssueDespatch;

public class IssueDespatchCommandHandler : ICommandHandler<IssueDespatchCommand, DespatchDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IDocumentNumberAllocator _numbers;

    public IssueDespatchCommandHandler(IFinanceDbContext db, IDocumentNumberAllocator numbers)
    {
        _db = db;
        _numbers = numbers;
    }

    public async Task<DespatchDto> Handle(IssueDespatchCommand request, CancellationToken cancellationToken)
    {
        var despatch = await DespatchQueries.LoadAsync(_db, request.Id, cancellationToken);
        if (despatch.Status == DespatchStatus.Issued)
        {
            return DespatchDto.From(despatch);
        }

        // Check before taking a number, so a rejected despatch does not hold one.
        var problems = despatch.GetIssueProblems();
        if (problems.Count > 0)
        {
            throw new ValidationException(problems.Select(p => new ValidationFailure(nameof(Despatch), p)));
        }

        var transaction = _db.CurrentDbTransaction
            ?? throw new InvalidOperationException("Issuing must run inside the request transaction.");
        var number = await _numbers.AllocateAsync(DocumentType.EWaybill, TurkeyTime.FromUtc(despatch.DespatchDate).Year,
            transaction, branchId: despatch.BranchId, cancellationToken: cancellationToken);

        despatch.Issue(number);
        await _db.SaveChangesAsync(cancellationToken);
        return DespatchDto.From(despatch);
    }
}
