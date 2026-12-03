namespace Byggevaernet.Shared.Analyser;

public sealed record HentAnalyseFundResponse(
    IReadOnlyList<FristDto>? Frister,
    IReadOnlyList<OekonomiskForholdDto>? OekonomiskeForhold);
