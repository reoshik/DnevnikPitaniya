using System.Security.Cryptography;

namespace DnevnikPitaniya;

public static class PasswordHasher
{
    private const int Iterations = 600000;
    public static string Hash(string password)
    {
        if (password.Length is < 8 or > 128)
            throw new ArgumentException("Пароль должен содержать от 8 до 128 символов.");
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2-sha256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }
    public static bool IsValidFormat(string? encoded) => TryRead(encoded, out _, out _);
    public static bool Verify(string password, string? encoded)
    {
        if (password.Length > 128 || !TryRead(encoded, out var salt, out var expected)) return false;
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
    private static bool TryRead(string? encoded, out byte[] salt, out byte[] hash)
    {
        salt = []; hash = [];
        if (encoded == null || encoded.Length > 512) return false;
        var parts = encoded.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2-sha256" || parts[1] != Iterations.ToString()) return false;
        try { salt = Convert.FromBase64String(parts[2]); hash = Convert.FromBase64String(parts[3]); }
        catch (FormatException) { return false; }
        return salt.Length == 16 && hash.Length == 32;
    }
}
