namespace SystemReference.Contracts;

/// <summary>Checks tax codes against GİB's lists, for modules that store them on cards and documents.</summary>
public interface ITaxCodeDirectory
{
    /// <summary>
    /// The first of the given codes that is not on its list, worded for the person who entered it; null when all are known.
    /// Empty codes are skipped.
    /// </summary>
    Task<string?> FindProblemAsync(
        IEnumerable<string?> vatExemptionCodes,
        IEnumerable<string?> withholdingCodes,
        CancellationToken cancellationToken = default
    );
}
