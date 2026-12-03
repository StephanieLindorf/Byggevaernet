using Byggevaernet.Client;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Client.Dokumenter;
using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Tests.Dokumenter;

public sealed class DokumentlisteFilterTests
{
    [Fact]
    public void DokumentlisteFilter_StandardvalgErAlleDokumenter()
    {
        Assert.Equal(DokumentlisteFilter.Valg[0], DokumentlisteFilter.Standardvalg);
        Assert.Null(DokumentlisteFilter.Standardvalg.Kategori);
        Assert.Equal("Alle dokumenter", DokumentlisteFilter.Standardvalg.Navn);
    }

    [Fact]
    public void DokumentlisteFilter_ValgErAlleDokumenterEfterfulgtAfKategorierneIRaekkefoelge()
    {
        var forventedeValg = new (DokumentKategori? Kategori, string Navn)[]
        {
            (null, "Alle dokumenter"),
            (DokumentKategori.Tilbud, "Tilbud"),
            (DokumentKategori.Kontrakt, "Kontrakt"),
            (DokumentKategori.Tegninger, "Tegninger"),
            (DokumentKategori.Tidsplan, "Tidsplan"),
            (DokumentKategori.Byggetilladelse, "Byggetilladelse"),
            (DokumentKategori.FinansieringLaaneaftale, "Finansiering/Låneaftale"),
            (DokumentKategori.Andet, "Andet")
        };

        Assert.Equal(forventedeValg.Length, DokumentlisteFilter.Valg.Count);
        Assert.Equal(
            DokumentFormatering.Kategorier.Count + 1,
            DokumentlisteFilter.Valg.Count);

        for (var indeks = 0; indeks < forventedeValg.Length; indeks++)
        {
            Assert.Equal(forventedeValg[indeks].Kategori, DokumentlisteFilter.Valg[indeks].Kategori);
            Assert.Equal(forventedeValg[indeks].Navn, DokumentlisteFilter.Valg[indeks].Navn);
        }

        for (var indeks = 0; indeks < DokumentFormatering.Kategorier.Count; indeks++)
        {
            Assert.Equal(
                DokumentFormatering.Kategorier[indeks].Vaerdi,
                DokumentlisteFilter.Valg[indeks + 1].Kategori);
            Assert.Equal(
                DokumentFormatering.Kategorier[indeks].Navn,
                DokumentlisteFilter.Valg[indeks + 1].Navn);
        }
    }

    [Fact]
    public void NulstilVedTomListe_GiverStandardvalgNaarListenErTom()
    {
        var valg = DokumentlisteFilter.Valg.Single(
            valgmulighed => valgmulighed.Kategori == DokumentKategori.Kontrakt);

        var resultat = DokumentlisteFilter.NulstilVedTomListe([], valg);

        Assert.Equal(DokumentlisteFilter.Standardvalg, resultat);
    }

    [Fact]
    public void NulstilVedTomListe_BevarerValgetNaarListenIkkeErTom()
    {
        var valg = DokumentlisteFilter.Valg.Single(
            valgmulighed => valgmulighed.Kategori == DokumentKategori.Kontrakt);
        var dokumenter = new[]
        {
            Dokument("Kontrakt", DokumentKategori.Kontrakt)
        };

        var resultat = DokumentlisteFilter.NulstilVedTomListe(dokumenter, valg);

        Assert.Equal(DokumentKategori.Kontrakt, resultat.Kategori);
    }

    [Theory]
    [MemberData(nameof(KategoriOgForventedeNavne))]
    public void US_3_2_Kriterie1_FiltrererEfterValgtDokumenttype(
        DokumentKategori kategori,
        string[] forventedeNavne)
    {
        var dokumenter = Testdokumenter();
        var valg = DokumentlisteFilter.Valg.Single(val => val.Kategori == kategori);

        var resultat = DokumentlisteFilter.Filtrer(dokumenter, valg);

        Assert.Equal(forventedeNavne, resultat.Select(dokument => dokument.Navn));
    }

    [Fact]
    public void US_3_2_Kriterie2_ViserAlleDokumenterVedValgetAlleDokumenter()
    {
        var dokumenter = Testdokumenter();

        var resultat = DokumentlisteFilter.Filtrer(
            dokumenter,
            DokumentlisteFilter.Standardvalg);

        Assert.Equal(
            [
                "Kontrakt",
                "Tilbud",
                "Andet",
                "Tegninger",
                "Tilbud 2",
                "Finansiering",
                "Tidsplan",
                "Byggetilladelse",
                "Kontrakt 2"
            ],
            resultat.Select(dokument => dokument.Navn));
    }

    [Fact]
    public void US_3_2_Kriterie3_ReturnererTomListeNaarIngenDokumenterMatcher()
    {
        var dokumenter = new[]
        {
            Dokument("Kontrakt", DokumentKategori.Kontrakt),
            Dokument("Tilbud", DokumentKategori.Tilbud),
            Dokument("Andet", DokumentKategori.Andet)
        };
        var valg = new DokumentlisteFilterValg(
            DokumentKategori.FinansieringLaaneaftale,
            "Finansiering/Låneaftale");

        var resultat = DokumentlisteFilter.Filtrer(dokumenter, valg);

        Assert.Empty(resultat);
    }

    public static TheoryData<DokumentKategori, string[]> KategoriOgForventedeNavne =>
        new()
        {
            { DokumentKategori.Tilbud, ["Tilbud", "Tilbud 2"] },
            { DokumentKategori.Kontrakt, ["Kontrakt", "Kontrakt 2"] },
            { DokumentKategori.Tegninger, ["Tegninger"] },
            { DokumentKategori.Tidsplan, ["Tidsplan"] },
            { DokumentKategori.Byggetilladelse, ["Byggetilladelse"] },
            { DokumentKategori.FinansieringLaaneaftale, ["Finansiering"] },
            { DokumentKategori.Andet, ["Andet"] }
        };

    private static DokumentDto[] Testdokumenter() =>
    [
        Dokument("Kontrakt", DokumentKategori.Kontrakt),
        Dokument("Tilbud", DokumentKategori.Tilbud),
        Dokument("Andet", DokumentKategori.Andet),
        Dokument("Tegninger", DokumentKategori.Tegninger),
        Dokument("Tilbud 2", DokumentKategori.Tilbud),
        Dokument("Finansiering", DokumentKategori.FinansieringLaaneaftale),
        Dokument("Tidsplan", DokumentKategori.Tidsplan),
        Dokument("Byggetilladelse", DokumentKategori.Byggetilladelse),
        Dokument("Kontrakt 2", DokumentKategori.Kontrakt)
    ];

    private static DokumentDto Dokument(string navn, DokumentKategori kategori) =>
        new(
            Guid.NewGuid(),
            navn,
            kategori,
            1024,
            DateTimeOffset.UtcNow,
            1,
            Analysegrundlag.Analyserbar);
}
