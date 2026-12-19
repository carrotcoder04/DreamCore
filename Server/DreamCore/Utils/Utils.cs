using System.Security.Cryptography;

namespace DreamCore.Utils;

public static class Utils
{
    public static string GenerateSecureString(int length)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        var result = new char[length];
        var buffer = RandomNumberGenerator.GetBytes(length);
        for (var i = 0; i < length; i++)
        {
            result[i] = chars[buffer[i] % chars.Length];
        }
        return new string(result);
    }
}
