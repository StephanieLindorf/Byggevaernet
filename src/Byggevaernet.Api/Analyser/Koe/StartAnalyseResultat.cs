namespace Byggevaernet.Api.Analyser.Koe;

public sealed record StartAnalyseResultat(
    bool DokumentFindes,
    Guid? AnalyseId,
    string? Fejlbesked)
{
    public static StartAnalyseResultat IkkeFundet { get; } = new(false, null, null);

    public static StartAnalyseResultat Startet(Guid analyseId) =>
        new(true, analyseId, null);

    public static StartAnalyseResultat Fejlet(string fejlbesked) =>
        new(true, null, fejlbesked);
}
