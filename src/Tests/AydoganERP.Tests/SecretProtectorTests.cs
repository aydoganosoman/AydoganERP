using System.Security.Cryptography;
using BuildingBlocks.Infrastructure.Security;
using Microsoft.Extensions.Configuration;

namespace AydoganERP.Tests;

public class SecretProtectorTests
{
    private static readonly string KeyA = Convert.ToBase64String(Enumerable.Repeat((byte)1, 32).ToArray());
    private static readonly string KeyB = Convert.ToBase64String(Enumerable.Repeat((byte)2, 32).ToArray());

    [Fact]
    public void RoundTrip_ReturnsOriginal_AndHidesPlaintext()
    {
        var protector = Create("a", ("a", KeyA));

        var protectedValue = protector.Protect("gizli-parola", "purpose");

        Assert.DoesNotContain("gizli-parola", protectedValue);
        Assert.StartsWith("v1.a.", protectedValue);
        Assert.Equal("gizli-parola", protector.Unprotect(protectedValue, "purpose"));
    }

    [Fact]
    public void SamePlaintext_EncryptsDifferentlyEachTime()
    {
        var protector = Create("a", ("a", KeyA));

        Assert.NotEqual(protector.Protect("x", "p"), protector.Protect("x", "p"));
    }

    [Fact]
    public void WrongPurpose_FailsToDecrypt()
    {
        var protector = Create("a", ("a", KeyA));
        var protectedValue = protector.Protect("gizli", "einvoice-password:company-a");

        Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(protectedValue, "einvoice-password:company-b"));
    }

    [Fact]
    public void TamperedCiphertext_FailsToDecrypt()
    {
        var protector = Create("a", ("a", KeyA));
        var parts = protector.Protect("gizli", "p").Split('.');
        var cipher = Convert.FromBase64String(parts[3]);
        cipher[0] ^= 0xFF;
        parts[3] = Convert.ToBase64String(cipher);

        Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(string.Join('.', parts), "p"));
    }

    [Fact]
    public void RotatedKey_StillDecryptsOldValues()
    {
        var oldValue = Create("a", ("a", KeyA)).Protect("gizli", "p");

        var rotated = Create("b", ("a", KeyA), ("b", KeyB));

        Assert.Equal("gizli", rotated.Unprotect(oldValue, "p"));
        Assert.StartsWith("v1.b.", rotated.Protect("yeni", "p"));
    }

    [Fact]
    public void RemovedKey_CannotDecrypt()
    {
        var oldValue = Create("a", ("a", KeyA)).Protect("gizli", "p");

        Assert.ThrowsAny<CryptographicException>(() => Create("b", ("b", KeyB)).Unprotect(oldValue, "p"));
    }

    [Theory]
    [InlineData("missing", "a", "AAAA")]
    [InlineData("a", "a", "AAAA")]
    [InlineData("a.b", "a.b", null)]
    public void BadConfiguration_IsRejected(string activeKeyId, string keyId, string? key)
    {
        Assert.Throws<InvalidOperationException>(() => Create(activeKeyId, (keyId, key ?? KeyA)));
    }

    private static AesGcmSecretProtector Create(string activeKeyId, params (string Id, string Key)[] keys)
    {
        var settings = new Dictionary<string, string?> { ["Encryption:ActiveKeyId"] = activeKeyId };
        foreach (var (id, key) in keys)
        {
            settings[$"Encryption:Keys:{id}"] = key;
        }

        return new AesGcmSecretProtector(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
    }
}
