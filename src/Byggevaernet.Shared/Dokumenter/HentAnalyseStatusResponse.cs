namespace Byggevaernet.Shared.Dokumenter;

public sealed record HentAnalyseStatusResponse(
    AnalyseStatus? Status,
    string? Fejlbesked);
