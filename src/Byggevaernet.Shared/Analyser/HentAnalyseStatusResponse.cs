namespace Byggevaernet.Shared.Analyser;

public sealed record HentAnalyseStatusResponse(
    AnalyseStatus? Status,
    string? Fejlbesked);
