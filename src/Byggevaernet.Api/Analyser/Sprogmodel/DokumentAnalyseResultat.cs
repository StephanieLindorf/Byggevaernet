using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Api.Analyser.Sprogmodel;

public sealed record DokumentAnalyseResultat(
    IReadOnlyList<FristAnalyseResultat> Frister,
    IReadOnlyList<OekonomiskForholdAnalyseResultat> OekonomiskeForhold)
{
    public string? RaaModelsvar { get; init; }

    public static DokumentAnalyseResultat Tomt { get; } = new([], []);

    public override string ToString() =>
        $"{nameof(DokumentAnalyseResultat)} {{ Frister = {Frister.Count}, OekonomiskeForhold = {OekonomiskeForhold.Count} }}";
}

public sealed record FristAnalyseResultat(
    string Beskrivelse,
    string Citat,
    int Sidenummer,
    Fristtype Fristtype,
    string? Haendelse,
    int? Antal,
    Enhed? Enhed);

public sealed record OekonomiskForholdAnalyseResultat(
    string Beskrivelse,
    string Citat,
    int Sidenummer,
    string Forklaring);
