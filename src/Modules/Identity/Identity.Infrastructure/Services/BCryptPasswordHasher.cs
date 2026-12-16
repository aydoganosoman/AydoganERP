using Identity.Domain.Interfaces;
using BCryptNet = BCrypt.Net.BCrypt;

namespace Identity.Infrastructure.Services;

public class BCryptPasswordHasher : IPasswordHasher
{
    public string HashPassword(string password)
    {
        return BCryptNet.HashPassword(password);
    }

    public bool VerifyPassword(string password, string hashedPassword)
    {
        try
        {
            return BCryptNet.Verify(password, hashedPassword);
        }
        catch
        {
            return false;
        }
    }
}
