using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Transport.Commands.DeleteDriver;

public class DeleteDriverCommandHandler : ICommandHandler<DeleteDriverCommand, bool>
{
    private readonly IFinanceDbContext _db;

    public DeleteDriverCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task<bool> Handle(DeleteDriverCommand request, CancellationToken cancellationToken)
    {
        var driver =
            await _db.Drivers.FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Driver), request.Id);
        _db.Drivers.Remove(driver);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
