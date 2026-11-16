using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Api.Services;

public sealed record DokumentAnalyseResultat(
    IReadOnlyList<FristAnalyseResultat> Frister,
    IReadOnlyList<OekonomiskForholdAnalyseResultat> OekonomiskeForhold)
{
    public static DokumentAnalyseResultat Tomt { get; } = new([], []);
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
