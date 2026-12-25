using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Domain;
using FluentValidation.Results;
using EInvoice.Domain.Enums;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace EInvoice.Application.Features.Submissions.Queries.ListSubmissions;

/// <param name="From">First queue day in Turkey's calendar; <paramref name="To"/> is the last, included.</param>
/// <param name="Search">Part of the document number, or of the receiver's name or tax number.</param>
/// <param name="Statuses">Submissions in any of these statuses; all when null or empty.</param>
public record ListSubmissionsQuery(IReadOnlyList<SubmissionStatus>? Statuses, int Page = 1, int PageSize = 20, DateOnly? From = null,
    DateOnly? To = null, string? Search = null) : IQuery<PagedResult<SubmissionDto>>, IEInvoiceRequest
{
    /// <summary>
    /// Reads a query string's status: one value or several separated by commas ("6,5"), as numbers or names.
    /// Unknown values are a validation error.
    /// </summary>
    public static IReadOnlyList<SubmissionStatus> ParseStatuses(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var statuses = new List<SubmissionStatus>();
        foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Enum.TryParse<SubmissionStatus>(part, true, out var status) || !Enum.IsDefined(status))
            {
                throw new ValidationException(new[] { new ValidationFailure("status", $"'{part}' bilinen bir gönderim durumu değil.") });
            }

            statuses.Add(status);
        }

        return statuses.Distinct().ToList();
    }
}
