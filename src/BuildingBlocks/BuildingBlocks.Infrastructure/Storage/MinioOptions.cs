namespace BuildingBlocks.Infrastructure.Storage;

public sealed class MinioOptions
{
    public const string SectionName = "Minio";

    public string Endpoint { get; set; } = string.Empty;
    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public bool UseSSL { get; set; }
    public string BucketName { get; set; } = "aydogan-erp";
    public long MaxFileSizeBytes { get; set; } = 20 * 1024 * 1024;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Endpoint))
        {
            throw new InvalidOperationException($"{SectionName}:Endpoint is not configured.");
        }

        if (string.IsNullOrWhiteSpace(AccessKey))
        {
            throw new InvalidOperationException($"{SectionName}:AccessKey is not configured.");
        }

        if (string.IsNullOrWhiteSpace(SecretKey))
        {
            throw new InvalidOperationException($"{SectionName}:SecretKey is not configured.");
        }

        if (string.IsNullOrWhiteSpace(BucketName))
        {
            throw new InvalidOperationException($"{SectionName}:BucketName is not configured.");
        }

        if (MaxFileSizeBytes <= 0)
        {
            throw new InvalidOperationException($"{SectionName}:MaxFileSizeBytes must be greater than zero.");
        }
    }
}
