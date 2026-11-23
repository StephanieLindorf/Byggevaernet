namespace Byggevaernet.Shared.Dokumenter;

public sealed record FristDto(
    string Beskrivelse,
    string Citat,
    int Sidenummer,
    bool Verificeret,
    Fristtype Fristtype,
    string? Haendelse,
    int? Antal,
    Enhed? Enhed);
