using System.Text;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Storage;

namespace AydoganERP.Tests;

public class StorageTests
{
    private static readonly Guid TenantA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid TenantB = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CompanyA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid CompanyB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid FileId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public void BuildObjectKey_CompanyScopedArea_IncludesTenantAndCompanyPrefix()
    {
        var key = StoragePathBuilder.BuildObjectKey(
            TenantA,
            CompanyA,
            StorageArea.Products,
            "prod-42",
            ".PNG",
            FileId);

        Assert.Equal(
            $"tenants/{TenantA:D}/companies/{CompanyA:D}/products/prod-42/{FileId:N}.png",
            key);
    }

    [Fact]
    public void BuildObjectKey_UsersArea_IsTenantScoped()
    {
        var key = StoragePathBuilder.BuildObjectKey(
            TenantA,
            companyId: null,
            StorageArea.Users,
            "user-1",
            ".webp",
            FileId);

        Assert.Equal($"tenants/{TenantA:D}/users/user-1/{FileId:N}.webp", key);
    }

    [Fact]
    public void BuildObjectKey_CompanyScopedWithoutCompanyId_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            StoragePathBuilder.BuildObjectKey(TenantA, companyId: null, StorageArea.Products, null, ".png", FileId));
    }

    [Theory]
    [InlineData("../other")]
    [InlineData("a/../../b")]
    [InlineData("a\\b")]
    [InlineData("bad name with spaces")]
    public void BuildObjectKey_InvalidSubPath_Throws(string subPath)
    {
        Assert.Throws<ArgumentException>(() =>
            StoragePathBuilder.BuildObjectKey(TenantA, CompanyA, StorageArea.Products, subPath, ".png", FileId));
    }

    [Fact]
    public void EnsureOwnership_MatchingTenantAndCompany_Succeeds()
    {
        var key = StoragePathBuilder.BuildObjectKey(TenantA, CompanyA, StorageArea.Products, "p1", ".jpg", FileId);
        StoragePathBuilder.EnsureOwnership(key, TenantA, CompanyA);
    }

    [Fact]
    public void EnsureOwnership_DifferentTenant_ThrowsForbidden()
    {
        var key = StoragePathBuilder.BuildObjectKey(TenantA, CompanyA, StorageArea.Products, "p1", ".jpg", FileId);
        Assert.Throws<ForbiddenAccessException>(() =>
            StoragePathBuilder.EnsureOwnership(key, TenantB, CompanyA));
    }

    [Fact]
    public void EnsureOwnership_DifferentCompanyInSameTenant_ThrowsForbidden()
    {
        var key = StoragePathBuilder.BuildObjectKey(TenantA, CompanyA, StorageArea.Products, "p1", ".jpg", FileId);
        Assert.Throws<ForbiddenAccessException>(() =>
            StoragePathBuilder.EnsureOwnership(key, TenantA, CompanyB));
    }

    [Theory]
    [InlineData("/tenants/11111111-1111-1111-1111-111111111111/companies/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/products/x.png")]
    [InlineData("tenants/11111111-1111-1111-1111-111111111111/companies/../other/x.png")]
    [InlineData("tenants/11111111-1111-1111-1111-111111111111/unknown/x.png")]
    public void EnsureOwnership_TraversalOrUnknownPrefix_ThrowsForbidden(string badKey)
    {
        Assert.Throws<ForbiddenAccessException>(() =>
            StoragePathBuilder.EnsureOwnership(badKey, TenantA, CompanyA));
    }

    [Fact]
    public void BuildFolderMarkerKeys_ReturnsAllCompanyAreasAndUsers()
    {
        var markers = StoragePathBuilder.BuildFolderMarkerKeys(TenantA, CompanyA);

        Assert.Contains($"tenants/{TenantA:D}/companies/{CompanyA:D}/products/.keep", markers);
        Assert.Contains($"tenants/{TenantA:D}/companies/{CompanyA:D}/branding/.keep", markers);
        Assert.Contains($"tenants/{TenantA:D}/companies/{CompanyA:D}/customers/.keep", markers);
        Assert.Contains($"tenants/{TenantA:D}/companies/{CompanyA:D}/finance/.keep", markers);
        Assert.Contains($"tenants/{TenantA:D}/companies/{CompanyA:D}/einvoice/.keep", markers);
        Assert.Contains($"tenants/{TenantA:D}/users/.keep", markers);
    }

    [Fact]
    public void FileValidator_ValidPng_PassesAndResetsStreamPosition()
    {
        byte[] pngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];
        using var stream = new MemoryStream(pngHeader);

        var request = new FileUploadRequest(StorageArea.Products, stream, "item.png", "image/png", pngHeader.Length);
        FileValidator.Validate(request, FileValidationPresets.Image);

        Assert.Equal(0, stream.Position);
    }

    [Fact]
    public void FileValidator_SpoofedPngMagicBytes_ThrowsValidationException()
    {
        var fakeBytes = Encoding.UTF8.GetBytes("not a real png file");
        using var stream = new MemoryStream(fakeBytes);

        var request = new FileUploadRequest(StorageArea.Products, stream, "fake.png", "image/png", fakeBytes.Length);
        Assert.Throws<ValidationException>(() => FileValidator.Validate(request, FileValidationPresets.Image));
    }

    [Fact]
    public void FileValidator_DisallowedExtension_ThrowsValidationException()
    {
        var exeBytes = Encoding.UTF8.GetBytes("MZ...");
        using var stream = new MemoryStream(exeBytes);

        var request = new FileUploadRequest(StorageArea.Products, stream, "malware.exe", "application/octet-stream", exeBytes.Length);
        Assert.Throws<ValidationException>(() => FileValidator.Validate(request, FileValidationPresets.Image));
    }
}
