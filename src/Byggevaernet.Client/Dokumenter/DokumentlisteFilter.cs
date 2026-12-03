using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Client.Dokumenter;

public static class DokumentlisteFilter
{
    public static IReadOnlyList<DokumentlisteFilterValg> Valg { get; } =
    [
        new(null, "Alle dokumenter"),
        .. DokumentFormatering.Kategorier
            .Select(kategori => new DokumentlisteFilterValg(kategori.Vaerdi, kategori.Navn))
    ];

    public static DokumentlisteFilterValg Standardvalg => Valg[0];

    public static DokumentlisteFilterValg NulstilVedTomListe(
        IReadOnlyList<DokumentDto> dokumenter,
        DokumentlisteFilterValg valg) =>
        dokumenter.Count == 0
            ? Standardvalg
            : valg;

    public static IReadOnlyList<DokumentDto> Filtrer(
        IReadOnlyList<DokumentDto> dokumenter,
        DokumentlisteFilterValg valg) =>
        valg.Kategori is null
            ? dokumenter
            : dokumenter.Where(dokument => dokument.Kategori == valg.Kategori).ToArray();
}

public sealed record DokumentlisteFilterValg(DokumentKategori? Kategori, string Navn);
