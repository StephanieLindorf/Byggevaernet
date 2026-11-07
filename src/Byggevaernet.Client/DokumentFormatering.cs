using System.Globalization;
using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Client;

public static class DokumentFormatering
{
    private static readonly CultureInfo DanskKultur = CultureInfo.GetCultureInfo("da-DK");

    private static readonly string[] Filstoerrelsesenheder =
    [
        "B",
        "KB",
        "MB",
        "GB",
        "TB"
    ];

    public static IReadOnlyList<DokumentKategoriVisning> Kategorier { get; } =
    [
        new(DokumentKategori.Tilbud, "Tilbud"),
        new(DokumentKategori.Kontrakt, "Kontrakt"),
        new(DokumentKategori.Tegninger, "Tegninger"),
        new(DokumentKategori.Tidsplan, "Tidsplan"),
        new(DokumentKategori.Byggetilladelse, "Byggetilladelse"),
        new(DokumentKategori.FinansieringLaaneaftale, "Finansiering/Låneaftale"),
        new(DokumentKategori.Andet, "Andet")
    ];

    public static string HentVisningsnavn(DokumentKategori kategori) =>
        Kategorier.FirstOrDefault(visning => visning.Vaerdi == kategori)?.Navn
        ?? throw new ArgumentOutOfRangeException(nameof(kategori), kategori, null);

    public static string FormaterFilstoerrelse(long bytes)
    {
        if (bytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bytes));
        }

        var stoerrelse = (decimal)bytes;
        var enhedsindeks = 0;
        while (stoerrelse >= 1024 && enhedsindeks < Filstoerrelsesenheder.Length - 1)
        {
            stoerrelse /= 1024;
            enhedsindeks++;
        }

        return $"{stoerrelse.ToString("0.#", DanskKultur)} {Filstoerrelsesenheder[enhedsindeks]}";
    }

    public static string FormaterDato(DateTimeOffset dato) =>
        dato.ToLocalTime().ToString("dd-MM-yyyy", DanskKultur);
}

public sealed record DokumentKategoriVisning(DokumentKategori Vaerdi, string Navn);
