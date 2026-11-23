using Byggevaernet.Evaluering;

namespace Byggevaernet.Tests.Evaluering;

public class MatchningTests
{
    [Fact]
    public void Matchning_AfviserOverlapLigeUnderHalvdelen()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "a b c d")],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "a x y z")]);

        Assert.Empty(resultat.MatchedePar);
        Assert.Equal([0], resultat.UmatchedeModelIndekser);
        Assert.Single(resultat.UmatchedeFacitfund);
    }

    [Fact]
    public void Matchning_AcceptererHalvtOverlapMedLigeAntalOrd()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "a b c d")],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "a b x y")]);

        Assert.Equal(2, resultat.MatchedePar[0].Overlap);
    }

    [Fact]
    public void Matchning_AfviserOverlapLigeUnderHalvdelenMedUligeAntalOrd()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "a b c")],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "a x y")]);

        Assert.Empty(resultat.MatchedePar);
    }

    [Fact]
    public void Matchning_AcceptererHalvtOverlapMedUligeAntalOrd()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "a b c")],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "a b x")]);

        Assert.Equal(2, resultat.MatchedePar[0].Overlap);
    }

    [Fact]
    public void Matchning_ModelcitatIndeholderHeleFacitcitatet()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "forventet a b c fortsat")],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "a b c")]);

        Assert.Equal(3, resultat.MatchedePar[0].Overlap);
    }

    [Fact]
    public void Matchning_ToModelfundModEtFacitfund()
    {
        var resultat = Matchning.Match(
            [
                new Modelfund(EvalueringsFundtype.Frist, "a b"),
                new Modelfund(EvalueringsFundtype.Frist, "a c")
            ],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "a b")]);

        Assert.Single(resultat.MatchedePar);
        Assert.Equal([1], resultat.UmatchedeModelIndekser);
    }

    [Fact]
    public void Matchning_DubletModelfundMatcherKunEtFacitfund()
    {
        var resultat = Matchning.Match(
            [
                new Modelfund(EvalueringsFundtype.Frist, "a b"),
                new Modelfund(EvalueringsFundtype.Frist, "a b")
            ],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "a b")]);

        Assert.Equal(0, resultat.MatchedePar[0].ModelIndeks);
        Assert.Equal([1], resultat.UmatchedeModelIndekser);
    }

    [Fact]
    public void Matchning_GraedigTildelingVaelgerBedstePar()
    {
        var resultat = Matchning.Match(
            [
                new Modelfund(EvalueringsFundtype.Frist, "a b"),
                new Modelfund(EvalueringsFundtype.Frist, "a b c")
            ],
            [
                new Facitfund("F1", EvalueringsFundtype.Frist, "a b c"),
                new Facitfund("F2", EvalueringsFundtype.Frist, "a b")
            ]);

        // Tildeling i modelrækkefølge ville give model 0 → F1 og blokere det bedste globale par.
        Assert.Equal(
            [
                new MatchetFundpar(
                    1,
                    new Facitfund("F1", EvalueringsFundtype.Frist, "a b c"),
                    3),
                new MatchetFundpar(
                    0,
                    new Facitfund("F2", EvalueringsFundtype.Frist, "a b"),
                    2)
            ],
            resultat.MatchedePar);
    }

    [Fact]
    public void Matchning_TieBreakVaelgerFacitId()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "a b")],
            [
                new Facitfund("L2", EvalueringsFundtype.Frist, "a b"),
                new Facitfund("L10", EvalueringsFundtype.Frist, "a b")
            ]);

        Assert.Equal("L10", resultat.MatchedePar[0].Facitfund.Id);
    }

    [Fact]
    public void Matchning_TieBreakVaelgerModelraekkefoelge()
    {
        var resultat = Matchning.Match(
            [
                new Modelfund(EvalueringsFundtype.Frist, "a b x"),
                new Modelfund(EvalueringsFundtype.Frist, "a b y")
            ],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "a b z")]);

        Assert.Equal(0, resultat.MatchedePar[0].ModelIndeks);
    }

    [Fact]
    public void Matchning_ForskelligFundtypeMatcherIkke()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "a b")],
            [new Facitfund("F1", EvalueringsFundtype.OekonomiskForhold, "a b")]);

        Assert.Empty(resultat.MatchedePar);
    }

    [Theory]
    [InlineData("", "a b")]
    [InlineData("   ", "a b")]
    [InlineData("a b", "")]
    public void Matchning_TomtCitatMatcherIkke(string modelcitat, string facitcitat)
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, modelcitat)],
            [new Facitfund("F1", EvalueringsFundtype.Frist, facitcitat)]);

        Assert.Empty(resultat.MatchedePar);
    }

    [Fact]
    public void Matchning_NormalisererLinjeskiftOgOrddeling()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "byg-\nherre skal betale")],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "bygherre skal betale")]);

        Assert.Equal(3, resultat.MatchedePar[0].Overlap);
    }

    [Fact]
    public void Matchning_TaellerKunHeleOrd()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "dage")],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "arbejdsdage")]);

        Assert.Empty(resultat.MatchedePar);
    }

    // De to fælles ord står adskilt, så fælles ord alene når 50 %-grænsen,
    // men den længste sammenhængende sekvens gør ikke.
    [Fact]
    public void Matchning_TaellerKunSammenhaengendeOrd()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "a b c d")],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "a x c y")]);

        Assert.Empty(resultat.MatchedePar);
    }

    // Modelcitatet er kortere, så overlappet er mindst halvdelen af modellen,
    // men under halvdelen af facitcitatet.
    [Fact]
    public void Matchning_BrugerKortesteCitatSomGrundlag()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "a b")],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "a x y z q")]);

        Assert.Equal(1, resultat.MatchedePar[0].Overlap);
    }

    // CitatNormalisering ændrer ikke store og små bogstaver.
    // Ignorerede matchningen dem, ville Overlap være 4.
    [Fact]
    public void Matchning_SkelnerStoreOgSmaaBogstaver()
    {
        var resultat = Matchning.Match(
            [new Modelfund(EvalueringsFundtype.Frist, "Senest den 1 maj")],
            [new Facitfund("F1", EvalueringsFundtype.Frist, "senest den 1 maj")]);

        Assert.Equal(3, resultat.MatchedePar[0].Overlap);
    }

    [Fact]
    public void Matchning_AfviserDobbeltFacitId()
    {
        Facitfund[] facitfund =
        [
            new Facitfund("F1", EvalueringsFundtype.Frist, "a"),
            new Facitfund("F1", EvalueringsFundtype.Frist, "b")
        ];

        Assert.Throws<ArgumentException>(() => Matchning.Match([], facitfund));
    }

    [Fact]
    public void Matchning_BeregnCitatoverlapMedIdentiskeCitater()
    {
        Assert.Equal(4, Matchning.BeregnCitatoverlap("a b c d", "a b c d"));
    }

    [Fact]
    public void Matchning_BeregnCitatoverlapMedPraecisHalvtOverlap()
    {
        Assert.Equal(2, Matchning.BeregnCitatoverlap("a b c d", "a b x y"));
    }

    [Fact]
    public void Matchning_BeregnCitatoverlapAfviserOverlapUnderHalvdelen()
    {
        Assert.Equal(0, Matchning.BeregnCitatoverlap("a b c d", "a x y z"));
    }

    [Fact]
    public void Matchning_BeregnCitatoverlapGiverNulVedTomtCitat()
    {
        Assert.Equal(0, Matchning.BeregnCitatoverlap("", "a b"));
    }
}
