namespace Byggevaernet.Shared.Dokumenter;

public sealed record OverblikFristDto(
    Guid DokumentId,
    string Dokumentnavn,
    FristDto Frist);
