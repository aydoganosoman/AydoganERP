namespace BuildingBlocks.Application.Common.Interfaces;

/// <summary>
/// Encrypts secrets such as integrator passwords. The purpose binds a ciphertext to where it
/// belongs (for example one company's setting); decrypting with another purpose fails.
/// </summary>
public interface ISecretProtector
{
    string Protect(string plaintext, string purpose);
    string Unprotect(string protectedValue, string purpose);
}
