using System.Text.RegularExpressions;

namespace SkyRoute.Domain.Common;

public static partial class DocumentRules
{
    public static string Normalize(DocumentType type, string? number)
    {
        var trimmed = number?.Trim() ?? string.Empty;
        return type == DocumentType.Passport ? trimmed.ToUpperInvariant() : trimmed;
    }

    public static bool IsValid(DocumentType type, string? number)
    {
        var normalized = Normalize(type, number);
        return type switch
        {
            DocumentType.Passport => PassportPattern().IsMatch(normalized),
            DocumentType.NationalId => NationalIdPattern().IsMatch(normalized),
            _ => false
        };
    }

    public static string Message(DocumentType type) => type switch
    {
        DocumentType.Passport => "Passport number must be 6 to 9 letters or digits.",
        DocumentType.NationalId => "National ID must be 7 or 8 digits.",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown document type.")
    };

    [GeneratedRegex("^[A-Z0-9]{6,9}$", RegexOptions.CultureInvariant)]
    private static partial Regex PassportPattern();

    [GeneratedRegex(@"^\d{7,8}$", RegexOptions.CultureInvariant)]
    private static partial Regex NationalIdPattern();
}
