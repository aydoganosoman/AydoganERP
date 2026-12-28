using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using CompanySettings.Contracts.Enums;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Common;
using Customers.Application.Features.Customers.Dtos;
using Customers.Domain.Entities;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Customers.Application.Features.Customers.Commands.CreateCustomer;

public class CreateCustomerCommandHandler : ICommandHandler<CreateCustomerCommand, CustomerDto>
{
    private readonly ICustomerDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ICodeCounterService? _codeCounters;

    public CreateCustomerCommandHandler(
        ICustomerDbContext db,
        ICurrentUserService currentUser,
        ICodeCounterService? codeCounters = null)
    {
        _db = db;
        _currentUser = currentUser;
        _codeCounters = codeCounters;
    }

    public async Task<CustomerDto> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        var code = await ResolveCodeAsync(request.Code, cancellationToken);

        var customer = new Customer(
            Guid.NewGuid(),
            code,
            request.CustomerName,
            request.Name,
            request.SurName,
            request.Type,
            request.PartyType,
            request.ToTaxInfo(),
            request.ToContact(),
            request.ToAddress());
        customer.ApplyTerms(request);
        customer.SyncChildren(request, new NoteAuthor(_currentUser.UserEmail, DateTime.UtcNow));

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(cancellationToken);

        return CustomerDto.From(customer);
    }

    private async Task<string> ResolveCodeAsync(string? requestedCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(requestedCode))
        {
            if (_codeCounters is null || _db.CurrentDbTransaction is not { } tx)
            {
                throw new ValidationException([new ValidationFailure("Code", "Cari kodu boş olamaz.")]);
            }

            var config = await _codeCounters.GetConfigAsync(CodeCounterType.Customer, tx, cancellationToken);
            if (!config.AutoGenerate)
            {
                throw new ValidationException([new ValidationFailure("Code", "Otomatik cari kodu üretimi kapalı; cari kodu girilmelidir.")]);
            }

            string candidate;
            do
            {
                candidate = await _codeCounters.AllocateNextCodeAsync(CodeCounterType.Customer, tx, cancellationToken);
            }
            while (await _db.Customers.AsNoTracking().AnyAsync(c => c.Code == candidate, cancellationToken));

            return candidate;
        }

        var normalized = requestedCode.Trim().ToUpperInvariant();
        if (_codeCounters is not null && _db.CurrentDbTransaction is { } syncTx)
        {
            await _codeCounters.SyncLastNumberIfHigherAsync(CodeCounterType.Customer, normalized, syncTx, cancellationToken);
        }

        return normalized;
    }
}
