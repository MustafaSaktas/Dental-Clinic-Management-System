using System.Security.Cryptography;

namespace DentaCare.Helpers;

public static class PasswordHelper
{
    private const int Iterations = 600_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public static string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = DeriveHash(password, salt);

        return $"{Iterations}:{Convert.ToHexString(salt)}:{Convert.ToHexString(hash)}";
    }

    public static bool VerifyPassword(string password, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(storedHash))
            return false;

        // Only accept the supported work factor and two hex digits per byte.
        string[] parts = storedHash.Split(':', 3);
        if (parts.Length != 3 || parts[0] != Iterations.ToString() ||
            parts[1].Length != SaltSize * 2 || parts[2].Length != HashSize * 2)
            return false;

        try
        {
            byte[] salt = Convert.FromHexString(parts[1]);
            byte[] expectedHash = Convert.FromHexString(parts[2]);
            byte[] actualHash = DeriveHash(password, salt);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] DeriveHash(string password, byte[] salt)
    {
        return Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
    }
}
