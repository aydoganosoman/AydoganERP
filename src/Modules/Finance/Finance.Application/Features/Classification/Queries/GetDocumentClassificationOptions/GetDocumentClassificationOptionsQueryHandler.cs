using BuildingBlocks.Application.Messaging;
using Shared.Contracts;
using Shared.Contracts.Enums;

namespace Finance.Application.Features.Classification.Queries.GetDocumentClassificationOptions;

public class GetDocumentClassificationOptionsQueryHandler
    : IQueryHandler<GetDocumentClassificationOptionsQuery, ClassificationOptions>
{
    private readonly IClassificationDirectory? _directory;

    public GetDocumentClassificationOptionsQueryHandler(IEnumerable<IClassificationDirectory> directory) =>
        _directory = directory.FirstOrDefault();

    public async Task<ClassificationOptions> Handle(
        GetDocumentClassificationOptionsQuery request,
        CancellationToken cancellationToken
    ) =>
        _directory is null
            ? new ClassificationOptions([], [], [])
            : await _directory.GetAsync(ClassificationUsage.Document, cancellationToken);
}
