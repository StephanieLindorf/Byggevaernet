using System.Globalization;
using Byggevaernet.Client;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Client.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Dokumenter;

public class DokumentFormateringTests
{
    [Fact]
    public void FormaterFilstoerrelse_Bruger1024SomGrundtal()
    {
        Assert.Equal("0 B", DokumentFormatering.FormaterFilstoerrelse(0));
        Assert.Equal("1023 B", DokumentFormatering.FormaterFilstoerrelse(1023));
        Assert.Equal("1 KB", DokumentFormatering.FormaterFilstoerrelse(1024));
        Assert.Equal("1,5 KB", DokumentFormatering.FormaterFilstoerrelse(1536));
        Assert.Equal("20 MB", DokumentFormatering.FormaterFilstoerrelse(20_971_520));
    }

    [Fact]
    public void FormaterDato_ViserDatoUdenKlokkeslaet()
    {
        var dato = new DateTimeOffset(2026, 11, 7, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal("07-11-2026", DokumentFormatering.FormaterDato(dato));
    }

    [Fact]
    public void HentVisningsnavn_ViserAlleKategorierPaaDansk()
    {
        var visningsnavne = Enum.GetValues<DokumentKategori>()
            .Select(DokumentFormatering.HentVisningsnavn)
            .ToArray();

        Assert.Equal(
            [
                "Tilbud",
                "Kontrakt",
                "Tegninger",
                "Tidsplan",
                "Byggetilladelse",
                "Finansiering/Låneaftale",
                "Andet"
            ],
            visningsnavne);
    }

    [Fact]
    public void US_2_5_Kriterie1_ViserAlleAnalyseStatusserPaaDansk()
    {
        var visningsnavne = Enum.GetValues<AnalyseStatus>()
            .Select(DokumentFormatering.HentVisningsnavn)
            .ToArray();

        Assert.Equal(["Afventer", "I gang", "Færdig", "Fejlet"], visningsnavne);
    }

    [Fact]
    public void US_2_5_Kriterie8_FormatererAarsagTilIkkeAnalyserbartDokument()
    {
        Assert.Equal(
            "kan ikke analyseres, fordi det har mere end 15 sider.",
            DokumentFormatering.HentBeskedOmIkkeAnalyserbart(Analysegrundlag.ForLang));
        Assert.Equal(
            "kan ikke analyseres, fordi det er scannet.",
            DokumentFormatering.HentBeskedOmIkkeAnalyserbart(Analysegrundlag.Scannet));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => DokumentFormatering.HentBeskedOmIkkeAnalyserbart(Analysegrundlag.Analyserbar));
    }

    [Theory]
    [InlineData(Fristtype.Absolut, "Fast dato")]
    [InlineData(Fristtype.Relativ, "Afhænger af en hændelse")]
    public void DokumentFormatering_ViserFristtypePaaDansk(
        Fristtype fristtype,
        string forventet)
    {
        Assert.Equal(forventet, DokumentFormatering.HentVisningsnavn(fristtype));
    }

    [Theory]
    [InlineData(Enhed.Dage, "dag", "dage")]
    [InlineData(Enhed.Uger, "uge", "uger")]
    [InlineData(Enhed.Maaneder, "måned", "måneder")]
    [InlineData(Enhed.Hverdage, "hverdag", "hverdage")]
    [InlineData(Enhed.Arbejdsdage, "arbejdsdag", "arbejdsdage")]
    public void DokumentFormatering_ViserEnhedMedKorrektBoejning(
        Enhed enhed,
        string forventetEntal,
        string forventetFlertal)
    {
        Assert.Equal(forventetEntal, DokumentFormatering.HentVisningsnavn(enhed, 1));
        Assert.Equal(forventetFlertal, DokumentFormatering.HentVisningsnavn(enhed, 2));
    }

    [Fact]
    public void DokumentFormatering_AlleFristtyperOgEnhederHarForventetVisning()
    {
        var fristtypeTekster = new Dictionary<Fristtype, string>
        {
            [Fristtype.Absolut] = "Fast dato",
            [Fristtype.Relativ] = "Afhænger af en hændelse"
        };
        var enhedTekster = new Dictionary<Enhed, (string Ental, string Flertal)>
        {
            [Enhed.Dage] = ("dag", "dage"),
            [Enhed.Uger] = ("uge", "uger"),
            [Enhed.Maaneder] = ("måned", "måneder"),
            [Enhed.Hverdage] = ("hverdag", "hverdage"),
            [Enhed.Arbejdsdage] = ("arbejdsdag", "arbejdsdage")
        };

        foreach (var fristtype in Enum.GetValues<Fristtype>())
        {
            Assert.True(fristtypeTekster.TryGetValue(fristtype, out var forventet));
            Assert.Equal(forventet, DokumentFormatering.HentVisningsnavn(fristtype));
        }

        foreach (var enhed in Enum.GetValues<Enhed>())
        {
            Assert.True(enhedTekster.TryGetValue(enhed, out var forventet));
            Assert.Equal(
                forventet.Ental,
                DokumentFormatering.HentVisningsnavn(enhed, 1));
            Assert.Equal(
                forventet.Flertal,
                DokumentFormatering.HentVisningsnavn(enhed, 2));
        }
    }

