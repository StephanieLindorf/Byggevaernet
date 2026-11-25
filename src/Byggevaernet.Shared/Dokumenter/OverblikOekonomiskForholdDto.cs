namespace Byggevaernet.Shared.Dokumenter;

public sealed record OverblikOekonomiskForholdDto(
    Guid DokumentId,
    string Dokumentnavn,
    OekonomiskForholdDto Forhold);
