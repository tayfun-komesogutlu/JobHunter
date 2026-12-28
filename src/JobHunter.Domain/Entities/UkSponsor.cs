using System.Text;

namespace JobHunter.Domain.Entities;

public class UkSponsor
{
    public int Id { get; set; }
    public string OrganisationName { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? TownCity { get; set; }
    public string? County { get; set; }
    public string? TypeRating { get; set; }
    public string? Route { get; set; }
    public string LastUpdatedUtc { get; set; } = DateTime.UtcNow.ToString("O");

    public static string NormalizeCompanyName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return string.Empty;

        var normalized = name.ToLowerInvariant();
        var sb = new StringBuilder();
        foreach (char c in normalized)
        {
            if (char.IsLetterOrDigit(c) || char.IsWhiteSpace(c))
            {
                sb.Append(c);
            }
            else
            {
                sb.Append(' ');
            }
        }
        normalized = sb.ToString();

        var words = normalized.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var suffixes = new HashSet<string> { "ltd", "limited", "plc", "llp", "inc", "uk", "co", "corp", "company", "corporation", "group", "holdings", "solutions", "services", "technologies", "tech" };
        
        var filteredWords = words.Where(w => !suffixes.Contains(w)).ToList();
        if (!filteredWords.Any())
        {
            filteredWords = words.ToList();
        }

        return string.Join(" ", filteredWords).Trim();
    }
}
