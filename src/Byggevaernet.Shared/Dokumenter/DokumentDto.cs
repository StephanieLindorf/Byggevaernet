namespace Byggevaernet.Shared.Dokumenter;

public sealed record DokumentDto(
    Guid Id,
    string Navn,
    DokumentKategori Kategori,
    long Filstoerrelse,
    DateTimeOffset Uploadet,
    int AntalSider,
    Analysegrundlag Analysegrundlag);
