using System.Text.RegularExpressions;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Api.Analyser.Efterbehandling;

public static partial class FristDatoAflaeser
{
    public const string DatoenKunneIkkeAflaeses = "Datoen kunne ikke aflæses";
    public const string RegnesIArbejdsdage = "Regnes i arbejdsdage";
    public const string RegnesIHverdage = "Regnes i hverdage";
    public const string AfhaengerAfEnHaendelse = "Afhænger af en hændelse";

    private static readonly string[] maaneder =
    [
        "januar",
        "februar",
        "marts",
        "april",
        "maj",
        "juni",
        "juli",
        "august",
        "september",
        "oktober",
        "november",
        "december"
    ];

    public static FristDatoResultat Aflaes(
        string citat,
        Fristtype fristtype,
        Enhed? enhed)
    {
        if (fristtype == Fristtype.Relativ)
        {
            return new FristDatoResultat(
                null,
                enhed switch
                {
                    Enhed.Arbejdsdage => RegnesIArbejdsdage,
                    Enhed.Hverdage => RegnesIHverdage,
                    _ => AfhaengerAfEnHaendelse
                });
        }

        var kandidater = new List<(int Dag, int Maaned, int Aar)>();
        kandidater.AddRange(
            DanskMaanedsdatoRegex().Matches(citat)
                .Select(match => (
                    int.Parse(match.Groups["dag"].Value),
                    Array.IndexOf(
                        maaneder,
                        match.Groups["maaned"].Value.ToLowerInvariant()) + 1,
                    int.Parse(match.Groups["aar"].Value))));
        kandidater.AddRange(
            DagMaanedAarMedSkraastregRegex().Matches(citat)
                .Select(match => (
                    int.Parse(match.Groups["dag"].Value),
                    int.Parse(match.Groups["maaned"].Value),
                    int.Parse(match.Groups["aar"].Value))));
        kandidater.AddRange(
            DagMaanedAarMedBindestregRegex().Matches(citat)
                .Select(match => (
                    int.Parse(match.Groups["dag"].Value),
                    int.Parse(match.Groups["maaned"].Value),
                    int.Parse(match.Groups["aar"].Value))));
        kandidater.AddRange(
            DagMaanedAarMedPunktumRegex().Matches(citat)
                .Select(match => (
                    int.Parse(match.Groups["dag"].Value),
                    int.Parse(match.Groups["maaned"].Value),
                    int.Parse(match.Groups["aar"].Value))));

        if (kandidater.Count != 1)
        {
            return new FristDatoResultat(null, DatoenKunneIkkeAflaeses);
        }

        var kandidat = kandidater[0];
        if (!ErGyldigDato(kandidat.Dag, kandidat.Maaned, kandidat.Aar))
        {
            return new FristDatoResultat(null, DatoenKunneIkkeAflaeses);
        }

        return new FristDatoResultat(
            new DateOnly(kandidat.Aar, kandidat.Maaned, kandidat.Dag),
            null);
    }

    private static bool ErGyldigDato(int dag, int maaned, int aar) =>
        aar is >= 1 and <= 9999
        && maaned is >= 1 and <= 12
        && dag >= 1
        && dag <= DateTime.DaysInMonth(aar, maaned);

    [GeneratedRegex(
        @"(?<![0-9])(?<dag>[0-9]{1,2})\.\s+(?<maaned>[Jj]anuar|[Ff]ebruar|[Mm]arts|[Aa]pril|[Mm]aj|[Jj]uni|[Jj]uli|[Aa]ugust|[Ss]eptember|[Oo]ktober|[Nn]ovember|[Dd]ecember)\s+(?<aar>[0-9]{4})(?![0-9])",
        RegexOptions.CultureInvariant)]
    private static partial Regex DanskMaanedsdatoRegex();

    [GeneratedRegex(
        @"(?<![0-9])(?<dag>[0-9]{1,2})/(?<maaned>[0-9]{1,2})-(?<aar>[0-9]{4})(?![0-9])",
        RegexOptions.CultureInvariant)]
    private static partial Regex DagMaanedAarMedSkraastregRegex();

    [GeneratedRegex(
        @"(?<![0-9])(?<dag>[0-9]{2})-(?<maaned>[0-9]{2})-(?<aar>[0-9]{4})(?![0-9])",
        RegexOptions.CultureInvariant)]
    private static partial Regex DagMaanedAarMedBindestregRegex();

    [GeneratedRegex(
        @"(?<![0-9])(?<dag>[0-9]{2})\.(?<maaned>[0-9]{2})\.(?<aar>[0-9]{4})(?![0-9])",
        RegexOptions.CultureInvariant)]
    private static partial Regex DagMaanedAarMedPunktumRegex();
}

public sealed record FristDatoResultat(DateOnly? Dato, string? Aarsag);
