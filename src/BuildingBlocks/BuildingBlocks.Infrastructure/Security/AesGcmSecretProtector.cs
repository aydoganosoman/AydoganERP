using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BuildingBlocks.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;

namespace BuildingBlocks.Infrastructure.Security;

/// <summary>
/// AES-256-GCM with versioned keys from configuration ("Encryption:ActiveKeyId" and
/// "Encryption:Keys:{id}", 32 bytes in base64). Values look like "v1.{keyId}.{nonce}.{ciphertext}",
/// so a new active key can be introduced while old values still decrypt with their own key.
/// </summary>
public sealed class AesGcmSecretProtector : ISecretProtector
{
    private const string Version = "v1";
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly string _activeKeyId;
    private readonly IReadOnlyDictionary<string, byte[]> _keys;

    public AesGcmSecretProtector(IConfiguration configuration)
    {
        var section = configuration.GetSection("Encryption");
        _activeKeyId = section["ActiveKeyId"]
            ?? throw new InvalidOperationException("Encryption:ActiveKeyId is not configured.");

        _keys = section.GetSection("Keys").GetChildren().ToDictionary(key => key.Key, key => ParseKey(key.Key, key.Value));

        if (!_keys.ContainsKey(_activeKeyId))
        {
            throw new InvalidOperationException($"Encryption:Keys:{_activeKeyId} is not configured.");
        }
    }

    public string Protect(string plaintext, string purpose)
    {
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var data = Encoding.UTF8.GetBytes(plaintext);
        var cipher = new byte[data.Length + TagSize];

        using var aes = new AesGcm(_keys[_activeKeyId], TagSize);
        aes.Encrypt(nonce, data, cipher.AsSpan(0, data.Length), cipher.AsSpan(data.Length), Encoding.UTF8.GetBytes(purpose));

        return string.Join('.', Version, _activeKeyId, Convert.ToBase64String(nonce), Convert.ToBase64String(cipher));
    }

    public string Unprotect(string protectedValue, string purpose)
    {
        var parts = protectedValue.Split('.');
        if (parts.Length != 4 || parts[0] != Version || !_keys.TryGetValue(parts[1], out var key))
        {
            throw new CryptographicException("The protected value has an unknown format or key.");
        }

        var nonce = Convert.FromBase64String(parts[2]);
        var cipher = Convert.FromBase64String(parts[3]);
        if (cipher.Length < TagSize)
        {
            throw new CryptographicException("The protected value is truncated.");
        }

        var data = new byte[cipher.Length - TagSize];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(nonce, cipher.AsSpan(0, data.Length), cipher.AsSpan(data.Length), data, Encoding.UTF8.GetBytes(purpose));

        return Encoding.UTF8.GetString(data);
    }

    private static byte[] ParseKey(string id, string? value)
    {
        if (string.IsNullOrEmpty(id) || !id.All(char.IsAsciiLetterOrDigit))
        {
            throw new InvalidOperationException("Encryption key ids must be letters and digits only.");
        }

        var key = Convert.FromBase64String(value ?? string.Empty);
        return key.Length == 32
            ? key
            : throw new InvalidOperationException($"Encryption:Keys:{id} must be 32 bytes in base64.");
    }
}
