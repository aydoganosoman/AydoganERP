using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Common;
using EInvoice.Abstractions;
using Microsoft.Extensions.Logging;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace EInvoice.Application.Features.Submissions.Common;

internal static class BulkErrors
{
    /// <summary>Why one document of a bulk request failed, in words for the person who asked.</summary>
    public static string Reason(Exception exception, ILogger logger, Guid documentId)
    {
        switch (exception)
        {
            case ValidationException validation:
                return string.Join(" ", validation.Errors.Values.SelectMany(m => m));
            case NotFoundException:
                return "Belge bulunamadı.";
            case DomainException
            or BusinessRuleValidationException
            or IntegratorRejectedException:
                return exception.Message;
            case IntegratorUnavailableException:
                return "Entegratöre şu an ulaşılamıyor.";
            default:
                logger.LogError(exception, "Bulk e-document request failed for {DocumentId}", documentId);
                return "Beklenmeyen bir hata oluştu.";
        }
    }
}
