using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Shared.Overblik;

public sealed record OverblikFristDto(
    Guid DokumentId,
    string Dokumentnavn,
    FristDto Frist)
{
    public DateOnly? Dato { get; init; }

    public FristStatus? Status { get; init; }

    public string? Aarsag { get; init; }
}
