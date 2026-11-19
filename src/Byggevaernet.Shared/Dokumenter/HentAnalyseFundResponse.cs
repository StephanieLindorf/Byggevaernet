namespace Byggevaernet.Shared.Dokumenter;

public sealed record HentAnalyseFundResponse(
    IReadOnlyList<FristDto>? Frister,
    IReadOnlyList<OekonomiskForholdDto>? OekonomiskeForhold);
