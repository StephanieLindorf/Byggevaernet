namespace Byggevaernet.Shared.Dokumenter;

public sealed record OverblikFristDto(
    Guid DokumentId,
    string Dokumentnavn,
    FristDto Frist)
{
    public DateOnly? Dato { get; init; }

    public FristStatus? Status { get; init; }

    public string? Aarsag { get; init; }
}
