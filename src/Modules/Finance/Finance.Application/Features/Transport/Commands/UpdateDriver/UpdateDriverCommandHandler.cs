using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transport.Common;
using Finance.Application.Features.Transport.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Transport.Commands.UpdateDriver;

public class UpdateDriverCommandHandler : ICommandHandler<UpdateDriverCommand, DriverDto>
{
    private readonly IFinanceDbContext _db;

    public UpdateDriverCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task<DriverDto> Handle(UpdateDriverCommand request, CancellationToken cancellationToken)
    {
        var driver =
            await _db.Drivers.FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Driver), request.Id);
        driver.Update(request.FirstName, request.LastName, request.IdNumber, request.Phone, request.IsActive);
        await TransportRules.EnsureUniqueDriverAsync(_db, driver.IdNumber, driver.Id, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return DriverDto.From(driver);
    }
}
