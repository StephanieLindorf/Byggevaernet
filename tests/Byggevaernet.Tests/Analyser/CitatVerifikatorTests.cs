using Byggevaernet.Api.Analyser.Efterbehandling;


namespace Byggevaernet.Tests.Analyser;

public class CitatVerifikatorTests
{
    [Fact]
    public void ADR_0004_CitatFindesPaaSidenVerificeres()
    {
        Assert.True(CitatVerifikator.ErVerificeret(
            "Betaling skal ske inden 14 dage.",
            "Arbejdet afleveres senest 1. juni. Betaling skal ske inden 14 dage. Forsinkelse medfører dagbod."));
    }

    [Fact]
    public void ADR_0004_CitatFindesIkkePaaSidenVerificeresIkke()
    {
        Assert.False(CitatVerifikator.ErVerificeret(
            "Betaling skal ske snarest muligt.",
            "Betaling skal ske inden 14 dage."));
    }

    [Fact]
    public void ADR_0004_VerificererOrddelingOverLinjeskift()
    {
        Assert.True(CitatVerifikator.ErVerificeret("bygherre", "byg-\nherre"));
    }

    [Fact]
    public void ADR_0004_VerificererSammensatOrdMedBindestregOverLinjeskift()
    {
        Assert.True(CitatVerifikator.ErVerificeret("VVS-arbejde", "VVS-\narbejde"));
    }

    [Fact]
    public void ADR_0004_VerificererSammensatOrdUdenLinjeskift()
    {
        Assert.True(CitatVerifikator.ErVerificeret("VVS-arbejde", "VVSarbejde"));
    }

    [Fact]
    public void ADR_0004_BevarerBindestregMellemTal()
    {
        Assert.False(CitatVerifikator.ErVerificeret("1-2", "12"));
        Assert.True(CitatVerifikator.ErVerificeret("1-2", "1-2"));
    }

    [Fact]
    public void ADR_0004_NormalisererWhitespaceOgLinjeskift()
    {
        Assert.True(CitatVerifikator.ErVerificeret("Betaling skal ske", "Betaling\n   skal\t ske"));
    }

    [Fact]
    public void ADR_0004_BevarerForskelPaaStoreOgSmaaBogstaver()
    {
        Assert.False(CitatVerifikator.ErVerificeret("VVS", "vvs"));
    }

    [Fact]
    public void ADR_0004_TomtNormaliseretCitatVerificeresIkke()
    {
        Assert.False(CitatVerifikator.ErVerificeret("   ", "Tekst"));
    }

    [Fact]
    public void ADR_0004_ManglendeSidetekstVerificeresIkke()
    {
        Assert.False(CitatVerifikator.ErVerificeret("Citat", null));
    }
}
