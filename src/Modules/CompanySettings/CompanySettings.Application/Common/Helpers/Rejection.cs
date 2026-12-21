using FluentValidation.Results;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace CompanySettings.Application.Common.Helpers;

internal static class Rejection
{
    public static ValidationException Of(string field, string message) =>
        new(new[] { new ValidationFailure(field, message) });
}
