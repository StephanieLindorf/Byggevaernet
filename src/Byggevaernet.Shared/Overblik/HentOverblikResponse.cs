namespace Byggevaernet.Shared.Overblik;

public sealed record HentOverblikResponse(
    int AntalFaerdigeAnalyser,
    IReadOnlyList<OverblikFristDto> Frister,
    IReadOnlyList<OverblikOekonomiskForholdDto> OekonomiskeForhold);
