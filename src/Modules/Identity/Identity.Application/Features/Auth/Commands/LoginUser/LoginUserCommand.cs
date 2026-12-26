using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Auth.Dtos;

namespace Identity.Application.Features.Auth.Commands.LoginUser;

public record LoginUserCommand(
    string Email,
    string Password,
    string? IpAddress = null,
    string? UserAgent = null,
    string? DeviceName = null) : ICommand<LoginResponse?>;
