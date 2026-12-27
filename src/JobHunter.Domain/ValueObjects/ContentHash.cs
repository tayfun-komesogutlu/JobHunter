using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace JobHunter.Domain.ValueObjects;

public static class ContentHash
    {
    public static string Generate(string company, string title)
    {
        var normalizedCompany = Normalize(company);
        var normalizedTitle = Normalize(title);
        var combined = $"{normalizedCompany}|{normalizedTitle}";

        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(combined);
        var hashBytes = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private static string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Lowercase, remove non-alphanumeric characters or normalize whitespace
        var lower = input.Trim().ToLowerInvariant();
        var cleaned = Regex.Replace(lower, @"\s+", " ");
        // Optionally remove punctuation for robust matching
        cleaned = Regex.Replace(cleaned, @"[^\w\s]", "");
        return cleaned.Trim();
    }
}
