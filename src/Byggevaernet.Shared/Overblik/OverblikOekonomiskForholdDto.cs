using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Shared.Overblik;

public sealed record OverblikOekonomiskForholdDto(
    Guid DokumentId,
    string Dokumentnavn,
    OekonomiskForholdDto Forhold);
