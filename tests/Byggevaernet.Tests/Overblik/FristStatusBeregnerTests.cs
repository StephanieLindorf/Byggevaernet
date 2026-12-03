using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Api.Overblik;
using Byggevaernet.Tests.Dokumenter;
using Byggevaernet.Shared.Overblik;

namespace Byggevaernet.Tests.Overblik;

public sealed class FristStatusBeregnerTests
{
    private static readonly DateOnly iDag = new(2027, 1, 15);

    [Fact]
    public void US_4_2_Kriterie3_DatoFoerIDagErOverskredet()
    {
        var status = FristStatusBeregner.Beregn(iDag.AddDays(-1), iDag);

        Assert.Equal(FristStatus.Overskredet, status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(14)]
    public void US_4_2_Kriterie2_DatoFraIDagTilOgMed14DageErFremhaevet(
        int antalDage)
    {
        var status = FristStatusBeregner.Beregn(iDag.AddDays(antalDage), iDag);

        Assert.Equal(FristStatus.Fremhaevet, status);
    }

    [Fact]
    public void US_4_2_Kriterie2_DatoEfter14DageErKommende()
    {
        var status = FristStatusBeregner.Beregn(iDag.AddDays(15), iDag);

        Assert.Equal(FristStatus.Kommende, status);
    }

    [Theory]
    [InlineData(2027, 1, 15, 22, 59, 2027, 1, 15)]
    [InlineData(2027, 1, 15, 23, 0, 2027, 1, 16)]
    [InlineData(2027, 7, 15, 21, 59, 2027, 7, 15)]
    [InlineData(2027, 7, 15, 22, 0, 2027, 7, 16)]
    public void FristStatusBeregner_HentDagsDatoFoelgerKoebenhavnsTidOmkringMidnat(
        int utcAar,
        int utcMaaned,
        int utcDag,
        int utcTime,
        int utcMinut,
        int forventetAar,
        int forventetMaaned,
        int forventetDag)
    {
        var tidsudbyder = new FastTidsudbyder(
            new DateTimeOffset(
                utcAar,
                utcMaaned,
                utcDag,
                utcTime,
                utcMinut,
                0,
                TimeSpan.Zero));

        var dagsDato = FristStatusBeregner.HentDagsDato(tidsudbyder);

        Assert.Equal(
            new DateOnly(forventetAar, forventetMaaned, forventetDag),
            dagsDato);
    }
}
