namespace Byggevaernet.Shared.Dokumenter;

public sealed record OekonomiskForholdDto(
    string Beskrivelse,
    string Citat,
    int Sidenummer,
    bool Verificeret,
    string Forklaring);
