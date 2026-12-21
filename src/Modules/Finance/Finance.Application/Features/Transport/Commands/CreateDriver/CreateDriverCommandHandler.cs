using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transport.Common;
using Finance.Application.Features.Transport.Dtos;
using Finance.Domain.Entities;

namespace Finance.Application.Features.Transport.Commands.CreateDriver;

public class CreateDriverCommandHandler : ICommandHandler<CreateDriverCommand, DriverDto>
{
    private readonly IFinanceDbContext _db;

    public CreateDriverCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task<DriverDto> Handle(CreateDriverCommand request, CancellationToken cancellationToken)
    {
        var driver = Driver.Create(request.FirstName, request.LastName, request.IdNumber, request.Phone, request.IsActive);
        await TransportRules.EnsureUniqueDriverAsync(_db, driver.IdNumber, null, cancellationToken);
        _db.Drivers.Add(driver);
        await _db.SaveChangesAsync(cancellationToken);
        return DriverDto.From(driver);
    }
}
