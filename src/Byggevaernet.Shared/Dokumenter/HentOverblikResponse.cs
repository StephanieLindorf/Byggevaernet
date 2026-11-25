namespace Byggevaernet.Shared.Dokumenter;

public sealed record HentOverblikResponse(
    int AntalFaerdigeAnalyser,
    IReadOnlyList<OverblikFristDto> Frister,
    IReadOnlyList<OverblikOekonomiskForholdDto> OekonomiskeForhold);
