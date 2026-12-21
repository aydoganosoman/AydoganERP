using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transport.Common;
using Finance.Application.Features.Transport.Dtos;

namespace Finance.Application.Features.Transport.Commands.CreateDriver;

public record CreateDriverCommand(string FirstName, string LastName, string IdNumber, string? Phone = null, bool IsActive = true)
    : ICommand<DriverDto>,
        IFinanceRequest,
        IDriverInput;
