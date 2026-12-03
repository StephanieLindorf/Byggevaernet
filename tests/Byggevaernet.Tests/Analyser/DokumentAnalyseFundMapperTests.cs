using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Api.Analyser.Efterbehandling;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Analyser;

public class DokumentAnalyseFundMapperTests
{
    [Fact]
    public void ADR_0004_CitatPaaAndenSideEndAngivetVerificeresIkke()
    {
        var citatside = new Side
        {
            Id = Guid.NewGuid(),
            Sidenummer = 1,
            Tekst = "Betaling skal ske inden 14 dage."
        };
        var angivetSide = new Side
        {
            Id = Guid.NewGuid(),
            Sidenummer = 2,
            Tekst = "Forsinkelse medfører dagbod."
        };
        var resultat = new DokumentAnalyseResultat(
            [new FristAnalyseResultat(
                "Betalingsfrist",
                "Betaling skal ske inden 14 dage.",
                2,
                Fristtype.Relativ,
                "Betaling",
                14,
                Enhed.Dage)],
            []);

        var fund = Assert.Single(DokumentAnalyseFundMapper.OpretFund(
            Guid.NewGuid(),
            resultat,
            [citatside, angivetSide]));

        Assert.Equal(angivetSide.Id, fund.SideId);
        Assert.False(fund.Verificeret);
    }

    [Fact]
    public void US_5_1_Kriterie4_OekonomiskCitatDerIkkeFindesMarkeresIkkeVerificeret()
    {
        var side = new Side
        {
            Id = Guid.NewGuid(),
            Sidenummer = 1,
            Tekst = "Forsinkelse medfører dagbod."
        };
        var resultat = new DokumentAnalyseResultat(
            [],
            [new OekonomiskForholdAnalyseResultat(
                "Dagbod",
                "Bygherren skal betale et gebyr.",
                1,
                "Ved forsinkelse opkræves dagbod.")]);

        var fund = Assert.Single(DokumentAnalyseFundMapper.OpretFund(
            Guid.NewGuid(),
            resultat,
            [side]));

        Assert.Equal(side.Id, fund.SideId);
        Assert.False(fund.Verificeret);
    }

    [Fact]
    public void DokumentAnalyseFundMapper_MapperAlleFelterUaendret()
    {
        var analyseId = Guid.NewGuid();
        var side = new Side
        {
            Id = Guid.NewGuid(),
            Sidenummer = 3,
            Tekst = "Betaling skal ske efter aflevering. Dagbod kan opkræves."
        };
        var resultat = new DokumentAnalyseResultat(
            [
                new FristAnalyseResultat(
                    "Betalingsfrist",
                    "Betaling skal ske efter aflevering.",
                    3,
                    Fristtype.Relativ,
                    "Aflevering",
                    2,
                    Enhed.Uger)
            ],
            [
                new OekonomiskForholdAnalyseResultat(
                    "Dagbod",
                    "Dagbod kan opkræves.",
                    3,
                    "Dagbod gælder ved forsinkelse.")
            ]);

        var fund = DokumentAnalyseFundMapper.OpretFund(analyseId, resultat, [side]);

        var frist = Assert.IsType<Frist>(fund[0]);
        Assert.NotEqual(Guid.Empty, frist.Id);
        Assert.Equal(analyseId, frist.AnalyseId);
        Assert.Equal("Betalingsfrist", frist.Beskrivelse);
        Assert.Equal("Betaling skal ske efter aflevering.", frist.Citat);
        Assert.Equal(3, frist.Sidenummer);
        Assert.Equal(side.Id, frist.SideId);
        Assert.Same(side, frist.Side);
        Assert.True(frist.Verificeret);
        Assert.Equal(Fristtype.Relativ, frist.Fristtype);
        Assert.Equal("Aflevering", frist.Haendelse);
        Assert.Equal(2, frist.Antal);
        Assert.Equal(Enhed.Uger, frist.Enhed);

        var forhold = Assert.IsType<OekonomiskForhold>(fund[1]);
        Assert.NotEqual(Guid.Empty, forhold.Id);
        Assert.Equal(analyseId, forhold.AnalyseId);
        Assert.Equal("Dagbod", forhold.Beskrivelse);
        Assert.Equal("Dagbod kan opkræves.", forhold.Citat);
        Assert.Equal(3, forhold.Sidenummer);
        Assert.Equal(side.Id, forhold.SideId);
        Assert.Same(side, forhold.Side);
        Assert.True(forhold.Verificeret);
        Assert.Equal("Dagbod gælder ved forsinkelse.", forhold.Forklaring);
    }

    [Fact]
    public void ADR_0004_VerificererBeggeFundtyperModDenAngivneSide()
    {
        var side = new Side { Id = Guid.NewGuid(), Sidenummer = 1, Tekst = "Betaling skal ske inden 14 dage." };
        var resultat = new DokumentAnalyseResultat(
            [
                new FristAnalyseResultat(
                    "Betalingsfrist",
                    "Betaling skal ske inden 14 dage.",
                    1,
                    Fristtype.Relativ,
                    "Betaling",
                    14,
                    Enhed.Dage)
            ],
            [
                new OekonomiskForholdAnalyseResultat(
                    "Betalingsvilkår",
                    "Betaling skal ske inden 14 dage.",
                    1,
                    "Husbyggeren skal betale inden fristen.")
            ]);

        var fund = DokumentAnalyseFundMapper.OpretFund(Guid.NewGuid(), resultat, [side]);

        Assert.Collection(
            fund,
            frist =>
            {
                Assert.IsType<Frist>(frist);
                Assert.Equal(side.Id, frist.SideId);
                Assert.True(frist.Verificeret);
            },
            forhold =>
            {
                Assert.IsType<OekonomiskForhold>(forhold);
                Assert.Equal(side.Id, forhold.SideId);
                Assert.True(forhold.Verificeret);
            });
    }

    [Fact]
    public void US_4_1_Kriterie5_CitatDerIkkeFindesMarkeresIkkeVerificeret()
    {
        var side = new Side { Id = Guid.NewGuid(), Sidenummer = 1, Tekst = "Dokumenttekst." };
        var resultat = new DokumentAnalyseResultat(
            [new FristAnalyseResultat("Frist", "Andet citat", 1, Fristtype.Absolut, null, null, null)],
            []);

        var fund = Assert.Single(DokumentAnalyseFundMapper.OpretFund(Guid.NewGuid(), resultat, [side]));

        Assert.Equal(side.Id, fund.SideId);
        Assert.False(fund.Verificeret);
    }

    [Fact]
    public void ADR_0004_SidenummerUdenTilsvarendeSideGiverIngenSideIdOgIkkeVerificeret()
    {
        var resultat = new DokumentAnalyseResultat(
            [new FristAnalyseResultat("Frist", "Citat", 9, Fristtype.Absolut, null, null, null)],
            []);

        var fund = Assert.Single(DokumentAnalyseFundMapper.OpretFund(Guid.NewGuid(), resultat, []));

        Assert.Null(fund.SideId);
        Assert.False(fund.Verificeret);
    }
}
