using System.Globalization;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Client.Dokumenter;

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

    public static IReadOnlyList<AnalyseStatusVisning> AnalyseStatusser { get; } =
    [
        new(AnalyseStatus.Afventer, "Afventer"),
        new(AnalyseStatus.IGang, "I gang"),
        new(AnalyseStatus.Faerdig, "Færdig"),
        new(AnalyseStatus.Fejlet, "Fejlet")
    ];

    public static string HentVisningsnavn(DokumentKategori kategori) =>
        Kategorier.FirstOrDefault(visning => visning.Vaerdi == kategori)?.Navn
        ?? throw new ArgumentOutOfRangeException(nameof(kategori), kategori, null);

    public static string HentVisningsnavn(AnalyseStatus status) =>
        AnalyseStatusser.FirstOrDefault(visning => visning.Vaerdi == status)?.Navn
        ?? throw new ArgumentOutOfRangeException(nameof(status), status, null);

    public static string HentVisningsnavn(Fristtype fristtype) =>
        fristtype switch
        {
            Fristtype.Absolut => "Fast dato",
            Fristtype.Relativ => "Afhænger af en hændelse",
            _ => throw new ArgumentOutOfRangeException(nameof(fristtype), fristtype, null)
        };

    public static string HentVisningsnavn(Enhed enhed, int antal) =>
        (enhed, antal == 1) switch
        {
            (Enhed.Dage, true) => "dag",
            (Enhed.Dage, false) => "dage",
            (Enhed.Uger, true) => "uge",
            (Enhed.Uger, false) => "uger",
            (Enhed.Maaneder, true) => "måned",
            (Enhed.Maaneder, false) => "måneder",
            (Enhed.Hverdage, true) => "hverdag",
            (Enhed.Hverdage, false) => "hverdage",
            (Enhed.Arbejdsdage, true) => "arbejdsdag",
            (Enhed.Arbejdsdage, false) => "arbejdsdage",
            _ => throw new ArgumentOutOfRangeException(nameof(enhed), enhed, null)
        };

    public static string FormaterFrist(FristDto frist)
    {
        var detaljer = frist.Fristtype == Fristtype.Relativ
            ? $"{HentVisningsnavn(frist.Fristtype)}: {frist.Haendelse}"
            : HentVisningsnavn(frist.Fristtype);

        if (frist.Antal is int antal && frist.Enhed is Enhed enhed)
        {
            detaljer += $" ({antal} {HentVisningsnavn(enhed, antal)})";
        }

        return detaljer;
    }

    public static string FormaterHaendelse(FristDto frist)
    {
        var detaljer = $"Hændelse: {frist.Haendelse}";

        if (frist.Antal is int antal && frist.Enhed is Enhed enhed)
        {
            detaljer += $" ({antal} {HentVisningsnavn(enhed, antal)})";
        }

        return detaljer;
    }

    public const string GenanalyseBekraeftelseTekst =
        "De eksisterende fund slettes.";

    public const string DisclaimerTekst =
        "Analysen er lavet med AI og er et supplement til, ikke en erstatning for, professionel rådgivning. Kontrollér fundene i dokumentet, og spørg din rådgiver eller entreprenør, hvis du er i tvivl.";

    public const string OverblikTomTilstandTekst =
        "Du har endnu ingen analyserede dokumenter. Upload et dokument, og start en analyse for at se dine frister og økonomiske forhold her.";

    public const string OverblikIngenFristerTekst =
        "Der er ingen frister i de analyserede dokumenter.";

    public const string OverblikIngenOekonomiskeForholdTekst =
        "Der er ingen økonomiske forhold i de analyserede dokumenter.";

    public const string TidslinjeOverskredneOverskrift =
        "Overskredne frister";

    public const string TidslinjeKommendeOverskrift =
        "Kommende frister";

    public const string TidslinjeUdenDatoOverskrift =
        "Uden dato";

    public const string TidslinjeFremhaevetMaerke =
        "Inden for 14 dage";

    public static string HentBeskedOmIkkeAnalyserbart(Analysegrundlag analysegrundlag) =>
        analysegrundlag switch
        {
            Analysegrundlag.ForLang =>
                "kan ikke analyseres, fordi det har mere end 15 sider.",
            Analysegrundlag.Scannet =>
                "kan ikke analyseres, fordi det er scannet.",
            _ => throw new ArgumentOutOfRangeException(
                nameof(analysegrundlag),
                analysegrundlag,
                null)
        };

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

    public static string FormaterFristdato(DateOnly dato) =>
        dato.ToString("d. MMMM yyyy", DanskKultur);
}

public sealed record DokumentKategoriVisning(DokumentKategori Vaerdi, string Navn);

public sealed record AnalyseStatusVisning(AnalyseStatus Vaerdi, string Navn);
