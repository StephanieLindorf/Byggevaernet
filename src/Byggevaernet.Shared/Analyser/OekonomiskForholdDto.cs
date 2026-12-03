namespace Byggevaernet.Shared.Analyser;

public sealed record OekonomiskForholdDto(
    string Beskrivelse,
    string Citat,
    int Sidenummer,
    bool Verificeret,
    string Forklaring);
