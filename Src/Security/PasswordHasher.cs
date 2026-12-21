
namespace Security;

using BCrypt.Net;
public static class PasswordHasher
{
    public static string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        return BCrypt.HashPassword(password, workFactor: 12);
    }

    public static bool Verify(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
            return false;

        try
        {
            return BCrypt.Verify(password, storedHash);
        }
        catch (SaltParseException)
        {
            return false;
        }
    }
}
