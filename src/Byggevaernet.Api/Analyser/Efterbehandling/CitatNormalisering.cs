using System.Text.RegularExpressions;

namespace Byggevaernet.Api.Analyser.Efterbehandling;

public static partial class CitatNormalisering
{
    [GeneratedRegex(@"(?<=\p{L})\s*[-\u2010\u00AD]\s*(?=\p{L})", RegexOptions.CultureInvariant)]
    private static partial Regex OrddelingRegex();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();

    public static string Normaliser(string tekst)
    {
        ArgumentNullException.ThrowIfNull(tekst);
        var udenOrddeling = OrddelingRegex().Replace(tekst, string.Empty);
        return WhitespaceRegex().Replace(udenOrddeling, " ").Trim();
    }
}