    [Theory]
    [InlineData(
        Fristtype.Relativ,
        "ved overtagelsen",
        1,
        Enhed.Uger,
        "Afhænger af en hændelse: ved overtagelsen (1 uge)")]
    [InlineData(
        Fristtype.Relativ,
        "ved aflevering",
        3,
        Enhed.Dage,
        "Afhænger af en hændelse: ved aflevering (3 dage)")]
    [InlineData(
        Fristtype.Relativ,
        "ved overtagelsen",
        null,
        null,
        "Afhænger af en hændelse: ved overtagelsen")]
    [InlineData(
        Fristtype.Absolut,
        null,
        null,
        null,
        "Fast dato")]
    public void DokumentFormatering_FormatererFristUdenDato(
        Fristtype fristtype,
        string? haendelse,
        int? antal,
        Enhed? enhed,
        string forventet)
    {
        var frist = new FristDto(
            "Beskrivelse",
            "Citat",
            2,
            true,
            fristtype,
            haendelse,
            antal,
            enhed);

        Assert.Equal(forventet, DokumentFormatering.FormaterFrist(frist));
    }

    [Theory]
    [InlineData("ved overtagelsen", 1, Enhed.Uger, "Hændelse: ved overtagelsen (1 uge)")]
    [InlineData("ved aflevering", 3, Enhed.Dage, "Hændelse: ved aflevering (3 dage)")]
    public void FormaterHaendelse_ViserHaendelseMedAntalOgBoejetEnhed(
        string haendelse,
        int antal,
        Enhed enhed,
        string forventet)
    {
        var frist = new FristDto(
            "Beskrivelse",
            "Citat",
            2,
            true,
            Fristtype.Relativ,
            haendelse,
            antal,
            enhed);

        Assert.Equal(forventet, DokumentFormatering.FormaterHaendelse(frist));
    }

    [Fact]
    public void FormaterHaendelse_UdeladerAntalNaarAntalOgEnhedMangler()
    {
        var frist = new FristDto(
            "Beskrivelse",
            "Citat",
            2,
            true,
            Fristtype.Relativ,
            "ved overtagelsen",
            null,
            null);

        Assert.Equal(
            "Hændelse: ved overtagelsen",
            DokumentFormatering.FormaterHaendelse(frist));
    }

    [Fact]
    public void DokumentFormatering_BekraeftelsestekstErDenFastsatteTekst()
    {
        Assert.Equal(
            "De eksisterende fund slettes.",
            DokumentFormatering.GenanalyseBekraeftelseTekst);
    }

    [Fact]
    public void US_11_1_Kriterie1_DisclaimerTekstErDenFastsatteTekst()
    {
        Assert.Equal(
            "Analysen er lavet med AI og er et supplement til, ikke en erstatning for, professionel rådgivning. Kontrollér fundene i dokumentet, og spørg din rådgiver eller entreprenør, hvis du er i tvivl.",
            DokumentFormatering.DisclaimerTekst);
    }

    [Fact]
    public void US_11_2_Kriterie4_TomTilstandTekstErDenFastsatteTekst()
    {
        Assert.Equal(
            "Du har endnu ingen analyserede dokumenter. Upload et dokument, og start en analyse for at se dine frister og økonomiske forhold her.",
            DokumentFormatering.OverblikTomTilstandTekst);
    }

    [Fact]
    public void US_11_2_Kriterie4_IngenFristerTekstErDenFastsatteTekst()
    {
        Assert.Equal(
            "Der er ingen frister i de analyserede dokumenter.",
            DokumentFormatering.OverblikIngenFristerTekst);
    }

    [Fact]
    public void US_11_2_Kriterie4_IngenOekonomiskeForholdTekstErDenFastsatteTekst()
    {
        Assert.Equal(
            "Der er ingen økonomiske forhold i de analyserede dokumenter.",
            DokumentFormatering.OverblikIngenOekonomiskeForholdTekst);
    }

    [Fact]
    public void FormaterFristdato_BrugerDanskeMaanedsnavneUansetCurrentCulture()
    {
        var gammelCulture = CultureInfo.CurrentCulture;
        var gammelUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

            Assert.Equal(
                "5. marts 2027",
                DokumentFormatering.FormaterFristdato(new DateOnly(2027, 3, 5)));
            Assert.Equal(
                "15. november 2027",
                DokumentFormatering.FormaterFristdato(new DateOnly(2027, 11, 15)));
        }
        finally
        {
            CultureInfo.CurrentCulture = gammelCulture;
            CultureInfo.CurrentUICulture = gammelUiCulture;
        }
    }

    [Fact]
    public void US_4_2_Kriterie3_OverskredneOverskriftErDenFastsatteTekst()
    {
        Assert.Equal(
            "Overskredne frister",
            DokumentFormatering.TidslinjeOverskredneOverskrift);
    }

    [Fact]
    public void US_4_2_Kriterie3_KommendeOverskriftErDenFastsatteTekst()
    {
        Assert.Equal(
            "Kommende frister",
            DokumentFormatering.TidslinjeKommendeOverskrift);
    }

    [Fact]
    public void US_4_2_Kriterie4_UdenDatoOverskriftErDenFastsatteTekst()
    {
        Assert.Equal(
            "Uden dato",
            DokumentFormatering.TidslinjeUdenDatoOverskrift);
    }

    [Fact]
    public void US_4_2_Kriterie2_FremhaevetMaerkeErDenFastsatteTekst()
    {
        Assert.Equal(
            "Inden for 14 dage",
            DokumentFormatering.TidslinjeFremhaevetMaerke);
    }
}
